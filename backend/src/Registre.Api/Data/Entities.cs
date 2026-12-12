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
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public string Unit { get; set; } = "";
    public int Quantity { get; set; }
    public decimal BuyPrice { get; set; }
    public decimal SellPrice { get; set; }
    public decimal ContributionValue { get; set; }
    public bool Archived { get; set; }
}

/// <summary>A chapter of the stores, shown in roman numerals in the order of its number.</summary>
public class Category
{
    public int Id { get; set; }
    public int Number { get; set; }
    public required string Name { get; set; }
}

public enum MovementKind
{
    Deposit,
    Withdrawal,
    Adjustment,
    Sale,
    Purchase,
    Tax,
    ServiceRendered,
    ServicePaid,
    Expense,
    Salary,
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
    public decimal Gold { get; set; }
    public decimal Value { get; set; }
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
    ServiceRendered,
    ServicePaid,
}

public static class TradeTypes
{
    public static bool BringsCoin(this TradeType type) => type is TradeType.Sale or TradeType.ServiceRendered;

    public static bool MovesGoods(this TradeType type) => type is TradeType.Sale or TradeType.Purchase;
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
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
    /// <summary>The day the ticket counts for.</summary>
    public DateOnly Date { get; set; }
    /// <summary>The member whose sale or purchase this is, not necessarily who wrote it down.</summary>
    public int HandlerId { get; set; }
    public Member Handler { get; set; } = null!;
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
    public int? ItemId { get; set; }
    public Item? Item { get; set; }
    /// <summary>Describes a service; empty for wares.</summary>
    public string Label { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class RecurringOrder : ISecretable
{
    public int Id { get; set; }
    public required string Label { get; set; }
    public TradeType Type { get; set; }
    public required string Counterparty { get; set; }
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
    public int? ItemId { get; set; }
    public Item? Item { get; set; }
    /// <summary>Describes a service; empty for wares.</summary>
    public string Label { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}

public class Client
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Location { get; set; } = "";
    public string Notes { get; set; } = "";
    /// <summary>Known only through hidden tickets so far.</summary>
    public bool IsSecret { get; set; }
}

public class Supplier
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string Location { get; set; } = "";
    public string Notes { get; set; } = "";
    public bool IsSecret { get; set; }
    public List<SupplierProduct> Products { get; set; } = [];
}

public class SupplierProduct
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public decimal Price { get; set; }
}

public enum ExpenseStatus
{
    Pending,
    Paid,
    Refused,
}

/// <summary>Coin a member advanced for the clan and asks to be given back.</summary>
public class ExpenseNote : ISecretable
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = "";
    public ExpenseStatus Status { get; set; }
    public bool IsSecret { get; set; }
    public int? DecidedById { get; set; }
    public Member? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
}

public class TaxBracket
{
    public int Id { get; set; }
    /// <summary>Profit from which this rate applies, up to the next bracket.</summary>
    public decimal From { get; set; }
    public decimal Rate { get; set; }
}

/// <summary>A trade and the fixed weekly licence it pays.</summary>
public class TaxSector
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public decimal Fee { get; set; }
}

public class TaxRecord
{
    public int Id { get; set; }
    public DateOnly WeekStart { get; set; }
    public decimal Profit { get; set; }
    public decimal Taille { get; set; }
    public decimal Fee { get; set; }
    public string SectorName { get; set; } = "";
    /// <summary>What was actually paid, which may differ from the forecast.</summary>
    public decimal Amount { get; set; }
    public DateTimeOffset PaidAt { get; set; }
}

public class ClanSettings
{
    public int Id { get; set; }
    public string ClanName { get; set; } = "Le Souffle Ardent";
    public int? SectorId { get; set; }
}
