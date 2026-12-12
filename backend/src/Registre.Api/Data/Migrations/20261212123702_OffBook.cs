using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class OffBook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The privilege of the former hidden ink no longer exists.
            migrationBuilder.Sql("""UPDATE "Ranks" SET "Permissions" = array_remove("Permissions", 'secret.access');""");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "Suppliers");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "RecurringOrders");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "Movements");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "ExpenseNotes");

            migrationBuilder.DropColumn(
                name: "IsSecret",
                table: "Clients");

            migrationBuilder.DropSequence(
                name: "SecretExpenseNoteNumbers");

            migrationBuilder.DropSequence(
                name: "SecretMovementNumbers");

            migrationBuilder.DropSequence(
                name: "SecretOrderNumbers");

            migrationBuilder.DropSequence(
                name: "SecretRecurringOrderNumbers");

            migrationBuilder.AddColumn<decimal>(
                name: "OffBookGold",
                table: "Settings",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OffBookGold",
                table: "Settings");

            migrationBuilder.CreateSequence<int>(
                name: "SecretExpenseNoteNumbers",
                startValue: 1000000001L);

            migrationBuilder.CreateSequence<int>(
                name: "SecretMovementNumbers",
                startValue: 1000000001L);

            migrationBuilder.CreateSequence<int>(
                name: "SecretOrderNumbers",
                startValue: 1000000001L);

            migrationBuilder.CreateSequence<int>(
                name: "SecretRecurringOrderNumbers",
                startValue: 1000000001L);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "Suppliers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "RecurringOrders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "Orders",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "Movements",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "ExpenseNotes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsSecret",
                table: "Clients",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }
    }
}
