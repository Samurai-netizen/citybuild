using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityOrderGoodRow"/> to <c>city_order_goods</c> as core-instructions/06-data-model.md describes it (M1-05).</summary>
public sealed class CityOrderGoodConfiguration : IEntityTypeConfiguration<CityOrderGoodRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityOrderGoodRow> builder)
    {
        builder.ToTable("city_order_goods", table => table.HasCheckConstraint("ck_city_order_goods_quantity", "quantity > 0"));
        builder.HasKey(r => new { r.CityId, r.Slot, r.ItemId }).HasName("pk_city_order_goods");
        builder.Property(r => r.CityId).HasColumnName("city_id");
        builder.Property(r => r.Slot).HasColumnName("slot").ValueGeneratedNever();
        builder.Property(r => r.ItemId).HasColumnName("item_id");
        builder.Property(r => r.Quantity).HasColumnName("quantity");
        // The order owns its goods: the rows go with it.
        builder.HasOne<CityOrderRow>().WithMany().HasForeignKey(r => new { r.CityId, r.Slot })
            .HasConstraintName("fk_city_order_goods_city_orders_slot").OnDelete(DeleteBehavior.Cascade);
    }
}
