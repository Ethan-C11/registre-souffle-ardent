namespace Registre.Api.Data;

public class Rank
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<string> Permissions { get; set; } = [];
    /// <summary>The chapters shown to this rank; the founders see them all.</summary>
    public List<string> Tabs { get; set; } = [];
    public bool IsFounder { get; set; }
    /// <summary>The rank proposed when a name is added to the register.</summary>
    public bool IsDefault { get; set; }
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
    /// <summary>Struck for good: gone from every list, the name stays on what was written.</summary>
    public bool Erased { get; set; }
    /// <summary>Participation no line of the ledger accounts for any more.</summary>
    public decimal CarriedContribution { get; set; }
}

public class Item
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int? CategoryId { get; set; }
    public Category? Category { get; set; }
    public int Quantity { get; set; }
    public decimal BuyPrice { get; set; }
    public decimal SellPrice { get; set; }
    public decimal ContributionValue { get; set; }
    public bool Archived { get; set; }
    public string Notes { get; set; } = "";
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
    /// <summary>A change to the leaf of a ware: nothing moves, the annotation says what was rewritten.</summary>
    ItemChange,
    /// <summary>A participation set by hand: neither stock nor coin moves.</summary>
    Participation,
    /// <summary>Ingredients used up or a product made by following a recipe.</summary>
    Transformation,
}

/// <summary>One line of the ledger. Quantity, Gold and Value are signed from the clan's point of view.</summary>
public class Movement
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
    /// <summary>
    /// Read by admins only, and counted nowhere: what it did is already in the off-book coin, the stock and the
    /// carried participation.
    /// </summary>
    public bool IsSecret { get; set; }
}

/// <summary>What the clan knows how to make: some wares in, one ware out.</summary>
public class Recipe
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int ProductId { get; set; }
    public Item Product { get; set; } = null!;
    public int ProductQuantity { get; set; }
    public List<RecipeIngredient> Ingredients { get; set; } = [];
}

public class RecipeIngredient
{
    public int Id { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public int Quantity { get; set; }
}

/// <summary>Wares a member brought, whose lines were since forgotten.</summary>
public class CarriedSupply
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public int ItemId { get; set; }
    public Item Item { get; set; } = null!;
    public int Quantity { get; set; }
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

public class Order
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
    /// <summary>Who brought the wares of a purchase, and earns their participation value.</summary>
    public int? ContributorId { get; set; }
    public Member? Contributor { get; set; }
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

public class RecurringOrder
{
    public int Id { get; set; }
    public required string Label { get; set; }
    public TradeType Type { get; set; }
    public required string Counterparty { get; set; }
    public string Notes { get; set; } = "";
    public int IntervalDays { get; set; }
    public DateOnly NextDate { get; set; }
    public bool Active { get; set; } = true;
    /// <summary>Seen by admins only; carrying it out writes no ticket.</summary>
    public bool IsOffBook { get; set; }
    public int? ContributorId { get; set; }
    public Member? Contributor { get; set; }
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
    public decimal Price { get; set; }
}

public enum ExpenseStatus
{
    Pending,
    Paid,
    Refused,
}

/// <summary>Coin a member advanced for the clan and asks to be given back.</summary>
public class ExpenseNote
{
    public int Id { get; set; }
    public int MemberId { get; set; }
    public Member Member { get; set; } = null!;
    public DateOnly Date { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = "";
    public ExpenseStatus Status { get; set; }
    public int? DecidedById { get; set; }
    public Member? DecidedBy { get; set; }
    public DateTimeOffset? DecidedAt { get; set; }
}

public class TaxBracket
{
    public int Id { get; set; }
    /// <summary>Sum from which this rate applies, up to the next bracket.</summary>
    public decimal From { get; set; }
    public decimal Rate { get; set; }
}

public class TaxRecord
{
    public int Id { get; set; }
    public DateOnly WeekStart { get; set; }
    /// <summary>The sum the rates applied to.</summary>
    public decimal Base { get; set; }
    public decimal Tax { get; set; }
    public decimal Rent { get; set; }
    public decimal Citizenship { get; set; }
    /// <summary>What was actually paid, which may differ from the forecast.</summary>
    public decimal Amount { get; set; }
    public DateTimeOffset PaidAt { get; set; }
}

/// <summary>What changes from one week to the next: the rent asked and the citizenships to pay.</summary>
public class WeekCharge
{
    public int Id { get; set; }
    public DateOnly WeekStart { get; set; }
    /// <summary>Without one, the rent of the scale applies.</summary>
    public decimal? Rent { get; set; }
    public int Citizens { get; set; }
}

public class ClanSettings
{
    public int Id { get; set; }
    public string ClanName { get; set; } = "Le Souffle Ardent";
    /// <summary>The usual rent and number of citizenships, which a week may change.</summary>
    public decimal Rent { get; set; }
    public int Citizens { get; set; }
    public decimal CitizenshipPrice { get; set; }
    /// <summary>On profit, what was paid out is taken off; otherwise the tax is on turnover.</summary>
    public bool TaxOnProfit { get; set; } = true;
    public List<string> TaxBase { get; set; } = [.. Common.TaxFlows.All];
    public List<string> TabOrder { get; set; } = [];
    /// <summary>Net coin no visible line accounts for: off-book dealings and forgotten lines.</summary>
    public decimal OffBookGold { get; set; }
}
