using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Stores the town's name and the placed decorations (M1-06, <c>06</c>): <c>cities.town_name</c>, null until the player names the town
    /// (the snapshot shows the content's default then); <c>city_placed_decorations</c>, one row per decoration standing on a tile. Cities
    /// stored before have no name and nothing placed. Down drops both, and with them every name and placed decoration.
    /// </summary>
    public partial class AddTownManagement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "town_name",
                table: "cities",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "city_placed_decorations",
                columns: table => new
                {
                    city_id = table.Column<Guid>(type: "uuid", nullable: false),
                    x = table.Column<short>(type: "smallint", nullable: false),
                    y = table.Column<short>(type: "smallint", nullable: false),
                    decoration_id = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_city_placed_decorations", x => new { x.city_id, x.x, x.y });
                    table.CheckConstraint("ck_city_placed_decorations_tile", "x >= 0 AND y >= 0");
                    table.ForeignKey(
                        name: "fk_city_placed_decorations_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "city_placed_decorations");

            migrationBuilder.DropColumn(
                name: "town_name",
                table: "cities");
        }
    }
}
