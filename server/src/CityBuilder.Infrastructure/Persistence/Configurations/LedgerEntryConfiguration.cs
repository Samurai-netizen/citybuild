using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="LedgerEntryRow"/> to <c>ledger_entries</c> as core-instructions/06-data-model.md describes it.</summary>
public sealed class LedgerEntryConfiguration : IEntityTypeConfiguration<LedgerEntryRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<LedgerEntryRow> builder)
    {
        builder.ToTable("ledger_entries");

        builder.HasKey(e => e.Id).HasName("pk_ledger_entries");
        builder.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        builder.Property(e => e.CityId).HasColumnName("city_id");
        builder.Property(e => e.ItemId).HasColumnName("item_id");
        builder.Property(e => e.Delta).HasColumnName("delta");
        builder.Property(e => e.BalanceAfter).HasColumnName("balance_after");
        builder.Property(e => e.Reason).HasColumnName("reason");
        builder.Property(e => e.RefType).HasColumnName("ref_type");
        builder.Property(e => e.RefId).HasColumnName("ref_id");
        builder.Property(e => e.CreatedAt).HasColumnName("created_at");

        builder.HasIndex(e => new { e.CityId, e.CreatedAt }).HasDatabaseName("ix_ledger_entries_city_id_created_at");
        // No FK to cities (M1-12 Part B): when a deleted player's town is purged after the grace period, ledger_entries stays intact and auditable.
    }
}
