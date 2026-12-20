using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRecoveryAndDeletion : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_ledger_entries_cities_city_id",
                table: "ledger_entries");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deleted_at",
                table: "players",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "deletion_requested_at",
                table: "players",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "recovery_code_hash",
                table: "players",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "recovery_code_lookup",
                table: "players",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<byte[]>(
                name: "recovery_code_salt",
                table: "players",
                type: "bytea",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_players_recovery_code_lookup",
                table: "players",
                column: "recovery_code_lookup",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_players_recovery_code_lookup",
                table: "players");

            migrationBuilder.DropColumn(
                name: "deleted_at",
                table: "players");

            migrationBuilder.DropColumn(
                name: "deletion_requested_at",
                table: "players");

            migrationBuilder.DropColumn(
                name: "recovery_code_hash",
                table: "players");

            migrationBuilder.DropColumn(
                name: "recovery_code_lookup",
                table: "players");

            migrationBuilder.DropColumn(
                name: "recovery_code_salt",
                table: "players");

            migrationBuilder.AddForeignKey(
                name: "fk_ledger_entries_cities_city_id",
                table: "ledger_entries",
                column: "city_id",
                principalTable: "cities",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
