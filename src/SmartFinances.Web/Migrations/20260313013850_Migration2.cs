using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFinances.Web.Migrations
{
    /// <inheritdoc />
    public partial class Migration2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HasLinkedAccount",
                schema: "noctua",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasSyncedTransactions",
                schema: "noctua",
                table: "Users",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "OnboardingCompletedAt",
                schema: "noctua",
                table: "Users",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HasLinkedAccount",
                schema: "noctua",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "HasSyncedTransactions",
                schema: "noctua",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OnboardingCompletedAt",
                schema: "noctua",
                table: "Users");
        }
    }
}
