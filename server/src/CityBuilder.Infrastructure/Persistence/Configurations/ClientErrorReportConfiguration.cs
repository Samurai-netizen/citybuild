using CityBuilder.Domain.Operations;
using CityBuilder.Infrastructure.Persistence.Rows;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityBuilder.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="ClientErrorReportRow"/> to <c>client_error_reports</c> (<c>core-instructions/06-data-model.md</c>, M1-13 part C).
/// Enforces column length bounds matching <see cref="ClientErrorReport"/> and indexes <c>received_at</c> for 30-day retention pruning.
/// </summary>
public sealed class ClientErrorReportConfiguration : IEntityTypeConfiguration<ClientErrorReportRow>
{
    /// <inheritdoc />
    public void Configure(EntityTypeBuilder<ClientErrorReportRow> builder)
    {
        builder.ToTable("client_error_reports");

        builder.HasKey(e => e.Id).HasName("pk_client_error_reports");
        builder.Property(e => e.Id).HasColumnName("id").UseIdentityByDefaultColumn();
        builder.Property(e => e.ClientVersion).HasColumnName("client_version").HasMaxLength(ClientErrorReport.MaxClientVersionLength).IsRequired();
        builder.Property(e => e.Platform).HasColumnName("platform").HasMaxLength(ClientErrorReport.MaxPlatformLength).IsRequired();
        builder.Property(e => e.ErrorType).HasColumnName("error_type").HasMaxLength(ClientErrorReport.MaxErrorTypeLength).IsRequired();
        builder.Property(e => e.Message).HasColumnName("message").HasMaxLength(ClientErrorReport.MaxMessageLength).IsRequired();
        builder.Property(e => e.StackTrace).HasColumnName("stack_trace").HasMaxLength(ClientErrorReport.MaxStackTraceLength);
        builder.Property(e => e.Context).HasColumnName("context").HasMaxLength(ClientErrorReport.MaxContextLength);
        builder.Property(e => e.ReceivedAt).HasColumnName("received_at").IsRequired();

        builder.HasIndex(e => e.ReceivedAt).HasDatabaseName("ix_client_error_reports_received_at");
    }
}
