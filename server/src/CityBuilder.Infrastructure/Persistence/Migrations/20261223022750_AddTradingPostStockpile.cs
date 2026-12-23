using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTradingPostStockpile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "stockpile",
                table: "city_buildings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "ck_city_buildings_stockpile",
                table: "city_buildings",
                sql: "NOT stockpile OR phase NOT IN ('Constructing', 'Queued')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_city_buildings_stockpile",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "stockpile",
                table: "city_buildings");
        }
    }
}
