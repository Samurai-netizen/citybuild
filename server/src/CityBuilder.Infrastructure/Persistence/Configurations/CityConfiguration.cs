using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityRow"/> to <c>cities</c> as core-instructions/06-data-model.md describes it.</summary>
public sealed class CityConfiguration : IEntityTypeConfiguration<CityRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityRow> builder)
    {
        builder.ToTable("cities", table =>
        {
            table.HasCheckConstraint("ck_cities_era", "era >= 1");
            table.HasCheckConstraint("ck_cities_purse", "purse >= 0");
            table.HasCheckConstraint("ck_cities_next_trip_id", "next_trip_id >= 1");
            table.HasCheckConstraint("ck_cities_next_line_id", "next_line_id >= 1");
            table.HasCheckConstraint("ck_cities_next_queued_order", "next_queued_order >= 1");
            table.HasCheckConstraint("ck_cities_chronicle_chapter", "chronicle_chapter >= 0");
            table.HasCheckConstraint("ck_cities_orders_fulfilled", "orders_fulfilled >= 0");
            table.HasCheckConstraint("ck_cities_caravans_fulfilled", "caravans_fulfilled >= 0");
            table.HasCheckConstraint("ck_cities_next_order_number", "next_order_number >= 1");
            table.HasCheckConstraint("ck_cities_caravans_arrived", "caravans_arrived >= 0");
            table.HasCheckConstraint("ck_cities_research_speed", "research_speed_permille BETWEEN 0 AND 1000");
            table.HasCheckConstraint("ck_cities_research_fraction", "research_remaining_fraction BETWEEN 0 AND 999");
            table.HasCheckConstraint("ck_cities_founding_state", "jsonb_typeof(founding_state) = 'object'");
            // An open board knows its next caravan; a closed one has its counters at their start (M1-05, OrderBoard).
            table.HasCheckConstraint(
                "ck_cities_orders_open",
                "(orders_open and next_caravan_at >= 0) or (not orders_open and next_order_number = 1 and caravans_arrived = 0 and next_caravan_at is null)");
        });

        builder.HasKey(c => c.Id).HasName("pk_cities");
        builder.Property(c => c.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(c => c.PlayerId).HasColumnName("player_id");
        builder.Property(c => c.Era).HasColumnName("era");
        builder.Property(c => c.ClockSeconds).HasColumnName("clock_seconds");
        builder.Property(c => c.LastSettledUnix).HasColumnName("last_settled_unix");
        builder.Property(c => c.LastSeenUnix).HasColumnName("last_seen_unix");
        builder.Property(c => c.NextBuildingId).HasColumnName("next_building_id");
        builder.Property(c => c.Purse).HasColumnName("purse");
        builder.Property(c => c.NextTripId).HasColumnName("next_trip_id");
        builder.Property(c => c.NextLineId).HasColumnName("next_line_id");
        builder.Property(c => c.NextQueuedOrder).HasColumnName("next_queued_order");
        builder.Property(c => c.ChronicleChapter).HasColumnName("chronicle_chapter");
        builder.Property(c => c.OrdersFulfilled).HasColumnName("orders_fulfilled");
        builder.Property(c => c.CaravansFulfilled).HasColumnName("caravans_fulfilled");
        builder.Property(c => c.TownNamed).HasColumnName("town_named");
        builder.Property(c => c.TownName).HasColumnName("town_name").HasMaxLength(40);
        builder.Property(c => c.OrderSeed).HasColumnName("order_seed");
        builder.Property(c => c.ClockOriginUnix).HasColumnName("clock_origin_unix");
        builder.Property(c => c.OrdersOpen).HasColumnName("orders_open");
        builder.Property(c => c.NextOrderNumber).HasColumnName("next_order_number");
        builder.Property(c => c.NextCaravanAt).HasColumnName("next_caravan_at");
        builder.Property(c => c.CaravansArrived).HasColumnName("caravans_arrived");
        builder.Property(c => c.ResearchId).HasColumnName("research_id");
        builder.Property(c => c.ResearchStartedAt).HasColumnName("research_started_at");
        builder.Property(c => c.ResearchEndsAt).HasColumnName("research_ends_at");
        builder.Property(c => c.ResearchSegmentStartedAt).HasColumnName("research_segment_started_at");
        builder.Property(c => c.ResearchTotalWork).HasColumnName("research_total_work");
        builder.Property(c => c.ResearchRemainingWork).HasColumnName("research_remaining_work");
        builder.Property(c => c.ResearchWorkers).HasColumnName("research_workers");
        builder.Property(c => c.ResearchLegacyUntil).HasColumnName("research_legacy_until");
        builder.Property(c => c.ResearchSpeedPermille).HasColumnName("research_speed_permille").HasDefaultValue(1000).ValueGeneratedNever();
        builder.Property(c => c.ResearchRemainingFraction).HasColumnName("research_remaining_fraction").HasDefaultValue(0).ValueGeneratedNever();
        builder.Property(c => c.FoundingState).HasColumnName("founding_state").HasColumnType("jsonb");
        builder.Property(c => c.StateVersion).HasColumnName("state_version").IsConcurrencyToken();
        builder.Property(c => c.ContentVersion).HasColumnName("content_version");
        builder.Property(c => c.Survey).HasColumnName("survey").HasColumnType("jsonb");
        builder.Property(c => c.CreatedAt).HasColumnName("created_at");
        builder.Property(c => c.UpdatedAt).HasColumnName("updated_at");

        // One city per player.
        builder.HasIndex(c => c.PlayerId).IsUnique().HasDatabaseName("ux_cities_player_id");
        builder.HasOne<PlayerRow>().WithMany().HasForeignKey(c => c.PlayerId)
            .HasConstraintName("fk_cities_players_player_id").OnDelete(DeleteBehavior.Restrict);
    }
}
