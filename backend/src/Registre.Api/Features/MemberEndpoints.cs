using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;
using Registre.Api.Data;

namespace Registre.Api.Features;

public record RankRequest(string Name, List<string> Permissions, List<string>? Tabs = null);
public record RankDto(
    int Id, string Name, IReadOnlyList<string> Permissions, IReadOnlyList<string> Tabs, bool IsFounder, bool IsDefault,
    int MemberCount);

public record MemberRequest(string Name, string? Race, string? Notes, int RankId, string? Login, string? Password);
public record MemberDto(
    int Id, string Name, string Race, string Notes, int RankId, string Rank, string? Login,
    DateTimeOffset JoinedAt, DateTimeOffset? LeftAt, decimal Contribution,
    int Tickets, decimal WeekSales, decimal Sales, decimal Purchases, DateOnly? LastTicket, bool Waiting);

public record ParticipationDto(int Id, string Name, string Rank, decimal Contribution);
public record ParticipationRequest(decimal Amount, string? Reason, bool Secret);
public record SupplyRequest(
    int ItemId, int Quantity, bool AddToStock, bool CountInParticipation, string? Reason, bool Secret);
public record SupplyDto(string Item, int Quantity);

public static class MemberEndpoints
{
    public static void MapMembers(this IEndpointRouteBuilder api)
    {
        // Who brought what.
        api.MapGet("/participations", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireTabAsync(Tabs.Participations);
            var totals = await ContributionsAsync(db);
            var active = await db.Members.Include(m => m.Rank).Where(m => m.LeftAt == null).ToListAsync();
            // Those still waiting at the door have no share to show.
            return active
                .Where(m => !m.Rank.IsDefault || totals.ContainsKey(m.Id))
                .Select(m => new ParticipationDto(m.Id, m.Name, m.Rank.Name, totals.GetValueOrDefault(m.Id)))
                .OrderByDescending(p => p.Contribution).ThenBy(p => p.Name);
        });

