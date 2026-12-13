using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record BracketRequest(decimal From, decimal Rate);
public record SectorRequest(int? Id, string Name, decimal Fee);
public record ScaleRequest(
    List<BracketRequest> Brackets, List<SectorRequest> Sectors, int? SectorId, decimal? CitizenshipPrice = null);
public record ChargeRequest(DateOnly WeekStart, decimal? Rent, int Citizens);
public record ScaleDto(
    IReadOnlyList<BracketRequest> Brackets, IReadOnlyList<SectorRequest> Sectors, int? SectorId,
    decimal CitizenshipPrice);
public record PaymentRequest(DateOnly WeekStart, int? SectorId, decimal Amount);

public record TaxDto(
    int Id, DateOnly WeekStart, decimal Profit, decimal Taille, decimal Fee, string SectorName, decimal Amount,
    DateTimeOffset PaidAt, decimal Citizenship);
public record TotalsDto(
    decimal Purchases, decimal Sales, decimal Expenses, decimal Salaries, decimal ServicesPaid,
    decimal ServicesRendered, decimal Result);
public record SliceDto(decimal From, decimal? To, decimal Rate, decimal Taxable, decimal Tax);
public record ForecastDto(
    decimal Profit, IReadOnlyList<SliceDto> Slices, decimal Taille, int? SectorId, decimal Fee, decimal Total,
    decimal? Rent, int Citizens, decimal CitizenshipPrice, decimal Citizenship);

public record WeekDto(DateOnly WeekStart, DateOnly WeekEnd, TotalsDto Totals, ForecastDto Forecast, TaxDto? Payment);

public record ContributionDto(string Member, decimal Value);
public record ReportDto(
    string ClanName, DateOnly WeekStart, DateOnly WeekEnd, string DrawnUpBy,
    decimal OpeningGold, decimal ClosingGold, decimal Revenue, decimal Expenses,
    IReadOnlyList<MovementDto> Movements, IReadOnlyList<OrderDto> Orders,
    IReadOnlyList<ContributionDto> Contributions, TotalsDto Official, ForecastDto Forecast, TaxDto? Tax);

