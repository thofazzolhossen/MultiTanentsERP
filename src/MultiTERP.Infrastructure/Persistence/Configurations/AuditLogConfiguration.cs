using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.Administration.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(a => a.UserName).HasMaxLength(200).IsRequired();
        builder.Property(a => a.Action).HasMaxLength(120).IsRequired();
        builder.Property(a => a.EntityName).HasMaxLength(120).IsRequired();
        builder.Property(a => a.EntityId).HasMaxLength(80);
        builder.Property(a => a.Details).HasMaxLength(2000);

        builder.HasIndex(a => new { a.TenantId, a.TimestampUtc });
    }
}
