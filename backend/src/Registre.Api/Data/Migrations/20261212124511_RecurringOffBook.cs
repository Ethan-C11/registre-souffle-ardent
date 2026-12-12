using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class RecurringOffBook : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsOffBook",
                table: "RecurringOrders",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsOffBook",
                table: "RecurringOrders");
        }
    }
}
