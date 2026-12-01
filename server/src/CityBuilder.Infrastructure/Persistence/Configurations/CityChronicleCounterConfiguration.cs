using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityChronicleCounterRow"/> to <c>city_chronicle_counters</c> as core-instructions/06-data-model.md describes it (M1-04).</summary>
public sealed class CityChronicleCounterConfiguration : IEntityTypeConfiguration<CityChronicleCounterRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityChronicleCounterRow> builder)
    {
        builder.ToTable("city_chronicle_counters", table =>
        {
            table.HasCheckConstraint("ck_city_chronicle_counters_produced", "produced >= 1");
            // The baseline is the counter when the open chapter opened, and the counter never goes down.
            table.HasCheckConstraint("ck_city_chronicle_counters_baseline", "baseline >= 0 and baseline <= produced");
        });
        builder.HasKey(r => new { r.CityId, r.ItemId }).HasName("pk_city_chronicle_counters");
        builder.Property(r => r.CityId).HasColumnName("city_id");
        builder.Property(r => r.ItemId).HasColumnName("item_id");
        builder.Property(r => r.Produced).HasColumnName("produced");
        builder.Property(r => r.Baseline).HasColumnName("baseline");
        // The city owns its counters: the rows go with it.
        builder.HasOne<CityRow>().WithMany().HasForeignKey(r => r.CityId)
            .HasConstraintName("fk_city_chronicle_counters_cities_city_id").OnDelete(DeleteBehavior.Cascade);
    }
}
