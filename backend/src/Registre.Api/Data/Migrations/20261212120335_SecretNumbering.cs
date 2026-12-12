using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Registre.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class SecretNumbering : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence<int>(
                name: "SecretMovementNumbers",
                startValue: 1000000001L);

            migrationBuilder.CreateSequence<int>(
                name: "SecretOrderNumbers",
                startValue: 1000000001L);

            migrationBuilder.CreateSequence<int>(
                name: "SecretRecurringOrderNumbers",
                startValue: 1000000001L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropSequence(
                name: "SecretMovementNumbers");

            migrationBuilder.DropSequence(
                name: "SecretOrderNumbers");

            migrationBuilder.DropSequence(
                name: "SecretRecurringOrderNumbers");
        }
    }
}
