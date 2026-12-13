using Microsoft.EntityFrameworkCore;
using Registre.Api.Common;

namespace Registre.Api.Data;

public static class Seed
{
    public static async Task RunAsync(RegistreDbContext db)
    {
        await db.Database.MigrateAsync();

        if (!await db.Settings.AnyAsync()) db.Settings.Add(new ClanSettings());

        var founder = await db.Ranks.SingleOrDefaultAsync(r => r.IsFounder);
        if (founder is null)
        {
            db.Ranks.AddRange(
                new Rank { Name = "Admin", IsFounder = true, Permissions = [.. Permissions.All], Tabs = [.. Tabs.All] },
                new Rank
                {
                    Name = "Propriétaire",
                    Permissions =
                    [
                        Permissions.RegisterView, Permissions.MovementsRecord, Permissions.MembersManage,
                        Permissions.OrdersManage, Permissions.OrdersFulfill,
                        Permissions.ExpensesSubmit, Permissions.ExpensesManage, Permissions.SuppliersManage,
                    ],
                    Tabs = [.. Tabs.All],
                },
                // An employee: everything needed to buy and sell, at once or on a schedule.
                new Rank
                {
                    Name = "Membre",
                    Permissions =
                    [
                        Permissions.RegisterView, Permissions.OrdersManage, Permissions.OrdersFulfill,
                        Permissions.SuppliersManage, Permissions.ExpensesSubmit,
                    ],
                    Tabs =
                    [
                        Tabs.Coffers, Tabs.Participations, Tabs.Tickets, Tabs.Recurring,
                        Tabs.Clients, Tabs.Suppliers, Tabs.Expenses,
                    ],
                },
                new Rank { Name = "Visiteur", Tabs = [Tabs.Coffers], IsDefault = true });
        }
        else
        {
            // The founders keep every power, including those added by later versions.
            founder.Permissions = [.. Permissions.All];
        }

        await db.SaveChangesAsync();
    }
}
