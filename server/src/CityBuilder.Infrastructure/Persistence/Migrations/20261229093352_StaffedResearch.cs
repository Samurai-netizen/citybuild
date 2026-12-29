using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CityBuilder.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class StaffedResearch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "research_legacy_until",
                table: "cities",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "research_remaining_work",
                table: "cities",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "research_segment_started_at",
                table: "cities",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "research_total_work",
                table: "cities",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "research_workers",
                table: "cities",
                type: "integer",
                nullable: true);

            // Give old timers the offline time they earned before rollout. The engine completes
            // earlier timers at their original second and converts the rest at this boundary.
            migrationBuilder.Sql("""
                UPDATE cities
                SET research_legacy_until = clock_seconds
                    + greatest(0, floor(extract(epoch FROM statement_timestamp()))::bigint - last_settled_unix)
                WHERE research_id IS NOT NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new System.NotSupportedException("Staffed research may be paused; restore a backup to roll back this migration.");
        }
    }
}
