using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TileDiscovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "survey",
                table: "cities",
                type: "jsonb",
                nullable: true);
            // All pre-existing entities keep the same tile relative to the river and starter plot.
            // Two updates keep shifted coordinates clear of the old unique keys.
            foreach (string table in new[] { "city_buildings", "city_roads", "city_placed_decorations" })
            {
                migrationBuilder.Sql($"""
                    UPDATE {table} AS tile SET x = x + 100, y = y + 100
                    FROM cities AS city WHERE tile.city_id = city.id AND city.content_version LIKE 'era1-%';
                    UPDATE {table} AS tile SET x = x - 92, y = y - 92
                    FROM cities AS city WHERE tile.city_id = city.id AND city.content_version LIKE 'era1-%';
                    """);
            }

            migrationBuilder.Sql("""
                WITH open_tiles AS (
                    SELECT city.id, x, y
                    FROM cities AS city
                    CROSS JOIN generate_series(0, 35) AS x
                    CROSS JOIN generate_series(0, 27) AS y
                    WHERE city.content_version LIKE 'era1-%'
                    AND (
                        (x <= 12 AND NOT (x BETWEEN 2 AND 12 AND y BETWEEN 2 AND 11)
                            AND EXISTS (SELECT 1 FROM city_research r WHERE r.city_id = city.id AND r.research_id = 'land_survey'))
                        OR
                        (x >= 13 AND EXISTS (SELECT 1 FROM city_research r WHERE r.city_id = city.id AND r.research_id = 'open_fields'))
                    )
                ), discoveries AS (
                    SELECT id, jsonb_agg(jsonb_build_object('x', x + 8, 'y', y + 8) ORDER BY x, y) AS tiles
                    FROM open_tiles
                    GROUP BY id
                )
                UPDATE cities SET survey = jsonb_build_object('discovered', discoveries.tiles, 'queue', '[]'::jsonb, 'workDone', 0)
                FROM discoveries WHERE cities.id = discoveries.id;

                UPDATE cities SET state_version = state_version + 1 WHERE content_version LIKE 'era1-%';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException("Tile discovery changes saved coordinates and cannot be downgraded without restoring a backup.");
        }
    }
}
