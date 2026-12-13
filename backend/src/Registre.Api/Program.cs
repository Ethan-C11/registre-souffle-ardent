using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;
using Registre.Api.Features;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<RegistreDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Registre")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentMember>();
builder.Services.AddScoped<Ledger>();
builder.Services.AddSingleton<Calendar>();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<LoginThrottle>();
// Only a proxy on the same machine is believed about where a request comes from.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto);

builder.Services.AddExceptionHandler<RegistreExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false)));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "registre";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.ExpireTimeSpan = TimeSpan.FromDays(14);
    });

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AuthEndpoints.LoginLimiter, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 100, Window = TimeSpan.FromMinutes(1) }));
    options.AddPolicy(AuthEndpoints.RegisterLimiter, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "local",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromHours(1) }));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    await Seed.RunAsync(scope.ServiceProvider.GetRequiredService<RegistreDbContext>());
}

app.UseForwardedHeaders();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseExceptionHandler();
app.UseProtection();
// The built site, when copied to wwwroot, is served with the same protections as the API.
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseRateLimiter();

var api = app.MapGroup("/api");
api.MapAuth();
api.MapMembers();
api.MapInventory();
api.MapOrders();
api.MapRecipes();
api.MapParties();
api.MapExpenses();
api.MapFiscal();

app.MapFallbackToFile("{*path:regex(^(?!api(/|$)).*$)}", "index.html");

app.Run();

public partial class Program;
