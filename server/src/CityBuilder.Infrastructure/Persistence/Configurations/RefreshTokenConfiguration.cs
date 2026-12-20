using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>Maps <see cref="RefreshTokenRow"/> to <c>refresh_tokens</c> as core-instructions/06-data-model.md describes it (M1-12).</summary>
public sealed class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshTokenRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<RefreshTokenRow> builder)
    {
        builder.ToTable("refresh_tokens");

        builder.HasKey(t => t.Id).HasName("pk_refresh_tokens");
        builder.Property(t => t.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(t => t.PlayerId).HasColumnName("player_id");
        builder.Property(t => t.FamilyId).HasColumnName("family_id");
        builder.Property(t => t.TokenHash).HasColumnName("token_hash");
        builder.Property(t => t.CreatedAt).HasColumnName("created_at");
        builder.Property(t => t.ExpiresAt).HasColumnName("expires_at");
        builder.Property(t => t.RevokedAt).HasColumnName("revoked_at");
        builder.Property(t => t.ReplacedById).HasColumnName("replaced_by_id");

        builder.HasIndex(t => t.TokenHash).IsUnique().HasDatabaseName("ux_refresh_tokens_token_hash");
        builder.HasIndex(t => t.FamilyId).HasDatabaseName("ix_refresh_tokens_family_id");
        builder.HasIndex(t => t.PlayerId).HasDatabaseName("ix_refresh_tokens_player_id");

        builder.HasOne<PlayerRow>()
            .WithMany()
            .HasForeignKey(t => t.PlayerId)
            .HasConstraintName("fk_refresh_tokens_players")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
