using Registre.Api.Data;

namespace Registre.Api.Common;

/// <summary>The chapters of the register: each rank is shown some of them, in the order the admins chose.</summary>
public static class Tabs
{
    public const string Coffers = "coffres";
    public const string Participations = "participations";
    public const string Company = "compagnie";
    public const string Ranks = "roles";
    public const string Tickets = "tickets";
    public const string Recurring = "commandes";
    public const string Clients = "clients";
    public const string Suppliers = "fournisseurs";
    public const string Expenses = "frais";
    public const string Week = "semaine";
    public const string Chronicle = "chroniques";
    public const string Report = "feuillets";
    public const string Transformation = "transformation";

    public static readonly IReadOnlyList<string> All =
    [
        Coffers, Participations, Company, Ranks, Tickets, Recurring,
        Clients, Suppliers, Expenses, Week, Chronicle, Report, Transformation,
    ];

    public static bool Shows(this Rank rank, string tab) => rank.IsFounder || rank.Tabs.Contains(tab);

    /// <summary>The tabs of a rank, sorted as the admins arranged them; new ones come last.</summary>
    public static List<string> For(Rank rank, IReadOnlyList<string> order)
    {
        var readsRegister = rank.Permissions.Contains(Permissions.RegisterView);
        return order.Concat(All).Distinct()
            .Where(tab => All.Contains(tab) && rank.Shows(tab))
            // Without the register itself, only the wares for sale and the participations can be shown.
            .Where(tab => readsRegister || tab is Coffers or Participations)
            .ToList();
    }
}
