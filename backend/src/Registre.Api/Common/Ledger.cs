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

    /// <summary>What the coffers hold: every recorded movement, and the net of the unrecorded ones.</summary>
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
    /// Changes stock and coin without writing anything down. Must be called inside <see cref="WriteAsync{T}"/>.
    /// </summary>
    public async Task ApplyOffBookAsync(int? itemId, int quantity, decimal gold)
    {
        if (itemId is { } id) await MoveStockAsync(id, quantity);
        if (gold == 0) return;
        await CheckCoffersAsync(gold);
        (await db.Settings.SingleAsync()).OffBookGold += gold;
    }

    private async Task MoveStockAsync(int itemId, int change)
    {
        var item = await db.Items.FindAsync(itemId) ?? throw RegistreException.NotFound("Marchandise inconnue.");
        if (item.Archived && change > 0)
            throw RegistreException.Conflict($"« {item.Name} » est rayée du registre : rétablissez-la d'abord.");
        var quantity = (long)item.Quantity + change;
        if (quantity < 0) throw RegistreException.Conflict($"Les réserves de « {item.Name} » ne suffisent pas.");
        if (quantity > Check.MaxQuantity) throw RegistreException.Invalid("Les réserves ne peuvent en contenir autant.");
        item.Quantity = (int)quantity;
    }

    private async Task CheckCoffersAsync(decimal change)
    {
        var pending = db.ChangeTracker.Entries<Movement>()
            .Where(e => e.State == EntityState.Added)
            .Sum(e => e.Entity.Gold);
        var coffers = await CoffersAsync() + pending + change;
        if (coffers < 0) throw RegistreException.Conflict("Les coffres ne contiennent pas assez de septims.");
        if (coffers > Check.MaxCoffers) throw RegistreException.Invalid("Les coffres ne peuvent en contenir autant.");
    }
}
