namespace Registre.Api.Data;

/// <summary>An entry that may be hidden. Hidden ones are numbered apart so public numbers show no gap.</summary>
public interface ISecretable
{
    int Id { get; }
    bool IsSecret { get; }
}

public class Rank
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<string> Permissions { get; set; } = [];
    public bool IsFounder { get; set; }
}

public class Member
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Race { get; set; } = "";
    public string Notes { get; set; } = "";
    public int RankId { get; set; }
    public Rank Rank { get; set; } = null!;
    public string? Login { get; set; }
    public string? PasswordHash { get; set; }
    public int SessionVersion { get; set; }
    public DateTimeOffset JoinedAt { get; set; }
    public DateTimeOffset? LeftAt { get; set; }
}

public class Item
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Category { get; set; } = "";
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public long BuyPrice { get; set; }
    public long SellPrice { get; set; }
    public long ContributionValue { get; set; }
    public bool Archived { get; set; }
}

public enum MovementKind
{
    Deposit,
    Withdrawal,
    Adjustment,
    Sale,
    Purchase,
    Tax,
}

/// <summary>One line of the ledger. Quantity, Gold and Value are signed from the clan's point of view.</summary>
public class Movement : ISecretable
{
    public int Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public MovementKind Kind { get; set; }
    public int? ItemId { get; set; }
    public Item? Item { get; set; }
    public int Quantity { get; set; }
    public long Gold { get; set; }
    public long Value { get; set; }
    public int? MemberId { get; set; }
    public Member? Member { get; set; }
    public int RecordedById { get; set; }
    public Member RecordedBy { get; set; } = null!;
    public int? OrderId { get; set; }
    public Order? Order { get; set; }
    public string Reason { get; set; } = "";
    public bool IsSecret { get; set; }
}

public enum TradeType
{
    Sale,
    Purchase,
}

public enum OrderStatus
{
    Open,
    Fulfilled,
    Cancelled,
}

public class Order : ISecretable
{
    public int Id { get; set; }
    public TradeType Type { get; set; }
    public OrderStatus Status { get; set; }
    public required string Counterparty { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string Notes { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public bool IsSecret { get; set; }
    public int CreatedById { get; set; }
    public Member CreatedBy { get; set; } = null!;
    public DateTimeOffset CreatedAt { get; set; }
    public int? ClosedById { get; set; }
    public Member? ClosedBy { get; set; }
    public DateTimeOffset? ClosedAt { get; set; }
    public int? RecurringOrderId { get; set; }
    public RecurringOrder? RecurringOrder { get; set; }
    public List<OrderLine> Lines { get; set; } = [];
}

public class OrderLine
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public int Quantity { get; set; }
    public long UnitPrice { get; set; }
}

public class RecurringOrder : ISecretable
{
    public int Id { get; set; }
    public required string Label { get; set; }
    public TradeType Type { get; set; }
    public required string Counterparty { get; set; }
    public int? SupplierId { get; set; }
    public Supplier? Supplier { get; set; }
    public string Notes { get; set; } = "";
    public int IntervalDays { get; set; }
    public DateOnly NextDate { get; set; }
    public bool Active { get; set; } = true;
    public bool IsSecret { get; set; }
    public List<RecurringOrderLine> Lines { get; set; } = [];
}

public class RecurringOrderLine
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public int Quantity { get; set; }
    public long UnitPrice { get; set; }
}

public class Supplier
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Location { get; set; } = "";
    public string Notes { get; set; } = "";
    public List<SupplierProduct> Products { get; set; } = [];
}

public class SupplierProduct
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public long Price { get; set; }
}

public class TaxRecord
{
    public int Id { get; set; }
    public DateOnly WeekStart { get; set; }
    public long Revenue { get; set; }
    public decimal Rate { get; set; }
    public long Amount { get; set; }
    public string Note { get; set; } = "";
    public DateTimeOffset? PaidAt { get; set; }
}

public class ClanSettings
{
    public int Id { get; set; }
    public string ClanName { get; set; } = "Le Souffle Ardent";
    public decimal TaxRate { get; set; } = 10;
}
