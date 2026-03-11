using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SmartFinances.Web.Migrations
{
    /// <inheritdoc />
    public partial class PlaidWebhookAndSyncFlow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "HistoricalUpdateComplete",
                schema: "noctua",
                table: "PlaidItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "InitialUpdateComplete",
                schema: "noctua",
                table: "PlaidItems",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "LastWebhookReceivedAt",
                schema: "noctua",
                table: "PlaidItems",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Transactions_Filter",
                schema: "noctua",
                table: "Transactions",
                column: "Filter");

            migrationBuilder.CreateIndex(
                name: "IX_PlaidItems_PlaidItemId",
                schema: "noctua",
                table: "PlaidItems",
                column: "PlaidItemId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Transactions_Filter",
                schema: "noctua",
                table: "Transactions");

            migrationBuilder.DropIndex(
                name: "IX_PlaidItems_PlaidItemId",
                schema: "noctua",
                table: "PlaidItems");

            migrationBuilder.DropColumn(
                name: "HistoricalUpdateComplete",
                schema: "noctua",
                table: "PlaidItems");

            migrationBuilder.DropColumn(
                name: "InitialUpdateComplete",
                schema: "noctua",
                table: "PlaidItems");

            migrationBuilder.DropColumn(
                name: "LastWebhookReceivedAt",
                schema: "noctua",
                table: "PlaidItems");
        }
    }
}
