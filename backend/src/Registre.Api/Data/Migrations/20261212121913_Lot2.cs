using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class Lot2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // An unpaid tithe of the former system has no place among recorded payments.
            migrationBuilder.Sql("""DELETE FROM "TaxRecords" WHERE "PaidAt" IS NULL;""");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLine_Items_ItemId",
                table: "OrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_RecurringOrderLine_Items_ItemId",
                table: "RecurringOrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_RecurringOrders_Suppliers_SupplierId",
                table: "RecurringOrders");

            migrationBuilder.DropIndex(
                name: "IX_RecurringOrders_SupplierId",
                table: "RecurringOrders");

            migrationBuilder.DropColumn(
                name: "Rate",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "Revenue",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "TaxRate",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "SupplierId",
                table: "RecurringOrders");

            migrationBuilder.RenameColumn(
                name: "Note",
                table: "TaxRecords",
                newName: "SectorName");

            migrationBuilder.CreateSequence<int>(
                name: "SecretExpenseNoteNumbers",
                startValue: 1000000001L);

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "PaidAt",
                table: "TaxRecords",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTimeOffset(new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)),
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                table: "TaxRecords",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<decimal>(
                name: "Fee",
                table: "TaxRecords",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Profit",
                table: "TaxRecords",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "Taille",
                table: "TaxRecords",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "Suppliers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<decimal>(
                name: "Price",
                table: "SupplierProduct",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<int>(
                name: "SectorId",
                table: "Settings",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "RecurringOrderLine",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<int>(
                name: "ItemId",
                table: "RecurringOrderLine",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "Label",
                table: "RecurringOrderLine",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "ClientId",
                table: "Orders",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "Date",
                table: "Orders",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<int>(
                name: "HandlerId",
                table: "Orders",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AlterColumn<decimal>(
                name: "UnitPrice",
                table: "OrderLine",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<int>(
                name: "ItemId",
                table: "OrderLine",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "Label",
                table: "OrderLine",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.AlterColumn<decimal>(
                name: "Value",
                table: "Movements",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "Gold",
                table: "Movements",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "SellPrice",
                table: "Items",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "ContributionValue",
                table: "Items",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AlterColumn<decimal>(
                name: "BuyPrice",
                table: "Items",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                oldClrType: typeof(long),
                oldType: "bigint");

            migrationBuilder.AddColumn<int>(
                name: "CategoryId",
                table: "Items",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Categories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Number = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Clients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Location = table.Column<string>(type: "text", nullable: false),
                    Notes = table.Column<string>(type: "text", nullable: false),
                    IsSecret = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Clients", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ExpenseNotes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    MemberId = table.Column<int>(type: "integer", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "text", nullable: false),
                    Status = table.Column<string>(type: "text", nullable: false),
                    IsSecret = table.Column<bool>(type: "boolean", nullable: false),
                    DecidedById = table.Column<int>(type: "integer", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExpenseNotes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExpenseNotes_Members_DecidedById",
                        column: x => x.DecidedById,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ExpenseNotes_Members_MemberId",
                        column: x => x.MemberId,
                        principalTable: "Members",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TaxBrackets",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    From = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Rate = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxBrackets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "TaxSectors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Fee = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaxSectors", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Suppliers_Name",
                table: "Suppliers",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ClientId",
                table: "Orders",
                column: "ClientId");

            migrationBuilder.CreateIndex(
                name: "IX_Orders_HandlerId",
                table: "Orders",
                column: "HandlerId");

            migrationBuilder.CreateIndex(
                name: "IX_Items_CategoryId",
                table: "Items",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_Categories_Name",
                table: "Categories",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Clients_Name",
                table: "Clients",
                column: "Name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseNotes_DecidedById",
                table: "ExpenseNotes",
                column: "DecidedById");

            migrationBuilder.CreateIndex(
                name: "IX_ExpenseNotes_MemberId",
                table: "ExpenseNotes",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_TaxBrackets_From",
                table: "TaxBrackets",
                column: "From",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TaxSectors_Name",
                table: "TaxSectors",
                column: "Name",
                unique: true);

            migrationBuilder.Sql("""
                UPDATE "TaxRecords" SET "SectorName" = '';

                INSERT INTO "Categories" ("Number", "Name") VALUES
                    (1, 'Ingrédients d''alchimie'), (2, 'Nourriture brute'), (3, 'Plats cuisinés'),
                    (4, 'Boissons'), (8, 'Matériaux d''artisanat');
                INSERT INTO "Categories" ("Number", "Name")
                    SELECT 8 + row_number() OVER (ORDER BY name), name
                    FROM (SELECT DISTINCT trim("Category") AS name FROM "Items" WHERE trim("Category") <> '') AS former
                    WHERE lower(name) NOT IN (SELECT lower("Name") FROM "Categories");
                UPDATE "Items" i SET "CategoryId" = c."Id" FROM "Categories" c
                    WHERE lower(c."Name") = lower(trim(i."Category"));

                UPDATE "Orders" SET "HandlerId" = "CreatedById", "Date" = ("CreatedAt" AT TIME ZONE 'Europe/Paris')::date;
                INSERT INTO "Clients" ("Name", "Location", "Notes", "IsSecret")
                    SELECT min("Counterparty"), '', '', bool_and("IsSecret") FROM "Orders"
                    WHERE "Type" = 'Sale' GROUP BY lower("Counterparty");
                UPDATE "Orders" o SET "ClientId" = c."Id" FROM "Clients" c
                    WHERE o."Type" = 'Sale' AND lower(c."Name") = lower(o."Counterparty");
                INSERT INTO "Suppliers" ("Name", "Location", "Notes", "IsSecret")
                    SELECT min("Counterparty"), '', '', bool_and("IsSecret") FROM "Orders" o
                    WHERE "Type" = 'Purchase' AND "SupplierId" IS NULL
                        AND NOT EXISTS (SELECT 1 FROM "Suppliers" s WHERE lower(s."Name") = lower(o."Counterparty"))
                    GROUP BY lower("Counterparty");
                UPDATE "Orders" o SET "SupplierId" = s."Id" FROM "Suppliers" s
                    WHERE o."Type" = 'Purchase' AND o."SupplierId" IS NULL AND lower(s."Name") = lower(o."Counterparty");

                -- The clan now has three roles: Admin, Propriétaire and Membre.
                DELETE FROM "Ranks" r WHERE r."Name" IN ('Intendant', 'Compagnon', 'Recrue') AND NOT r."IsFounder"
                    AND NOT EXISTS (SELECT 1 FROM "Members" m WHERE m."RankId" = r."Id");
                UPDATE "Ranks" SET "Permissions" = array_append("Permissions", 'register.view') WHERE NOT "IsFounder";
                UPDATE "Ranks" SET "Name" = 'Admin'
                    WHERE "IsFounder" AND NOT EXISTS (SELECT 1 FROM "Ranks" WHERE "Name" = 'Admin');
                INSERT INTO "Ranks" ("Name", "Permissions", "IsFounder")
                    SELECT 'Propriétaire', ARRAY['register.view', 'movements.record', 'members.manage', 'orders.manage',
                        'orders.fulfill', 'expenses.submit', 'expenses.manage']::text[], false
                    WHERE EXISTS (SELECT 1 FROM "Ranks" WHERE "IsFounder")
                    ON CONFLICT ("Name") DO NOTHING;
                INSERT INTO "Ranks" ("Name", "Permissions", "IsFounder")
                    SELECT 'Membre', ARRAY[]::text[], false
                    WHERE EXISTS (SELECT 1 FROM "Ranks" WHERE "IsFounder")
                    ON CONFLICT ("Name") DO NOTHING;
                """);
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Items");

            migrationBuilder.AddForeignKey(
                name: "FK_Items_Categories_CategoryId",
                table: "Items",
                column: "CategoryId",
                principalTable: "Categories",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLine_Items_ItemId",
                table: "OrderLine",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Clients_ClientId",
                table: "Orders",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_Orders_Members_HandlerId",
                table: "Orders",
                column: "HandlerId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RecurringOrderLine_Items_ItemId",
                table: "RecurringOrderLine",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Items_Categories_CategoryId",
                table: "Items");

            migrationBuilder.DropForeignKey(
                name: "FK_OrderLine_Items_ItemId",
                table: "OrderLine");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Clients_ClientId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_Orders_Members_HandlerId",
                table: "Orders");

            migrationBuilder.DropForeignKey(
                name: "FK_RecurringOrderLine_Items_ItemId",
                table: "RecurringOrderLine");

            migrationBuilder.DropTable(
                name: "Categories");

            migrationBuilder.DropTable(
                name: "Clients");

            migrationBuilder.DropTable(
                name: "ExpenseNotes");

            migrationBuilder.DropTable(
                name: "TaxBrackets");

            migrationBuilder.DropTable(
                name: "TaxSectors");

            migrationBuilder.DropIndex(
                name: "IX_Suppliers_Name",
                table: "Suppliers");

            migrationBuilder.DropIndex(
                name: "IX_Orders_ClientId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Orders_HandlerId",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_Items_CategoryId",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "Fee",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "Profit",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "Taille",
                table: "TaxRecords");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "SectorId",
                table: "Settings");

            migrationBuilder.DropColumn(
                name: "Label",
                table: "RecurringOrderLine");

            migrationBuilder.DropColumn(
                name: "ClientId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Date",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "HandlerId",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "Label",
                table: "OrderLine");

            migrationBuilder.DropColumn(
                name: "CategoryId",
                table: "Items");

            migrationBuilder.DropSequence(
                name: "SecretExpenseNoteNumbers");

            migrationBuilder.RenameColumn(
                name: "SectorName",
                table: "TaxRecords",
                newName: "Note");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "PaidAt",
                table: "TaxRecords",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone");

            migrationBuilder.AlterColumn<long>(
                name: "Amount",
                table: "TaxRecords",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddColumn<decimal>(
                name: "Rate",
                table: "TaxRecords",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<long>(
                name: "Revenue",
                table: "TaxRecords",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AlterColumn<long>(
                name: "Price",
                table: "SupplierProduct",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddColumn<decimal>(
                name: "TaxRate",
                table: "Settings",
                type: "numeric",
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<int>(
                name: "SupplierId",
                table: "RecurringOrders",
                type: "integer",
                nullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "UnitPrice",
                table: "RecurringOrderLine",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<int>(
                name: "ItemId",
                table: "RecurringOrderLine",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "UnitPrice",
                table: "OrderLine",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<int>(
                name: "ItemId",
                table: "OrderLine",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.AlterColumn<long>(
                name: "Value",
                table: "Movements",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "Gold",
                table: "Movements",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "SellPrice",
                table: "Items",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "ContributionValue",
                table: "Items",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<long>(
                name: "BuyPrice",
                table: "Items",
                type: "bigint",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Items",
                type: "text",
                nullable: false,
                defaultValue: "");

            migrationBuilder.CreateIndex(
                name: "IX_RecurringOrders_SupplierId",
                table: "RecurringOrders",
                column: "SupplierId");

            migrationBuilder.AddForeignKey(
                name: "FK_OrderLine_Items_ItemId",
                table: "OrderLine",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RecurringOrderLine_Items_ItemId",
                table: "RecurringOrderLine",
                column: "ItemId",
                principalTable: "Items",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_RecurringOrders_Suppliers_SupplierId",
                table: "RecurringOrders",
                column: "SupplierId",
                principalTable: "Suppliers",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }
    }
}
