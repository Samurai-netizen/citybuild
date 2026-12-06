using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <summary>
    /// Stores merchant orders and the caravan (M1-05, <c>06</c>, <c>04</c> section 21): on <c>cities</c> the order seed, the clock origin and
    /// the board's state; <c>city_orders</c>, one row per board slot and one for the caravan in town (slot −1); <c>city_order_goods</c>, the
    /// goods each order asks. A city stored before gets the seed of its id (the last 16 hex digits as a signed 64-bit number, as
    /// <c>OrderSeed.Of</c> computes it) and the clock origin of its last settle (last settled − clock), with the board closed: its next settle
    /// opens the board if it has a Trading Post. Down drops them, and with them every city's orders.
    /// </summary>
    public partial class AddMerchantOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "caravans_arrived",
                table: "cities",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "clock_origin_unix",
                table: "cities",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "next_caravan_at",
                table: "cities",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "next_order_number",
                table: "cities",
                type: "bigint",
                nullable: false,
                defaultValue: 1L);

            migrationBuilder.AddColumn<long>(
                name: "order_seed",
                table: "cities",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "orders_open",
                table: "cities",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "city_orders",
                columns: table => new
                {
                    city_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slot = table.Column<short>(type: "smallint", nullable: false),
                    order_number = table.Column<long>(type: "bigint", nullable: true),
                    merchant_id = table.Column<string>(type: "text", nullable: true),
                    price = table.Column<long>(type: "bigint", nullable: true),
                    created_at = table.Column<long>(type: "bigint", nullable: true),
                    decoration_id = table.Column<string>(type: "text", nullable: true),
                    refill_at = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_city_orders", x => new { x.city_id, x.slot });
                    table.CheckConstraint("ck_city_orders_decoration", "decoration_id is null or slot = -1");
                    table.CheckConstraint("ck_city_orders_held", "(refill_at is null and order_number >= 1 and merchant_id is not null and price >= 0 and created_at >= 0) or (slot >= 0 and refill_at >= 0 and order_number is null and merchant_id is null and price is null and created_at is null and decoration_id is null)");
                    table.CheckConstraint("ck_city_orders_slot", "slot >= -1");
                    table.ForeignKey(
                        name: "fk_city_orders_cities_city_id",
                        column: x => x.city_id,
                        principalTable: "cities",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "city_order_goods",
                columns: table => new
                {
                    city_id = table.Column<Guid>(type: "uuid", nullable: false),
                    slot = table.Column<short>(type: "smallint", nullable: false),
                    item_id = table.Column<string>(type: "text", nullable: false),
                    quantity = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_city_order_goods", x => new { x.city_id, x.slot, x.item_id });
                    table.CheckConstraint("ck_city_order_goods_quantity", "quantity > 0");
                    table.ForeignKey(
                        name: "fk_city_order_goods_city_orders_slot",
                        columns: x => new { x.city_id, x.slot },
                        principalTable: "city_orders",
                        principalColumns: new[] { "city_id", "slot" },
                        onDelete: ReferentialAction.Cascade);
                });

            // Cities stored before: the seed of the id and the origin of the last settle (decisions 1 and 2 of M1-05).
            migrationBuilder.Sql(
                "UPDATE cities SET order_seed = ('x' || right(replace(id::text, '-', ''), 16))::bit(64)::bigint, " +
                "clock_origin_unix = last_settled_unix - clock_seconds;");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_caravans_arrived",
                table: "cities",
                sql: "caravans_arrived >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_next_order_number",
                table: "cities",
                sql: "next_order_number >= 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_cities_orders_open",
                table: "cities",
                sql: "(orders_open and next_caravan_at >= 0) or (not orders_open and next_order_number = 1 and caravans_arrived = 0 and next_caravan_at is null)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "city_order_goods");

            migrationBuilder.DropTable(
                name: "city_orders");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_caravans_arrived",
                table: "cities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_next_order_number",
                table: "cities");

            migrationBuilder.DropCheckConstraint(
                name: "ck_cities_orders_open",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "caravans_arrived",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "clock_origin_unix",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "next_caravan_at",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "next_order_number",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "order_seed",
                table: "cities");

            migrationBuilder.DropColumn(
                name: "orders_open",
                table: "cities");
        }
    }
}
