using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MacroLicense.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddUnlimitedClientEntitlement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "UnlimitedClientsUntilUtc",
                table: "Licenses",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE "Licenses"
                SET "UnlimitedClientsUntilUtc" = "ExpiresAtUtc"
                WHERE "Plan" = 30 AND "LicenseType" = 1;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnlimitedClientsUntilUtc",
                table: "Licenses");
        }
    }
}
