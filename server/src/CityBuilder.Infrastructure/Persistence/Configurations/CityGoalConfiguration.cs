using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityGoalRow"/> to <c>city_goals</c> as core-instructions/06-data-model.md describes it (M1-04).</summary>
public sealed class CityGoalConfiguration : IEntityTypeConfiguration<CityGoalRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityGoalRow> builder)
    {
        builder.ToTable("city_goals", table =>
        {
            table.HasCheckConstraint("ck_city_goals_completed_at", "completed_at >= 0");
            // A reward is claimed at or after the second its goal completed (04 section 20).
            table.HasCheckConstraint("ck_city_goals_claimed_at", "claimed_at is null or claimed_at >= completed_at");
        });
        // A goal completes once: the goal is the key.
        builder.HasKey(r => new { r.CityId, r.GoalId }).HasName("pk_city_goals");
        builder.Property(r => r.CityId).HasColumnName("city_id");
        builder.Property(r => r.GoalId).HasColumnName("goal_id");
        builder.Property(r => r.CompletedAt).HasColumnName("completed_at");
        builder.Property(r => r.ClaimedAt).HasColumnName("claimed_at");
        // The city owns its goals: the rows go with it.
        builder.HasOne<CityRow>().WithMany().HasForeignKey(r => r.CityId)
            .HasConstraintName("fk_city_goals_cities_city_id").OnDelete(DeleteBehavior.Cascade);
    }
}
