using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class TaxScale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Taille",
                table: "TaxRecords",
                newName: "Tax");

            migrationBuilder.RenameColumn(
                name: "Profit",
                table: "TaxRecords",
                newName: "Base");

            migrationBuilder.RenameColumn(
                name: "Fee",
                table: "TaxRecords",
                newName: "Rent");

            migrationBuilder.AddColumn<int>(
                name: "Citizens",
                table: "Settings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "Rent",
                table: "Settings",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<List<string>>(
                name: "TaxBase",
                table: "Settings",
                type: "text[]",
                nullable: false,
                defaultValueSql: "ARRAY['sales','servicesRendered','purchases','expenses','salaries','servicesPaid']");

            migrationBuilder.AddColumn<bool>(
                name: "TaxOnProfit",
                table: "Settings",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.Sql("""
                UPDATE "Settings" s SET "Rent" = COALESCE(
                    (SELECT t."Fee" FROM "TaxSectors" t WHERE t."Id" = s."SectorId"),
                    (SELECT max(t."Fee") FROM "TaxSectors" t),
                    0);
                """);

            migrationBuilder.DropTable(
                name: "TaxSectors");

            migrationBuilder.DropColumn(
                name: "SectorName",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "SectorId",
                table: "Settings");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Citizens",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "Rent",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "TaxBase",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "TaxOnProfit",
                table: "Settings");

            migrationBuilder.RenameColumn(
                name: "Tax",
                table: "TaxRecords",
                newName: "Taille");

            migrationBuilder.RenameColumn(
                name: "Rent",
                table: "TaxRecords",
                newName: "Profit");

            migrationBuilder.RenameColumn(
                name: "Base",
                table: "TaxRecords",
                newName: "Fee");

            migrationBuilder.AddColumn<string>(
                name: "SectorName",
                table: "TaxRecords",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SectorId",
                table: "Settings",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TaxSectors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Fee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxSectors", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_TaxSectors_Name",
                table: "TaxSectors",
                column: "Name",
                unique: true);
        }
    }
}