        api.MapGet("/participations/{id:int}/supplies", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireTabAsync(Tabs.Participations);
            return await SuppliesAsync(db, id);
        });

        // Wares added to or taken from what a member brought; the stock and their share follow only if asked.
        api.MapPost("/participations/{id:int}/supplies", async (
            int id, SupplyRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAdminAsync();
            var quantity = request.Quantity;
            if (quantity is < -Check.MaxQuantity or > Check.MaxQuantity)
                throw RegistreException.Invalid("Quantité : nombre trop grand ou invalide.");
            if (quantity == 0) throw RegistreException.Invalid("Rien à corriger.");
            var reason = Check.Text(request.Reason);

            return await ledger.WriteAsync(async () =>
            {
                var member = await db.Members.SingleOrDefaultAsync(m => m.Id == id && m.LeftAt == null)
                    ?? throw RegistreException.Invalid("Ce membre ne figure pas au registre.");
                var item = await db.Items.FindAsync(request.ItemId)
                    ?? throw RegistreException.Invalid("Marchandise inconnue.");
                var brought = (await SuppliesAsync(db, id)).SingleOrDefault(s => s.Item == item.Name)?.Quantity ?? 0;
                if (brought + quantity < 0 && quantity < 0)
                    throw RegistreException.Conflict($"{member.Name} n'a pas fourni autant de « {item.Name} ».");

                var line = new Movement
                {
                    Kind = request.AddToStock ? MovementKind.Adjustment : MovementKind.Participation,
                    MemberId = id,
                    RecordedById = actor.Id,
                    ItemId = request.AddToStock ? item.Id : null,
                    Quantity = request.AddToStock ? quantity : 0,
                    Value = request.CountInParticipation ? quantity * item.ContributionValue : 0,
                    // Without a ware on the line, the remark says which one it was.
                    Reason = request.AddToStock
                        ? reason
                        : $"{quantity:+0;-0} {item.Name}{(reason.Length == 0 ? "" : $" : {reason}")}",
                };
                if (request.Secret)
                {
                    member.CarriedContribution += line.Value;
                    await ledger.CarrySupplyAsync(id, item.Id, quantity);
                    await ledger.ApplyOffBookAsync(line);
                }
                else
                {
                    if (!request.AddToStock) await ledger.CarrySupplyAsync(id, item.Id, quantity);
                    await ledger.RecordAsync(line);
                }
                return Results.NoContent();
            });
        });

        // A participation set by hand, written in the register or kept from it.
        api.MapPost("/participations/{id:int}", async (
            int id, ParticipationRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAdminAsync();
            var amount = Math.Sign(request.Amount) * Check.Amount(Math.Abs(request.Amount), "Montant", Check.MaxGold);
            if (amount == 0) throw RegistreException.Invalid("Rien à corriger.");

            return await ledger.WriteAsync(async () =>
            {
                var member = await db.Members.SingleOrDefaultAsync(m => m.Id == id && m.LeftAt == null)
                    ?? throw RegistreException.Invalid("Ce membre ne figure pas au registre.");
                if (request.Secret) member.CarriedContribution += amount;
                db.Movements.Add(new Movement
                {
                    Kind = MovementKind.Participation,
                    OccurredAt = DateTimeOffset.UtcNow,
                    MemberId = id,
                    RecordedById = actor.Id,
                    Value = amount,
                    Reason = Check.Text(request.Reason),
                    IsSecret = request.Secret,
                });
                return Results.NoContent();
            });
        });

        var members = api.MapGroup("/members");

        members.MapGet("/", async (RegistreDbContext db, CurrentMember current, Calendar calendar) =>
        {
            var viewer = await current.RequireAsync(Permissions.RegisterView);
            var seesLogins = viewer.Rank.Permissions.Contains(Permissions.MembersManage);
            var totals = await ContributionsAsync(db);
            var tickets = (await db.Orders.Include(o => o.Lines)
                    .Where(o => o.Status != OrderStatus.Cancelled)
                    .ToListAsync())
                .ToLookup(o => o.HandlerId);
            var monday = Calendar.WeekStartOf(calendar.Today);
            var all = await db.Members.Include(m => m.Rank).Where(m => !m.Erased).OrderBy(m => m.Name).ToListAsync();

            return all.Select(m =>
            {
                var own = tickets[m.Id].ToList();
                var done = own.Where(o => o.Status == OrderStatus.Fulfilled).ToList();
                decimal Sum(IEnumerable<Order> orders) => orders.Sum(o => o.Lines.Sum(l => l.Quantity * l.UnitPrice));
                return new MemberDto(
                    m.Id, m.Name, m.Race, m.Notes, m.RankId, m.Rank.Name, seesLogins ? m.Login : null,
                    m.JoinedAt, m.LeftAt, totals.GetValueOrDefault(m.Id),
                    own.Count,
                    Sum(done.Where(o => o.Type.BringsCoin() && o.Date >= monday)),
                    Sum(done.Where(o => o.Type.BringsCoin())),
                    Sum(done.Where(o => !o.Type.BringsCoin())),
                    own.Count == 0 ? null : own.Max(o => o.Date), m.Rank.IsDefault);
            });
        });

        members.MapPost("/", async (MemberRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.MembersManage);
            return await ledger.WriteAsync(async () =>
            {
                var member = new Member { Name = "", JoinedAt = DateTimeOffset.UtcNow };
                await ApplyAsync(db, actor, member, request);
                db.Members.Add(member);
                await db.SaveChangesAsync();
                return new { member.Id };
            });
        });

        members.MapPut("/{id:int}", async (int id, MemberRequest request, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.MembersManage);
            return await ledger.WriteAsync(async () =>
            {
                var member = await LoadAsync(db, actor, id);
                await ApplyAsync(db, actor, member, request);
                return new { member.Id };
            });
        });

        // A departure keeps the member's lines in the ledger.
        members.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.MembersManage);
            return await ledger.WriteAsync(async () =>
            {
                var member = await LoadAsync(db, actor, id);
                if (member.Id == actor.Id) throw RegistreException.Invalid("Vous ne pouvez pas vous retirer vous-même du clan.");
                if (member.Rank.IsFounder) await GuardLastFounderAsync(db, member.Id);

                member.LeftAt = DateTimeOffset.UtcNow;
                member.Login = null;
                member.PasswordHash = null;
                member.SessionVersion++;
                return new { member.Id };
            });
        });

        // Struck for good: the account and the leaf go, the name stays on what was written.
        members.MapPost("/{id:int}/erase", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAdminAsync();
            return await ledger.WriteAsync(async () =>
            {
                var member = await LoadAsync(db, actor, id);
                if (member.Id == actor.Id) throw RegistreException.Invalid("Vous ne pouvez pas vous retirer vous-même du clan.");
                if (member.Rank.IsFounder) await GuardLastFounderAsync(db, member.Id);

                member.Erased = true;
                // Nothing shows the rank any more, and it must not keep that rank from being removed.
                member.Rank = await db.Ranks.SingleAsync(r => r.IsDefault);
                member.LeftAt ??= DateTimeOffset.UtcNow;
                member.Login = null;
                member.PasswordHash = null;
                member.Race = "";
                member.Notes = "";
                member.SessionVersion++;
                foreach (var order in await db.RecurringOrders.Where(o => o.ContributorId == id).ToListAsync())
                    order.ContributorId = null;
                return Results.NoContent();
            });
        });

        members.MapPost("/{id:int}/reinstate", async (int id, RegistreDbContext db, CurrentMember current, Ledger ledger) =>
        {
            var actor = await current.RequireAsync(Permissions.MembersManage);
            return await ledger.WriteAsync(async () =>
            {
                var member = await LoadAsync(db, actor, id);
                member.LeftAt = null;
                return new { member.Id };
            });
        });

        var ranks = api.MapGroup("/ranks");

        ranks.MapGet("/", async (RegistreDbContext db, CurrentMember current) =>
        {
            await current.RequireAsync(Permissions.RegisterView);
            return await db.Ranks.OrderBy(r => r.Id)
                .Select(r => new RankDto(r.Id, r.Name, r.Permissions, r.Tabs, r.IsFounder, r.IsDefault,
                    db.Members.Count(m => m.RankId == r.Id && m.LeftAt == null)))
                .ToListAsync();
        });

        ranks.MapPost("/", async (RankRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            var actor = await current.RequireAsync(Permissions.RanksManage);
            var rank = new Rank
            {
                Name = Check.Name(request.Name, "Nom du rôle"),
                Permissions = Grant(actor, request.Permissions),
                Tabs = Show(actor, request.Tabs),
            };
            db.Ranks.Add(rank);
            await db.SaveChangesAsync();
            return new { rank.Id };
        });

        ranks.MapPut("/{id:int}", async (int id, RankRequest request, RegistreDbContext db, CurrentMember current) =>
        {
            var actor = await current.RequireAsync(Permissions.RanksManage);
            var rank = await db.Ranks.FindAsync(id) ?? throw RegistreException.NotFound();
            GuardAuthority(actor, rank);
            rank.Name = Check.Name(request.Name, "Nom du rôle");
            // The waiting rank is open to anyone who signs up: it can never be granted anything.
            if (!rank.IsFounder && !rank.IsDefault)
            {
                rank.Permissions = Grant(actor, request.Permissions);
                if (request.Tabs is not null) rank.Tabs = Show(actor, request.Tabs);
            }
            await db.SaveChangesAsync();
            return new { rank.Id };
        });

        ranks.MapDelete("/{id:int}", async (int id, RegistreDbContext db, CurrentMember current) =>
        {
            var actor = await current.RequireAsync(Permissions.RanksManage);
            var rank = await db.Ranks.FindAsync(id) ?? throw RegistreException.NotFound();
            GuardAuthority(actor, rank);
            if (rank.IsFounder) throw RegistreException.Invalid("Le rôle des fondateurs ne peut pas être supprimé.");
            if (rank.IsDefault) throw RegistreException.Invalid("Le rôle des nouveaux comptes ne peut pas être supprimé.");
            if (await db.Members.AnyAsync(m => m.RankId == id))
                throw RegistreException.Conflict("Des membres ont encore ce rôle.");
            db.Ranks.Remove(rank);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }

    private static async Task<List<SupplyDto>> SuppliesAsync(RegistreDbContext db, int memberId)
    {
        var written = await db.Movements
            .Where(m => m.MemberId == memberId && m.ItemId != null)
            .GroupBy(m => m.Item!.Name)
            .Select(g => new SupplyDto(g.Key, g.Sum(m => m.Quantity)))
            .ToListAsync();
        var carried = await db.CarriedSupplies.Where(c => c.MemberId == memberId)
            .Select(c => new SupplyDto(c.Item.Name, c.Quantity))
            .ToListAsync();
        return written.Concat(carried)
            .GroupBy(s => s.Item)
            .Select(g => new SupplyDto(g.Key, g.Sum(s => s.Quantity)))
            .Where(s => s.Quantity != 0)
            .OrderBy(s => s.Item)
            .ToList();
    }

    private static async Task<Dictionary<int, decimal>> ContributionsAsync(RegistreDbContext db)
    {
        var totals = await db.Movements
            .Where(m => m.MemberId != null)
            .GroupBy(m => m.MemberId!.Value)
            .Select(g => new { g.Key, Total = g.Sum(m => m.Value) })
            .ToDictionaryAsync(g => g.Key, g => g.Total);
        foreach (var carried in await db.Members.Where(m => m.CarriedContribution != 0)
                     .Select(m => new { m.Id, m.CarriedContribution })
                     .ToListAsync())
            totals[carried.Id] = totals.GetValueOrDefault(carried.Id) + carried.CarriedContribution;
        return totals;
    }

    /// <summary>Nobody may act on a rank holding powers they lack themselves.</summary>
    private static void GuardAuthority(Member actor, Rank rank)
    {
        if (actor.Rank.IsFounder) return;
        if (rank.IsFounder || rank.Permissions.Except(actor.Rank.Permissions).Any())
            throw RegistreException.Forbidden("Ce rôle dépasse votre autorité.");
    }

    private static List<string> Grant(Member actor, List<string>? requested)
    {
        var permissions = (requested ?? []).Distinct().ToList();
        if (permissions.Except(Permissions.All).Any()) throw RegistreException.Invalid("Droit inconnu.");
        if (permissions.Except(actor.Rank.Permissions).Any())
            throw RegistreException.Forbidden("Vous ne pouvez donner un droit que vous n'avez pas.");
        return permissions;
    }

    private static List<string> Show(Member actor, List<string>? requested)
    {
        var tabs = (requested ?? []).Distinct().ToList();
        if (tabs.Except(Tabs.All).Any()) throw RegistreException.Invalid("Onglet inconnu.");
        if (tabs.Any(tab => !actor.Rank.Shows(tab)))
            throw RegistreException.Forbidden("Vous ne pouvez pas donner un onglet auquel vous n'avez pas accès.");
        return tabs;
    }

    private static async Task<Member> LoadAsync(RegistreDbContext db, Member actor, int id)
    {
        var member = await db.Members.Include(m => m.Rank).SingleOrDefaultAsync(m => m.Id == id && !m.Erased)
            ?? throw RegistreException.NotFound();
        GuardAuthority(actor, member.Rank);
        return member;
    }

    private static async Task GuardLastFounderAsync(RegistreDbContext db, int memberId)
    {
        var others = await db.Members.AnyAsync(m =>
            m.Id != memberId && m.Rank.IsFounder && m.LeftAt == null && m.PasswordHash != null);
        if (!others) throw RegistreException.Conflict("Le clan ne peut rester sans chef.");
    }

    private static async Task ApplyAsync(RegistreDbContext db, Member actor, Member member, MemberRequest request)
    {
        var rank = await db.Ranks.FindAsync(request.RankId) ?? throw RegistreException.Invalid("Rôle inconnu.");
        GuardAuthority(actor, rank);
        if (member.Id != 0 && member.Rank.IsFounder && !rank.IsFounder) await GuardLastFounderAsync(db, member.Id);

        var name = Check.Name(request.Name, "Nom");
        var lowered = name.ToLower();
        if (await db.Members.AnyAsync(m => !m.Erased && m.Id != member.Id && m.Name.ToLower() == lowered))
            throw RegistreException.Conflict("Ce nom figure déjà au registre.");

        member.Name = name;
        member.Race = Check.Text(request.Race);
        member.Notes = Check.Text(request.Notes);
        member.RankId = rank.Id;
        member.Rank = rank;

        // A blank login leaves the member listed without access to the register.
        var login = string.IsNullOrWhiteSpace(request.Login) ? null : Passwords.Login(request.Login);
        if (login is null)
        {
            if (member.Id == actor.Id) throw RegistreException.Invalid("Vous ne pouvez pas supprimer votre propre accès.");
            if (member.Id != 0 && rank.IsFounder && member.Login != null) await GuardLastFounderAsync(db, member.Id);
            member.PasswordHash = null;
            member.SessionVersion++;
        }
        else if (!string.IsNullOrEmpty(request.Password))
        {
            // One's own password asks for the old one, on its dedicated page.
            if (member.Id == actor.Id)
                throw RegistreException.Invalid("Changez votre propre mot de passe depuis la page « Mot de passe ».");
            member.PasswordHash = Passwords.Hash(member, request.Password);
            member.SessionVersion++;
        }
        else if (member.PasswordHash is null)
        {
            throw RegistreException.Invalid("Donnez un mot de passe à ce nouvel accès.");
        }
        member.Login = login;
    }
}
