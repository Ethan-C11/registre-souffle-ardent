using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class LookOnlyMembers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Members only look; the visitor rank becomes a waiting room that is shown nothing.
            migrationBuilder.Sql("""
                UPDATE "Ranks" SET
                    "Permissions" = ARRAY['register.view'],
                    "Tabs" = ARRAY['coffres','participations','fournisseurs'],
                    "IsDefault" = FALSE
                WHERE "Name" = 'Membre' AND NOT "IsFounder";

                UPDATE "Ranks" SET "Permissions" = '{}', "Tabs" = '{}', "IsDefault" = TRUE
                WHERE "Name" = 'Visiteur' AND NOT "IsFounder";

                INSERT INTO "Ranks" ("Name", "Permissions", "Tabs", "IsFounder", "IsDefault")
                SELECT 'Visiteur', '{}', '{}', FALSE, TRUE
                WHERE EXISTS (SELECT 1 FROM "Ranks" WHERE "IsFounder")
                    AND NOT EXISTS (SELECT 1 FROM "Ranks" WHERE "Name" = 'Visiteur');
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
