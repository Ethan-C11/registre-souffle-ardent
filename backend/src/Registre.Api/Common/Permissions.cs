namespace Registre.Api.Common;

public static class Permissions
{
    public const string RegisterView = "register.view";
    public const string ExpensesSubmit = "expenses.submit";
    public const string ExpensesManage = "expenses.manage";
    public const string SalariesPay = "salaries.pay";
    public const string InventoryManage = "inventory.manage";
    public const string InventoryAdjust = "inventory.adjust";
    public const string MovementsRecord = "movements.record";
    public const string MembersManage = "members.manage";
    public const string RanksManage = "ranks.manage";
    public const string OrdersManage = "orders.manage";
    public const string OrdersFulfill = "orders.fulfill";
    public const string SuppliersManage = "suppliers.manage";
    public const string TaxesManage = "taxes.manage";
    public const string ReportsExport = "reports.export";
    public const string SecretAccess = "secret.access";

    public static readonly IReadOnlyList<string> All =
    [
        RegisterView,
        ExpensesSubmit,
        ExpensesManage,
        SalariesPay,
        InventoryManage,
        InventoryAdjust,
        MovementsRecord,
        MembersManage,
        RanksManage,
        OrdersManage,
        OrdersFulfill,
        SuppliersManage,
        TaxesManage,
        ReportsExport,
        SecretAccess,
    ];
}
