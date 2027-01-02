using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class FoundingCityState : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "construction_segment_started_at",
                table: "city_buildings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "construction_under_shortage",
                table: "city_buildings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "construction_work_remaining",
                table: "city_buildings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<int>(
                name: "construction_workers",
                table: "city_buildings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "cycle_speed_permille",
                table: "city_buildings",
                type: "integer",
                nullable: false,
                defaultValue: 1000);

            migrationBuilder.AddColumn<int>(
                name: "labor_remaining_fraction",
                table: "city_buildings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "founding_state",
                table: "cities",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "research_remaining_fraction",
                table: "cities",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "research_speed_permille",
                table: "cities",
                type: "integer",
                nullable: false,
                defaultValue: 1000);

            migrationBuilder.AddCheckConstraint(
                name: "ck_city_buildings_construction_work",
                table: "city_buildings",
                sql: "construction_workers >= 0 AND construction_work_remaining >= 0 AND construction_segment_started_at >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_city_buildings_cycle_speed",
                table: "city_buildings",
                sql: "cycle_speed_permille BETWEEN 0 AND 1000");

            migrationBuilder.AddCheckConstraint(
                name: "ck_city_buildings_labor_fraction",
                table: "city_buildings",
                sql: "labor_remaining_fraction BETWEEN 0 AND 999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_founding_state",
                table: "cities",
                sql: "jsonb_typeof(founding_state) = 'object'");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_research_fraction",
                table: "cities",
                sql: "research_remaining_fraction BETWEEN 0 AND 999");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_research_speed",
                table: "cities",
                sql: "research_speed_permille BETWEEN 0 AND 1000");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_city_buildings_construction_work",
                table: "city_buildings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_city_buildings_cycle_speed",
                table: "city_buildings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_city_buildings_labor_fraction",
                table: "city_buildings");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_founding_state",
                table: "cities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_research_fraction",
                table: "cities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_research_speed",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "construction_segment_started_at",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "construction_under_shortage",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "construction_work_remaining",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "construction_workers",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "cycle_speed_permille",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "labor_remaining_fraction",
                table: "city_buildings");

            migrationBuilder.DropColumn(
                name: "founding_state",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "research_remaining_fraction",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "research_speed_permille",
                table: "cities");
        }
    }
}
