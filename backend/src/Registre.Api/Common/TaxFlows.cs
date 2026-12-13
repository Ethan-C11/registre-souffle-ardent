namespace Registre.Api.Common;

/// <summary>The flows of a week the tax can be taken on.</summary>
public static class TaxFlows
{
    public const string Sales = "sales";
    public const string ServicesRendered = "servicesRendered";
    public const string Purchases = "purchases";
    public const string Expenses = "expenses";
    public const string Salaries = "salaries";
    public const string ServicesPaid = "servicesPaid";

    public static readonly IReadOnlyList<string> All =
        [Sales, ServicesRendered, Purchases, Expenses, Salaries, ServicesPaid];
}
