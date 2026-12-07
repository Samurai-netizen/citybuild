using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="CityOrderRow"/> to <c>city_orders</c> as core-instructions/06-data-model.md describes it (M1-05).</summary>
public sealed class CityOrderConfiguration : IEntityTypeConfiguration<CityOrderRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<CityOrderRow> builder)
    {
        builder.ToTable("city_orders", table =>
        {
            table.HasCheckConstraint("ck_city_orders_slot", "slot >= -1");
            // Only the caravan (slot -1) brings a decoration.
            table.HasCheckConstraint("ck_city_orders_decoration", "decoration_id is null or slot = -1");
            // A row holds an order (every order column set, no refill second), or it is an empty board slot waiting for its refill second.
            table.HasCheckConstraint(
                "ck_city_orders_held",
                "(refill_at is null and order_number >= 1 and merchant_id is not null and price >= 0 and created_at >= 0) or " +
                "(slot >= 0 and refill_at >= 0 and order_number is null and merchant_id is null and price is null and created_at is null and decoration_id is null)");
        });
        builder.HasKey(r => new { r.CityId, r.Slot }).HasName("pk_city_orders");
        builder.Property(r => r.CityId).HasColumnName("city_id");
        builder.Property(r => r.Slot).HasColumnName("slot").ValueGeneratedNever();
        builder.Property(r => r.OrderNumber).HasColumnName("order_number");
        builder.Property(r => r.MerchantId).HasColumnName("merchant_id");
        builder.Property(r => r.Price).HasColumnName("price");
        builder.Property(r => r.CreatedAt).HasColumnName("created_at");
        builder.Property(r => r.DecorationId).HasColumnName("decoration_id");
        builder.Property(r => r.RefillAt).HasColumnName("refill_at");
        // The city owns its board: the rows go with it.
        builder.HasOne<CityRow>().WithMany().HasForeignKey(r => r.CityId)
            .HasConstraintName("fk_city_orders_cities_city_id").OnDelete(DeleteBehavior.Cascade);
    }
}
