using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record TaxRateRequest(decimal Rate);
public record TaxRequest(DateOnly WeekStart, long? Amount, string? Note);
public record TaxDto(int Id, DateOnly WeekStart, long Revenue, decimal Rate, long Amount, string Note, DateTimeOffset? PaidAt);
public record TaxPreviewDto(DateOnly WeekStart, long Revenue, decimal Rate, long Amount);

public record ContributionDto(string Member, long Value);
public record ReportDto(
    string ClanName, DateOnly WeekStart, DateOnly WeekEnd, bool IncludesSecrets, string DrawnUpBy,
    long OpeningGold, long ClosingGold, long Revenue, long Expenses,
    IReadOnlyList<MovementDto> Movements, IReadOnlyList<OrderDto> Orders,
    IReadOnlyList<ContributionDto> Contributions, TaxDto? Tax);

public static class FiscalEndpoints
{
    public static void MapFiscal(this IEndpointRouteBuilder api)
    {
        var taxes = api.MapGroup("/taxes");

        taxes.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.GetAsync();
            var records = await db.TaxRecords.OrderByDescending(t => t.WeekStart).ToListAsync();
            return new { rate = (await db.Settings.SingleAsync()).TaxRate, records = records.Select(ToDto) };
        });

        taxes.MapGet("/preview", async (DateOnly week, RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            await current.GetAsync();
            return await PreviewAsync(db, calendar, week);
        });

        taxes.MapPut("/rate", async (TaxRateRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.TaxesManage);
            if (request.Rate is < 0 or > 100) throw RegistreException.Invalid("La dîme va de 0 à 100 pour cent.");
            (await db.Settings.SingleAsync()).TaxRate = request.Rate;
            await db.SaveChangesAsync();
            return Results.NoContent();
        });

        taxes.MapPost("/", async (TaxRequest request, RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            await current.RequireAsync(Permissions.TaxesManage);
            var preview = await PreviewAsync(db, calendar, request.WeekStart);
            var record = new TaxRecord
            {
                WeekStart = preview.WeekStart,
                Revenue = preview.Revenue,
                Rate = preview.Rate,
                Amount = request.Amount is { } amount ? Check.Amount(amount, "Montant", Check.MaxGold) : preview.Amount,
                Note = Check.Text(request.Note),
            };
            if (await db.TaxRecords.AnyAsync(t => t.WeekStart == record.WeekStart))
                throw RegistreException.Conflict("La dîme de cette semaine est déjà inscrite.");
            db.TaxRecords.Add(record);
            await db.SaveChangesAsync();
            return new { record.Id };
        });

        taxes.MapPost("/{id:int}/pay", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.TaxesManage);
            return await ledger.WriteAsync(async () =>
            {
                var record = await db.TaxRecords.FindAsync(id) ?? throw RegistreException.NotFound();
                if (record.PaidAt is not null) throw RegistreException.Conflict("Cette dîme est déjà acquittée.");
                if (record.Amount > 0)
                {
                    await ledger.RecordAsync(new Movement
                    {
                        Kind = MovementKind.Tax,
                        Gold = -record.Amount,
                        RecordedById = actor.Id,
                        Reason = $"Dîme de la semaine du {Calendar.Write(record.WeekStart)}",
                    });
                }
                record.PaidAt = DateTimeOffset.UtcNow;
                return Results.NoContent();
            });
        });

        taxes.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.TaxesManage);
            return await ledger.WriteAsync(async () =>
            {
                var record = await db.TaxRecords.FindAsync(id) ?? throw RegistreException.NotFound();
                if (record.PaidAt is not null) throw RegistreException.Conflict("Une dîme acquittée ne se rature pas.");
                db.TaxRecords.Remove(record);
                return Results.NoContent();
            });
        });

        api.MapGet("/reports/week", async (DateOnly week, RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            var actor = await current.RequireAsync(Permissions.ReportsExport);
            var secrets = await current.SeesSecretsAsync();
            var start = Calendar.WeekStartOf(week);
            var (from, to) = calendar.Week(start);

            // Outside secret mode the balances only add up the lines that are shown.
            var visible = db.Movements.Where(m => secrets || !m.IsSecret);
            var opening = await visible.Where(m => m.OccurredAt < from).SumAsync(m => m.Gold);
            var lines = await InventoryEndpoints
                .Project(visible.Where(m => m.OccurredAt >= from && m.OccurredAt < to).OrderBy(m => m.OccurredAt).ThenBy(m => m.Id))
                .ToListAsync();

            var orders = await OrderEndpoints.WithDetails(db.Orders)
                .Where(o => secrets || !o.IsSecret)
                .Where(o => (o.CreatedAt >= from && o.CreatedAt < to) || (o.ClosedAt >= from && o.ClosedAt < to))
                .OrderBy(o => o.CreatedAt)
                .ToListAsync();

            var contributions = lines
                .Where(l => l.Member is not null)
                .GroupBy(l => l.Member!)
                .Select(g => new ContributionDto(g.Key, g.Sum(l => l.Value)))
                .OrderByDescending(c => c.Value)
                .ToList();

            var tax = await db.TaxRecords.SingleOrDefaultAsync(t => t.WeekStart == start);

            return new ReportDto(
                (await db.Settings.SingleAsync()).ClanName, start, start.AddDays(6), secrets, actor.Name,
                opening, opening + lines.Sum(l => l.Gold),
                lines.Where(l => l.Gold > 0).Sum(l => l.Gold), -lines.Where(l => l.Gold < 0).Sum(l => l.Gold),
                lines, orders.Select(o => OrderEndpoints.ToDto(o, secrets)).ToList(), contributions, tax is null ? null : ToDto(tax));
        });
    }

    private static TaxDto ToDto(TaxRecord t) => new(t.Id, t.WeekStart, t.Revenue, t.Rate, t.Amount, t.Note, t.PaidAt);

    /// <summary>The tithe is levied on the week's sales. Secret trade is never declared.</summary>
    private static async Task<TaxPreviewDto> PreviewAsync(RegistreDbContext db, Calendar calendar, DateOnly week)
    {
        var start = Calendar.WeekStartOf(week);
        var (from, to) = calendar.Week(start);
        var revenue = await db.Movements
            .Where(m => m.Kind == MovementKind.Sale && !m.IsSecret && m.OccurredAt >= from && m.OccurredAt < to)
            .SumAsync(m => m.Gold);
        var rate = (await db.Settings.SingleAsync()).TaxRate;
        return new TaxPreviewDto(start, revenue, rate, (long)Math.Ceiling(revenue * rate / 100));
    }
}
