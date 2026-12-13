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
                    // The workshop stays with the admins until they open it to a rank.
                    Tabs = [.. Tabs.All.Where(tab => tab != Tabs.Transformation)],
                },
                // Looks, and writes nothing.
                new Rank
                {
                    Name = "Membre",
                    Permissions = [Permissions.RegisterView],
                    Tabs = [Tabs.Coffers, Tabs.Participations, Tabs.Suppliers],
                },
                // A newcomer waits here, shown nothing, until an admin gives them their rank.
                new Rank { Name = "Visiteur", IsDefault = true });
        }
        else
        {
            // The founders keep every power, including those added by later versions.
            founder.Permissions = [.. Permissions.All];
        }

        await db.SaveChangesAsync();
    }
}
