using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TabsAndWeekCharges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "Citizenship",
                table: "TaxRecords",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "CitizenshipPrice",
                table: "Settings",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<List<string>>(
                name: "TabOrder",
                table: "Settings",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<int>(
                name: "ContributorId",
                table: "RecurringOrders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDefault",
                table: "Ranks",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<List<string>>(
                name: "Tabs",
                table: "Ranks",
                type: "text[]",
                nullable: false,
                defaultValueSql: "'{}'");

            migrationBuilder.AddColumn<int>(
                name: "ContributorId",
                table: "Orders",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "WeekCharges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    Rent = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Citizens = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WeekCharges", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RecurringOrders_ContributorId",
                table: "RecurringOrders",
                column: "ContributorId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ContributorId",
                table: "Orders",
                column: "ContributorId");

            migrationBuilder.CreateIndex(
                name: "IX_WeekCharges_WeekStart",
                table: "WeekCharges",
                column: "WeekStart",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Members_ContributorId",
                table: "Orders",
                column: "ContributorId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecurringOrders_Members_ContributorId",
                table: "RecurringOrders",
                column: "ContributorId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            // Ranks that read the register keep every tab; the others keep the participations they had.
            migrationBuilder.Sql("""
                UPDATE "Ranks" SET "Tabs" = CASE
                    WHEN "IsFounder" OR 'register.view' = ANY("Permissions") THEN ARRAY[
                        'coffres','participations','compagnie','roles','tickets','commandes',
                        'clients','fournisseurs','frais','semaine','chroniques','feuillets']
                    ELSE ARRAY['participations'] END;

                -- Those who add members must hold every power of the employees they enrol.
                UPDATE "Ranks" SET "Permissions" = array_append("Permissions", 'suppliers.manage')
                WHERE "Name" = 'Propriétaire' AND NOT ('suppliers.manage' = ANY("Permissions"));

                UPDATE "Ranks" SET
                    "Permissions" = ARRAY['register.view','orders.manage','orders.fulfill','suppliers.manage','expenses.submit'],
                    "Tabs" = ARRAY['coffres','participations','tickets','commandes','clients','fournisseurs','frais']
                WHERE "Name" = 'Membre' AND cardinality("Permissions") = 0;

                INSERT INTO "Ranks" ("Name", "Permissions", "Tabs", "IsFounder", "IsDefault")
                SELECT 'Visiteur', '{}', ARRAY['coffres'], FALSE, TRUE
                WHERE EXISTS (SELECT 1 FROM "Ranks" WHERE "IsFounder")
                    AND NOT EXISTS (SELECT 1 FROM "Ranks" WHERE "Name" = 'Visiteur');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Members_ContributorId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_RecurringOrders_Members_ContributorId",
                table: "RecurringOrders");

            migrationBuilder.DropTable(
                name: "WeekCharges");

            migrationBuilder.DropIndex(
                name: "IX_RecurringOrders_ContributorId",
                table: "RecurringOrders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_ContributorId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Citizenship",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "CitizenshipPrice",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "TabOrder",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "ContributorId",
                table: "RecurringOrders");

            migrationBuilder.DropColumn(
                name: "IsDefault",
                table: "Ranks");

            migrationBuilder.DropColumn(
                name: "Tabs",
                table: "Ranks");

            migrationBuilder.DropColumn(
                name: "ContributorId",
                table: "Orders");
        }
    }
}
