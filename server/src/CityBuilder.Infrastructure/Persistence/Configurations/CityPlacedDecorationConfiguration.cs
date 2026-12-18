using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityPlacedDecorationRow"/> to <c>city_placed_decorations</c> as core-instructions/06-data-model.md describes it (M1-06).</summary>
public sealed class CityPlacedDecorationConfiguration : IEntityTypeConfiguration<CityPlacedDecorationRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityPlacedDecorationRow> builder)
    {
        builder.ToTable("city_placed_decorations", table => table.HasCheckConstraint("ck_city_placed_decorations_tile", "x >= 0 AND y >= 0"));
        builder.HasKey(r => new { r.CityId, r.X, r.Y }).HasName("pk_city_placed_decorations");
        builder.Property(r => r.CityId).HasColumnName("city_id");
        builder.Property(r => r.X).HasColumnName("x");
        builder.Property(r => r.Y).HasColumnName("y");
        builder.Property(r => r.DecorationId).HasColumnName("decoration_id");
        // The city owns its placed decorations: the rows go with it.
        builder.HasOne<CityRow>().WithMany().HasForeignKey(r => r.CityId)
            .HasConstraintName("fk_city_placed_decorations_cities_city_id").OnDelete(DeleteBehavior.Cascade);
    }
}