public static class FiscalEndpoints
{
    public static void MapFiscal(this IEndpointRouteBuilder api)
    {
        api.MapGet("/week", async (
            DateOnly? start, int? sectorId,
            RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            await current.RequireTabAsync(Tabs.Week);
            var monday = Calendar.WeekStartOf(start ?? calendar.Today);
            var totals = await TotalsAsync(db, calendar, monday);

            var payment = await db.TaxRecords.SingleOrDefaultAsync(t => t.WeekStart == monday);
            return new WeekDto(monday, monday.AddDays(6), totals,
                await ForecastAsync(db, monday, totals.Result, sectorId), payment is null ? null : ToDto(payment));
        });

        var scale = api.MapGroup("/tax-scale");

        scale.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            await current.RequireTabAsync(Tabs.Week);
            var settings = await db.Settings.SingleAsync();
            return new ScaleDto(
                await db.TaxBrackets.OrderBy(b => b.From).Select(b => new BracketRequest(b.From, b.Rate)).ToListAsync(),
                await db.TaxSectors.OrderBy(s => s.Name).Select(s => new SectorRequest(s.Id, s.Name, s.Fee)).ToListAsync(),
                settings.SectorId, settings.CitizenshipPrice);
        });

        // The rent asked this week and the citizenships to pay, until the week is settled.
        api.MapPut("/week/charges", async (
            ChargeRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger, Calendar calendar) =>
        {
            await current.RequireAsync(Permissions.TaxesManage);
            var monday = Calendar.WeekStartOf(request.WeekStart);
            if (monday > calendar.Today) throw RegistreException.Invalid("Cette semaine n'a pas commencé.");
            var rent = request.Rent is { } asked ? Check.Amount(asked, "Loyer", Check.MaxGold) : (decimal?)null;
            var citizens = Check.Quantity(request.Citizens);

            return await ledger.WriteAsync(async () =>
            {
                if (await db.TaxRecords.AnyAsync(t => t.WeekStart == monday))
                    throw RegistreException.Conflict("La taxe de cette semaine est déjà inscrite.");
                var charge = await db.WeekCharges.SingleOrDefaultAsync(c => c.WeekStart == monday)
                    ?? db.WeekCharges.Add(new WeekCharge { WeekStart = monday }).Entity;
                charge.Rent = rent;
                charge.Citizens = citizens;
                return Results.NoContent();
            });
        });

        // The whole scale is rewritten at once, so it can never be left half-changed.
        scale.MapPut("/", async (ScaleRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            await current.RequireAsync(Permissions.TaxesManage);
            var brackets = request.Brackets ?? [];
            var sectors = request.Sectors ?? [];
            if (brackets.Count > 30 || sectors.Count > 50 || brackets.Any(b => b is null) || sectors.Any(s => s is null))
                throw RegistreException.Invalid("Le barème est illisible.");
            foreach (var bracket in brackets)
            {
                Check.Amount(bracket.From, "Seuil", Check.MaxCoffers);
                if (bracket.Rate is < 0 or > 100) throw RegistreException.Invalid("Un taux va de 0 à 100 pour cent.");
            }
            if (brackets.Count > 0 && brackets.Min(b => b.From) != 0)
                throw RegistreException.Invalid("La première tranche commence à 0.");
            if (brackets.Select(b => b.From).Distinct().Count() != brackets.Count)
                throw RegistreException.Invalid("Deux tranches ne peuvent partir du même seuil.");

            var price = request.CitizenshipPrice is { } wantedPrice
                ? Check.Amount(wantedPrice, "Prix d'une citoyenneté", Check.MaxPrice)
                : (decimal?)null;

            return await ledger.WriteAsync(async () =>
            {
                if (price is not null) (await db.Settings.SingleAsync()).CitizenshipPrice = price.Value;
                await db.TaxBrackets.ExecuteDeleteAsync();
                db.TaxBrackets.AddRange(brackets.Select(b => new TaxBracket { From = b.From, Rate = b.Rate }));

                var known = await db.TaxSectors.ToListAsync();
                db.TaxSectors.RemoveRange(known.Where(k => sectors.All(s => s.Id != k.Id)));
                TaxSector? selected = null;
                foreach (var wanted in sectors)
                {
                    var sector = known.SingleOrDefault(k => k.Id == wanted.Id)
                        ?? db.TaxSectors.Add(new TaxSector { Name = "" }).Entity;
                    sector.Name = Check.Name(wanted.Name, "Secteur d'activité");
                    sector.Fee = Check.Amount(wanted.Fee, "Agrément", Check.MaxGold);
                    if (wanted.Id != null && wanted.Id == request.SectorId) selected = sector;
                }
                await db.SaveChangesAsync();
                (await db.Settings.SingleAsync()).SectorId = selected?.Id;
                return Results.NoContent();
            });
        });

        var taxes = api.MapGroup("/taxes");

        taxes.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            await current.RequireTabAsync(Tabs.Week);
            var records = await db.TaxRecords.OrderByDescending(t => t.WeekStart).ToListAsync();
            return records.Select(ToDto);
        });

        // Recording the payment takes the coin out of the coffers, once per week.
        taxes.MapPost("/", async (
            PaymentRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger, Calendar calendar) =>
        {
            var actor = await current.RequireAsync(Permissions.TaxesManage);
            var amount = Check.Amount(request.Amount, "Montant payé", Check.MaxGold);
            var monday = Calendar.WeekStartOf(request.WeekStart);
            if (monday > calendar.Today) throw RegistreException.Invalid("Cette semaine n'a pas commencé.");

            return await ledger.WriteAsync(async () =>
            {
                if (await db.TaxRecords.AnyAsync(t => t.WeekStart == monday))
                    throw RegistreException.Conflict("La taxe de cette semaine est déjà inscrite.");

                var totals = await TotalsAsync(db, calendar, monday);
                var forecast = await ForecastAsync(db, monday, totals.Result, request.SectorId);
                var sector = await db.TaxSectors.FindAsync(forecast.SectorId);
                if (sector != null) (await db.Settings.SingleAsync()).SectorId = sector.Id;

                var record = db.TaxRecords.Add(new TaxRecord
                {
                    WeekStart = monday,
                    Profit = forecast.Profit,
                    Taille = forecast.Taille,
                    Fee = forecast.Fee,
                    Citizenship = forecast.Citizenship,
                    SectorName = sector?.Name ?? "",
                    Amount = amount,
                    PaidAt = DateTimeOffset.UtcNow,
                }).Entity;

                if (amount > 0)
                {
                    await ledger.RecordAsync(new Movement
                    {
                        Kind = MovementKind.Tax,
                        Gold = -amount,
                        RecordedById = actor.Id,
                        Reason = $"Taxe de la semaine du {Calendar.Write(monday)}",
                    });
                }
                await db.SaveChangesAsync();
                return new { record.Id };
            });
        });

        api.MapGet("/reports/week", async (DateOnly week, RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            var actor = await current.RequireAsync(Permissions.ReportsExport);
            await current.RequireTabAsync(Tabs.Report);
            var start = Calendar.WeekStartOf(week);
            var (from, to) = calendar.Week(start);
            var end = start.AddDays(6);

            // Unrecorded coin has no date: it is part of the opening sum of every week.
            var opening = await db.Movements.Where(m => m.OccurredAt < from).SumAsync(m => m.Gold)
                + (await db.Settings.SingleAsync()).OffBookGold;
            var lines = await InventoryEndpoints
                .Project(db.Movements.Where(m => m.OccurredAt >= from && m.OccurredAt < to)
                    .OrderBy(m => m.OccurredAt).ThenBy(m => m.Id))
                .ToListAsync();

            var orders = await OrderEndpoints.WithDetails(db.Orders)
                .Where(o => (o.Date >= start && o.Date <= end) || (o.ClosedAt >= from && o.ClosedAt < to))
                .OrderBy(o => o.Date).ThenBy(o => o.Id)
                .ToListAsync();

            var contributions = lines
                .Where(l => l.Member is not null && l.Value != 0)
                .GroupBy(l => l.Member!)
                .Select(g => new ContributionDto(g.Key, g.Sum(l => l.Value)))
                .OrderByDescending(c => c.Value)
                .ToList();

            var totals = await TotalsAsync(db, calendar, start);
            var tax = await db.TaxRecords.SingleOrDefaultAsync(t => t.WeekStart == start);

            return new ReportDto(
                (await db.Settings.SingleAsync()).ClanName, start, end, actor.Name,
                opening, opening + lines.Sum(l => l.Gold),
                lines.Where(l => l.Gold > 0).Sum(l => l.Gold), -lines.Where(l => l.Gold < 0).Sum(l => l.Gold),
                lines, orders.Select(OrderEndpoints.ToDto).ToList(), contributions,
                totals, await ForecastAsync(db, start, totals.Result, null), tax is null ? null : ToDto(tax));
        });
    }

    private static TaxDto ToDto(TaxRecord t) =>
        new(t.Id, t.WeekStart, t.Profit, t.Taille, t.Fee, t.SectorName, t.Amount, t.PaidAt, t.Citizenship);

    private static async Task<TotalsDto> TotalsAsync(RegistreDbContext db, Calendar calendar, DateOnly monday)
    {
        var (from, to) = calendar.Week(monday);
        var sums = await db.Movements
            .Where(m => m.OccurredAt >= from && m.OccurredAt < to)
            .GroupBy(m => m.Kind)
            .Select(g => new { g.Key, Gold = g.Sum(m => m.Gold) })
            .ToDictionaryAsync(g => g.Key, g => Math.Abs(g.Gold));

        var purchases = sums.GetValueOrDefault(MovementKind.Purchase);
        var sales = sums.GetValueOrDefault(MovementKind.Sale);
        var expenses = sums.GetValueOrDefault(MovementKind.Expense);
        var salaries = sums.GetValueOrDefault(MovementKind.Salary);
        var paid = sums.GetValueOrDefault(MovementKind.ServicePaid);
        var rendered = sums.GetValueOrDefault(MovementKind.ServiceRendered);
        return new TotalsDto(purchases, sales, expenses, salaries, paid, rendered,
            sales + rendered - purchases - expenses - salaries - paid);
    }

    /// <summary>A progressive tax on the week's profit, plus the rent and the citizenships of that week.</summary>
    private static async Task<ForecastDto> ForecastAsync(
        RegistreDbContext db, DateOnly monday, decimal result, int? sectorId)
    {
        var profit = Math.Max(0, result);
        var brackets = await db.TaxBrackets.OrderBy(b => b.From).ToListAsync();
        var slices = brackets.Select((bracket, index) =>
        {
            decimal? to = index + 1 < brackets.Count ? brackets[index + 1].From : null;
            var taxable = Math.Max(0, Math.Min(profit, to ?? profit) - bracket.From);
            var tax = Math.Round(taxable * bracket.Rate / 100, 2, MidpointRounding.AwayFromZero);
            return new SliceDto(bracket.From, to, bracket.Rate, taxable, tax);
        }).ToList();

        var settings = await db.Settings.SingleAsync();
        var chosen = sectorId ?? settings.SectorId;
        var sector = await db.TaxSectors.FindAsync(chosen);
        var taille = slices.Sum(s => s.Tax);
        var charge = await db.WeekCharges.SingleOrDefaultAsync(c => c.WeekStart == monday);
        // The citizens rarely change: a week left blank takes up the last figure written.
        var citizens = charge?.Citizens ?? await db.WeekCharges.Where(c => c.WeekStart < monday)
            .OrderByDescending(c => c.WeekStart).Select(c => c.Citizens).FirstOrDefaultAsync();
        var fee = charge?.Rent ?? sector?.Fee ?? 0;
        var citizenship = citizens * settings.CitizenshipPrice;
        return new ForecastDto(
            profit, slices, taille, sector?.Id, fee, taille + fee + citizenship,
            charge?.Rent, citizens, settings.CitizenshipPrice, citizenship);
    }
}
