using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record FoundClanRequest(string ClanName, string Name, string Login, string Password);
public record LoginRequest(string Login, string Password);
public record RegisterRequest(string Name, string Login, string Password);
public record PasswordRequest(string Current, string Next);

public record SessionDto(
    int Id, string Name, string Rank, IReadOnlyList<string> Permissions, IReadOnlyList<string> Tabs, bool IsAdmin);
public record TabOrderRequest(List<string> Tabs);
public record StatusDto(bool NeedsFounding, string ClanName, SessionDto? Member);

public static class AuthEndpoints
{
    public const string LoginLimiter = "login";
    public const string RegisterLimiter = "register";
    private const int MaxWaiting = 50;

    public static void MapAuth(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/auth");

        group.MapGet("/status", async (RegistreDbContext db, CurrentMember current) =>
        {
            var member = await current.FindAsync();
            var settings = await db.Settings.SingleAsync();
            return new StatusDto(!await db.Members.AnyAsync(), settings.ClanName, member is null ? null : ToSession(member, settings));
        });

        group.MapPost("/found", async (FoundClanRequest request, RegistreDbContext db, Ledger ledger, HttpContext context) =>
        {
            var member = await ledger.WriteAsync(async () =>
            {
                if (await db.Members.AnyAsync()) throw RegistreException.Conflict("Le clan a déjà été fondé.");

                var founder = new Member
                {
                    Name = Check.Name(request.Name, "Votre nom"),
                    Rank = await db.Ranks.SingleAsync(r => r.IsFounder),
                    Login = Passwords.Login(request.Login),
                    JoinedAt = DateTimeOffset.UtcNow,
                };
                founder.PasswordHash = Passwords.Hash(founder, request.Password);
                db.Members.Add(founder);
                (await db.Settings.SingleAsync()).ClanName = Check.Name(request.ClanName, "Nom du clan");
                return founder;
            });

            await SignInAsync(context, member);
            return ToSession(member, await db.Settings.SingleAsync());
        }).RequireRateLimiting(LoginLimiter);

        // Anyone may ask to join: the account waits, shown nothing, until an admin gives it a rank.
        group.MapPost("/register", async (
            RegisterRequest request, RegistreDbContext db, Ledger ledger, HttpContext context) =>
        {
            var member = await ledger.WriteAsync(async () =>
            {
                if (!await db.Members.AnyAsync()) throw RegistreException.Conflict("Le clan n'est pas encore fondé.");
                var rank = await db.Ranks.SingleAsync(r => r.IsDefault);
                if (await db.Members.CountAsync(m => m.RankId == rank.Id && m.LeftAt == null) >= MaxWaiting)
                    throw RegistreException.Conflict("Trop de comptes attendent leur rôle : prévenez un Admin.");

                var name = Check.Name(request.Name, "Votre nom");
                var lowered = name.ToLower();
                if (await db.Members.AnyAsync(m => !m.Erased && m.Name.ToLower() == lowered))
                    throw RegistreException.Conflict("Ce nom figure déjà au registre.");
                var login = Passwords.Login(request.Login);
                if (await db.Members.AnyAsync(m => m.Login == login))
                    throw RegistreException.Conflict("Ce nom d'accès est déjà pris.");

                var newcomer = new Member { Name = name, Rank = rank, Login = login, JoinedAt = DateTimeOffset.UtcNow };
                newcomer.PasswordHash = Passwords.Hash(newcomer, request.Password);
                db.Members.Add(newcomer);
                return newcomer;
            });

            await SignInAsync(context, member);
            return ToSession(member, await db.Settings.SingleAsync());
        }).RequireRateLimiting(RegisterLimiter);

        group.MapPost("/login", async (
            LoginRequest request, RegistreDbContext db, LoginThrottle throttle, HttpContext context) =>
        {
            var place = context.Connection.RemoteIpAddress?.ToString();
            var login = request.Login?.Trim().ToLowerInvariant() ?? "";
            throttle.Attempt(login, place);
            var member = await db.Members.Include(m => m.Rank)
                .SingleOrDefaultAsync(m => m.Login == login && m.LeftAt == null);
            if (!Passwords.Verify(member, request.Password ?? "") || member is null)
                throw new RegistreException(StatusCodes.Status401Unauthorized, "Nom d'accès ou mot de passe incorrect.");

            throttle.Succeeded(login, place);
            await SignInAsync(context, member);
            return ToSession(member, await db.Settings.SingleAsync());
        }).RequireRateLimiting(LoginLimiter);

        // One arrangement for the whole clan.
        api.MapPut("/tab-order", async (TabOrderRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAdminAsync();
            var tabs = (request.Tabs ?? []).Distinct().ToList();
            if (tabs.Except(Tabs.All).Any()) throw RegistreException.Invalid("Onglet inconnu.");
            (await db.Settings.SingleAsync()).TabOrder = tabs;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        // Closing the register ends every session of the member, so that a copied cookie is worth nothing.
        group.MapPost("/logout", async (RegistreDbContext db, CurrentMember current, HttpContext context) =>
        {
            if (await current.FindAsync() is { } member)
            {
                member.SessionVersion++;
                await db.SaveChangesAsync();
            }
            await context.SignOutAsync();
            return Results.NoContent();
        });

        group.MapPost("/password", async (
            PasswordRequest request, RegistreDbContext db, CurrentMember current, LoginThrottle throttle,
            HttpContext context) =>
        {
            var member = await current.GetAsync();
            var place = context.Connection.RemoteIpAddress?.ToString();
            throttle.Attempt(member.Login!, place);
            if (!Passwords.Verify(member, request.Current ?? ""))
                throw RegistreException.Invalid("L'ancien mot de passe est inexact.");

            throttle.Succeeded(member.Login!, place);
            member.PasswordHash = Passwords.Hash(member, request.Next);
            member.SessionVersion++;
            await db.SaveChangesAsync();
            await SignInAsync(context, member);
            return Results.NoContent();
        });
    }

    private static SessionDto ToSession(Member member, ClanSettings settings) => new(
        member.Id, member.Name, member.Rank.Name, member.Rank.Permissions,
        Tabs.For(member.Rank, settings.TabOrder), member.Rank.IsFounder);

    private static Task SignInAsync(HttpContext context, Member member)
    {
        var identity = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, member.Id.ToString()),
            new Claim(CurrentMember.SessionClaim, member.SessionVersion.ToString()),
        ], CookieAuthenticationDefaults.AuthenticationScheme);

        return context.SignInAsync(new ClaimsPrincipal(identity), new AuthenticationProperties { IsPersistent = true });
    }
}

public static class Passwords
{
    private const int MaxLength = 200;

    private static readonly PasswordHasher<Member> Hasher = new();

    // Checked when the name is unknown, so that the answer takes as long either way.
    private static readonly string Decoy = Hasher.HashPassword(null!, Guid.NewGuid().ToString());

    public static string Login(string? login)
    {
        var value = Check.Name(login, "Nom d'accès").ToLowerInvariant();
        return value;
    }

    public static string Hash(Member member, string? password)
    {
        if (password is null || password.Length is < 8 or > MaxLength)
            throw RegistreException.Invalid($"Le mot de passe doit compter de 8 à {MaxLength} caractères.");
        return Hasher.HashPassword(member, password);
    }

    public static bool Verify(Member? member, string password)
    {
        if (password.Length > MaxLength) return false;
        var result = Hasher.VerifyHashedPassword(member!, member?.PasswordHash ?? Decoy, password);
        return member?.PasswordHash is not null && result != PasswordVerificationResult.Failed;
    }
}
