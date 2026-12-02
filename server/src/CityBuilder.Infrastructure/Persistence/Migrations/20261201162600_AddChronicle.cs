using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Stores the Chronicle (M1-04, <c>06</c>, <c>04</c> section 20): on <c>cities</c> the open chapter and the orders, caravans and town-name
    /// counters (all 0 or false for a city stored before, whose first settle opens chapter 1); <c>city_goals</c>, the completed goals with
    /// their claim second; <c>city_chronicle_counters</c>, the produced counters with the open chapter's baseline; and
    /// <c>city_decorations</c>, the owned decorations. Down drops them, and with them every city's Chronicle.
    /// </summary>
    public partial class AddChronicle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "caravans_fulfilled",
                table: "cities",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<short>(
                name: "chronicle_chapter",
                table: "cities",
                type: "smallint",
                nullable: false,
                defaultValue: (short)0);

            migrationBuilder.AddColumn<long>(
                name: "orders_fulfilled",
                table: "cities",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "town_named",
                table: "cities",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "city_chronicle_counters",
                columns: table => new
                {
                    city_id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_id = table.Column<string>(type: "text", nullable: false),
                    produced = table.Column<long>(type: "bigint", nullable: false),
                    baseline = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_city_chronicle_counters", x => new { x.city_id, x.item_id });
                    table.CheckConstraint("ck_city_chronicle_counters_baseline", "baseline >= 0 and baseline <= produced");
                    table.CheckConstraint("ck_city_chronicle_counters_produced", "produced >= 1");
                    table.ForeignKey(
                        name: "fk_city_chronicle_counters_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "city_decorations",
                columns: table => new
                {
                    city_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decoration_id = table.Column<string>(type: "text", nullable: false),
                    count = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_city_decorations", x => new { x.city_id, x.decoration_id });
                    table.CheckConstraint("ck_city_decorations_count", "count >= 1");
                    table.ForeignKey(
                        name: "fk_city_decorations_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "city_goals",
                columns: table => new
                {
                    city_id = table.Column<Guid>(type: "uuid", nullable: false),
                    goal_id = table.Column<string>(type: "text", nullable: false),
                    completed_at = table.Column<long>(type: "bigint", nullable: false),
                    claimed_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_city_goals", x => new { x.city_id, x.goal_id });
                    table.CheckConstraint("ck_city_goals_claimed_at", "claimed_at is null or claimed_at >= completed_at");
                    table.CheckConstraint("ck_city_goals_completed_at", "completed_at >= 0");
                    table.ForeignKey(
                        name: "fk_city_goals_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_caravans_fulfilled",
                table: "cities",
                sql: "caravans_fulfilled >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_chronicle_chapter",
                table: "cities",
                sql: "chronicle_chapter >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_orders_fulfilled",
                table: "cities",
                sql: "orders_fulfilled >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "city_chronicle_counters");

            migrationBuilder.DropTable(
                name: "city_decorations");

            migrationBuilder.DropTable(
                name: "city_goals");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_caravans_fulfilled",
                table: "cities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_chronicle_chapter",
                table: "cities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_orders_fulfilled",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "caravans_fulfilled",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "chronicle_chapter",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "orders_fulfilled",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "town_named",
                table: "cities");
        }
    }
}
