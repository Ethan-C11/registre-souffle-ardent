using Microsoft.EntityFrameworkCore;

namespace Registre.Api.Data;

public class RegistreDbContext(DbContextOptions<RegistreDbContext> options) : DbContext(options)
{
    public DbSet<Rank> Ranks => Set<Rank>();
    public DbSet<Member> Members => Set<Member>();
    public DbSet<Item> Items => Set<Item>();
    public DbSet<Movement> Movements => Set<Movement>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<RecurringOrder> RecurringOrders => Set<RecurringOrder>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<Client> Clients => Set<Client>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ExpenseNote> ExpenseNotes => Set<ExpenseNote>();
    public DbSet<TaxBracket> TaxBrackets => Set<TaxBracket>();
    public DbSet<TaxSector> TaxSectors => Set<TaxSector>();
    public DbSet<TaxRecord> TaxRecords => Set<TaxRecord>();
    public DbSet<ClanSettings> Settings => Set<ClanSettings>();

    public const int SecretNumberBase = 1_000_000_000;

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var entry in ChangeTracker.Entries<ISecretable>().ToList())
        {
            if (entry.State != EntityState.Added || !entry.Entity.IsSecret) continue;
            var sequence = SecretSequence(entry.Metadata.ClrType);
            var next = await Database
                .SqlQueryRaw<int>($"SELECT nextval('\"{sequence}\"')::int AS \"Value\"")
                .ToListAsync(ct);
            entry.Property(nameof(ISecretable.Id)).CurrentValue = next[0];
        }
        return await base.SaveChangesAsync(ct);
    }

    private static string SecretSequence(Type type) => $"Secret{type.Name}Numbers";

    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<Enum>().HaveConversion<string>();
        builder.Properties<decimal>().HavePrecision(18, 2);
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        foreach (var type in new[] { typeof(Movement), typeof(Order), typeof(RecurringOrder), typeof(ExpenseNote) })
        {
            model.HasSequence<int>(SecretSequence(type)).StartsAt(SecretNumberBase + 1);
        }

        model.Entity<Rank>().HasIndex(r => r.Name).IsUnique();
        model.Entity<Member>().HasIndex(m => m.Name).IsUnique();
        model.Entity<Member>().HasIndex(m => m.Login).IsUnique();
        model.Entity<Item>().HasIndex(i => i.Name).IsUnique();
        model.Entity<TaxRecord>().HasIndex(t => t.WeekStart).IsUnique();
        model.Entity<Movement>().HasIndex(m => m.OccurredAt);

        model.Entity<Member>().HasOne(m => m.Rank).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Movement>().HasOne(m => m.Member).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Movement>().HasOne(m => m.RecordedBy).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Order>().HasOne(o => o.CreatedBy).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Order>().HasOne(o => o.ClosedBy).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Order>().HasOne(o => o.Supplier).WithMany().OnDelete(DeleteBehavior.SetNull);
        model.Entity<Order>().HasOne(o => o.RecurringOrder).WithMany().OnDelete(DeleteBehavior.SetNull);
        model.Entity<Order>().HasOne(o => o.Client).WithMany().OnDelete(DeleteBehavior.SetNull);
        model.Entity<Order>().HasOne(o => o.Handler).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Item>().HasOne(i => i.Category).WithMany().OnDelete(DeleteBehavior.SetNull);
        model.Entity<ExpenseNote>().HasOne(e => e.Member).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<ExpenseNote>().HasOne(e => e.DecidedBy).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Category>().HasIndex(c => c.Name).IsUnique();
        model.Entity<Client>().HasIndex(c => c.Name).IsUnique();
        model.Entity<Supplier>().HasIndex(c => c.Name).IsUnique();
        model.Entity<TaxBracket>().HasIndex(b => b.From).IsUnique();
        model.Entity<TaxSector>().HasIndex(s => s.Name).IsUnique();

        model.Entity<Order>().HasMany(o => o.Lines).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        model.Entity<RecurringOrder>().HasMany(o => o.Lines).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        model.Entity<Supplier>().HasMany(s => s.Products).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
    }
}
