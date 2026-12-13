using Microsoft.EntityFrameworkCore;
using Registre.Api.Data;

namespace Registre.Api.Common;

/// <summary>
/// The only way to touch stock and coffers: neither can ever go below zero.
/// </summary>
public class Ledger(RegistreDbContext db)
{
    private const long LockKey = 4201;

    /// <summary>Runs a write in a transaction, one scribe at a time.</summary>
    public async Task<T> WriteAsync<T>(Func<Task<T>> write)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({LockKey})");
        var result = await write();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return result;
    }

    /// <summary>What the coffers hold: every visible movement, and the net of what none accounts for.</summary>
    public async Task<decimal> CoffersAsync() =>
        await db.Movements.SumAsync(m => m.Gold) + (await db.Settings.SingleAsync()).OffBookGold;

    /// <summary>Must be called inside <see cref="WriteAsync{T}"/>.</summary>
    public async Task RecordAsync(Movement movement)
    {
        if (movement.ItemId is { } itemId) await MoveStockAsync(itemId, movement.Quantity);
        if (movement.Gold != 0) await CheckCoffersAsync(movement.Gold);

        if (movement.OccurredAt == default) movement.OccurredAt = DateTimeOffset.UtcNow;
        db.Movements.Add(movement);
    }

    /// <summary>Gives the participation value of wares coming in to the member who brought them.</summary>
    public async Task CreditAsync(Movement movement, int? contributorId)
    {
        if (contributorId is null || movement.ItemId is null || movement.Quantity <= 0) return;
        var item = await db.Items.FindAsync(movement.ItemId) ?? throw RegistreException.NotFound("Marchandise inconnue.");
        movement.MemberId = contributorId;
        movement.Value = movement.Quantity * item.ContributionValue;
    }

    public async Task<int?> CheckContributorAsync(int? contributorId)
    {
        if (contributorId is null) return null;
        if (!await db.Members.AnyAsync(m => m.Id == contributorId && m.LeftAt == null))
            throw RegistreException.Invalid("Ce membre ne figure pas au registre.");
        return contributorId;
    }

    /// <summary>
    /// Changes stock and coin outside the register: the line kept is secret. Must be called inside
    /// <see cref="WriteAsync{T}"/>.
    /// </summary>
    public async Task ApplyOffBookAsync(Movement line)
    {
        if (line.ItemId is { } id) await MoveStockAsync(id, line.Quantity);
        if (line.Gold != 0)
        {
            await CheckCoffersAsync(line.Gold);
            (await db.Settings.SingleAsync()).OffBookGold += line.Gold;
        }

        line.IsSecret = true;
        line.OccurredAt = DateTimeOffset.UtcNow;
        db.Movements.Add(line);
    }

    /// <summary>
    /// Erases lines while keeping what they did: coin, participation and wares brought are carried over. Must be
    /// called inside <see cref="WriteAsync{T}"/>.
    /// </summary>
    public async Task ForgetAsync(IReadOnlyCollection<Movement> lines)
    {
        var counted = lines.Where(m => !m.IsSecret).ToList();
        (await db.Settings.SingleAsync()).OffBookGold += counted.Sum(m => m.Gold);

        foreach (var own in counted.Where(m => m.MemberId != null).GroupBy(m => m.MemberId!.Value))
        {
            (await db.Members.FindAsync(own.Key))!.CarriedContribution += own.Sum(m => m.Value);
            foreach (var wares in own.Where(m => m.ItemId != null && m.Quantity != 0).GroupBy(m => m.ItemId!.Value))
                await CarrySupplyAsync(own.Key, wares.Key, wares.Sum(m => m.Quantity));
        }

        db.Movements.RemoveRange(lines);
    }

    /// <summary>Notes wares a member brought that no line of the ledger accounts for.</summary>
    public async Task CarrySupplyAsync(int memberId, int itemId, int quantity)
    {
        var carried = await db.CarriedSupplies
            .SingleOrDefaultAsync(c => c.MemberId == memberId && c.ItemId == itemId);
        if (carried is null)
            db.CarriedSupplies.Add(carried = new CarriedSupply { MemberId = memberId, ItemId = itemId });
        carried.Quantity += quantity;
    }

    /// <summary>Erases lines and what they did. Must be called inside <see cref="WriteAsync{T}"/>.</summary>
    public async Task UndoAsync(IReadOnlyCollection<Movement> lines)
    {
        foreach (var line in lines.Where(m => m.ItemId != null && m.Quantity != 0))
            await MoveStockAsync(line.ItemId!.Value, -line.Quantity);
        var gold = lines.Where(m => !m.IsSecret).Sum(m => m.Gold);
        if (gold != 0) await CheckCoffersAsync(-gold);
        db.Movements.RemoveRange(lines);
    }

    private async Task MoveStockAsync(int itemId, int change)
    {
        var item = await db.Items.FindAsync(itemId) ?? throw RegistreException.NotFound("Marchandise inconnue.");
        if (item.Archived && change > 0)
            throw RegistreException.Conflict($"« {item.Name} » est supprimée : restaurez-la d'abord.");
        var quantity = (long)item.Quantity + change;
        if (quantity < 0) throw RegistreException.Conflict($"Les réserves de « {item.Name} » ne suffisent pas.");
        if (quantity > Check.MaxQuantity) throw RegistreException.Invalid("Les réserves ne peuvent en contenir autant.");
        item.Quantity = (int)quantity;
    }

    private async Task CheckCoffersAsync(decimal change)
    {
        var pending = db.ChangeTracker.Entries<Movement>()
            .Where(e => e.State == EntityState.Added && !e.Entity.IsSecret)
            .Sum(e => e.Entity.Gold);
        var coffers = await CoffersAsync() + pending + change;
        if (coffers < 0) throw RegistreException.Conflict("Les coffres ne contiennent pas assez de septims.");
        if (coffers > Check.MaxCoffers) throw RegistreException.Invalid("Les coffres ne peuvent en contenir autant.");
    }
}
