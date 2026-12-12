using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record ExpenseRequest(int MemberId, DateOnly? Date, decimal Amount, string Reason, bool IsSecret);
public record ExpenseDto(
    int Id, int MemberId, string Member, DateOnly Date, decimal Amount, string Reason, ExpenseStatus Status,
    bool IsSecret, string? DecidedBy, DateTimeOffset? DecidedAt);
public record SalaryRequest(int MemberId, decimal Amount, string? Reason, bool IsSecret);

public static class ExpenseEndpoints
{
    public static void MapExpenses(this IEndpointRouteBuilder api)
    {
        var expenses = api.MapGroup("/expenses");

        expenses.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            var secrets = await current.SeesSecretsAsync();
            var visible = db.ExpenseNotes.Where(e => secrets || !e.IsSecret);
            var pending = await Project(visible.Where(e => e.Status == ExpenseStatus.Pending)).ToListAsync();
            var decided = await Project(visible.Where(e => e.Status != ExpenseStatus.Pending)
                    .OrderByDescending(e => e.Date).Take(300))
                .ToListAsync();
            return pending.Concat(decided).OrderByDescending(e => e.Date).ThenByDescending(e => e.Id);
        });

        expenses.MapPost("/", async (ExpenseRequest request, RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            await current.RequireAsync(Permissions.ExpensesSubmit);
            await current.GuardSecretAsync(request.IsSecret);
            var date = Calendar.Check(request.Date ?? calendar.Today);
            if (date > calendar.Today) throw RegistreException.Invalid("Une note ne peut être datée de demain.");
            var amount = Check.Amount(request.Amount, "Montant", Check.MaxGold);
            if (amount == 0) throw RegistreException.Invalid("Une note sans montant ne réclame rien.");
            if (!await db.Members.AnyAsync(m => m.Id == request.MemberId && m.LeftAt == null))
                throw RegistreException.Invalid("Ce membre ne figure pas au registre.");

            var note = new ExpenseNote
            {
                MemberId = request.MemberId,
                Date = date,
                Amount = amount,
                Reason = Check.Name(request.Reason, "Motif"),
                IsSecret = request.IsSecret,
            };
            db.ExpenseNotes.Add(note);
            await db.SaveChangesAsync();
            return new { note.Id };
        });

        // Paying a note is what takes the coin out of the coffers.
        expenses.MapPost("/{id:int}/pay", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.ExpensesManage);
            var secrets = await current.SeesSecretsAsync();
            return await ledger.WriteAsync(async () =>
            {
                var note = await PendingAsync(db, id, secrets);
                await ledger.RecordAsync(new Movement
                {
                    Kind = MovementKind.Expense,
                    MemberId = note.MemberId,
                    RecordedById = actor.Id,
                    Gold = -note.Amount,
                    Reason = note.Reason,
                    IsSecret = note.IsSecret,
                });
                Decide(note, ExpenseStatus.Paid, actor);
                return Results.NoContent();
            });
        });

        expenses.MapPost("/{id:int}/refuse", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.ExpensesManage);
            var secrets = await current.SeesSecretsAsync();
            return await ledger.WriteAsync(async () =>
            {
                Decide(await PendingAsync(db, id, secrets), ExpenseStatus.Refused, actor);
                return Results.NoContent();
            });
        });

        api.MapPost("/salaries", async (SalaryRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.SalariesPay);
            await current.GuardSecretAsync(request.IsSecret);
            var amount = Check.Amount(request.Amount, "Salaire", Check.MaxGold);
            if (amount == 0) throw RegistreException.Invalid("Rien à verser.");

            return await ledger.WriteAsync(async () =>
            {
                if (!await db.Members.AnyAsync(m => m.Id == request.MemberId && m.LeftAt == null))
                    throw RegistreException.Invalid("Ce membre ne figure pas au registre.");
                await ledger.RecordAsync(new Movement
                {
                    Kind = MovementKind.Salary,
                    MemberId = request.MemberId,
                    RecordedById = actor.Id,
                    Gold = -amount,
                    Reason = Check.Text(request.Reason),
                    IsSecret = request.IsSecret,
                });
                return Results.NoContent();
            });
        });
    }

    private static IQueryable<ExpenseDto> Project(IQueryable<ExpenseNote> query) => query.Select(e => new ExpenseDto(
        e.Id, e.MemberId, e.Member.Name, e.Date, e.Amount, e.Reason, e.Status, e.IsSecret,
        e.DecidedBy!.Name, e.DecidedAt));

    private static async Task<ExpenseNote> PendingAsync(RegistreDbContext db, int id, bool secrets)
    {
        var note = await db.ExpenseNotes.SingleOrDefaultAsync(e => e.Id == id && (secrets || !e.IsSecret))
            ?? throw RegistreException.NotFound();
        if (note.Status != ExpenseStatus.Pending) throw RegistreException.Conflict("Cette note est déjà réglée.");
        return note;
    }

    private static void Decide(ExpenseNote note, ExpenseStatus status, Member actor)
    {
        note.Status = status;
        note.DecidedById = actor.Id;
        note.DecidedAt = DateTimeOffset.UtcNow;
    }
}
