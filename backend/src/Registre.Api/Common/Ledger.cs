using Microsoft.EntityFrameworkCore;
using Registre.Api.Data;

namespace Registre.Api.Common;

/// <summary>
/// The only way to write movements: stock and coffers can never go below zero. The open and the hidden
/// coffers are two separate purses, so that neither book ever shows what the other one spent.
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

    /// <summary>Must be called inside <see cref="WriteAsync{T}"/>.</summary>
    public async Task RecordAsync(Movement movement)
    {
        if (movement.ItemId is { } itemId)
        {
            var item = await db.Items.FindAsync(itemId) ?? throw RegistreException.NotFound("Marchandise inconnue.");
            if (item.Archived && movement.Quantity > 0)
                throw RegistreException.Conflict($"« {item.Name} » est rayée du registre : rétablissez-la d'abord.");
            var quantity = (long)item.Quantity + movement.Quantity;
            if (quantity < 0) throw RegistreException.Conflict($"Les réserves de « {item.Name} » ne suffisent pas.");
            if (quantity > Check.MaxQuantity) throw RegistreException.Invalid("Les réserves ne peuvent en contenir autant.");
            item.Quantity = (int)quantity;
        }

        if (movement.Gold != 0)
        {
            var pending = db.ChangeTracker.Entries<Movement>()
                .Where(e => e.State == EntityState.Added && e.Entity.IsSecret == movement.IsSecret)
                .Sum(e => e.Entity.Gold);
            var purse = await db.Movements.Where(m => m.IsSecret == movement.IsSecret).SumAsync(m => m.Gold) + pending;
            if (purse + movement.Gold < 0) throw RegistreException.Conflict("Les coffres ne contiennent pas assez de septims.");
            if (purse + movement.Gold > Check.MaxCoffers) throw RegistreException.Invalid("Les coffres ne peuvent en contenir autant.");
        }

        if (movement.OccurredAt == default) movement.OccurredAt = DateTimeOffset.UtcNow;
        db.Movements.Add(movement);
    }
}
