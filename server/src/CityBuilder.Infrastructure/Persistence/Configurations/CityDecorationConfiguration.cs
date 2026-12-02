using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityDecorationRow"/> to <c>city_decorations</c> as core-instructions/06-data-model.md describes it (M1-04).</summary>
public sealed class CityDecorationConfiguration : IEntityTypeConfiguration<CityDecorationRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityDecorationRow> builder)
    {
        builder.ToTable("city_decorations", table => table.HasCheckConstraint("ck_city_decorations_count", "count >= 1"));
        builder.HasKey(r => new { r.CityId, r.DecorationId }).HasName("pk_city_decorations");
        builder.Property(r => r.CityId).HasColumnName("city_id");
        builder.Property(r => r.DecorationId).HasColumnName("decoration_id");
        builder.Property(r => r.Count).HasColumnName("count");
        // The city owns its decorations: the rows go with it.
        builder.HasOne<CityRow>().WithMany().HasForeignKey(r => r.CityId)
            .HasConstraintName("fk_city_decorations_cities_city_id").OnDelete(DeleteBehavior.Cascade);
    }
}
