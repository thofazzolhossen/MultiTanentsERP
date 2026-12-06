using MultiTERP.Domain.Administration.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class TenantModuleConfiguration : IEntityTypeConfiguration<TenantModule>
{
    public void Configure(EntityTypeBuilder<TenantModule> builder)
    {
        builder.Property(m => m.ModuleKey).HasMaxLength(60).IsRequired();
        builder.HasIndex(m => new { m.TenantId, m.ModuleKey }).IsUnique();

        builder.HasOne(m => m.Tenant)
            .WithMany(t => t.Modules)
            .HasForeignKey(m => m.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class TenantPageConfiguration : IEntityTypeConfiguration<TenantPage>
{
    public void Configure(EntityTypeBuilder<TenantPage> builder)
    {
        builder.Property(p => p.ModuleKey).HasMaxLength(60).IsRequired();
        builder.Property(p => p.PageKey).HasMaxLength(120).IsRequired();
        builder.HasIndex(p => new { p.TenantId, p.PageKey }).IsUnique();

        builder.HasOne(p => p.Tenant)
            .WithMany(t => t.Pages)
            .HasForeignKey(p => p.TenantId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class RolePermissionConfiguration : IEntityTypeConfiguration<RolePermission>
{
    public void Configure(EntityTypeBuilder<RolePermission> builder)
    {
        builder.Property(p => p.PageKey).HasMaxLength(120).IsRequired();
        builder.HasIndex(p => new { p.RoleId, p.PageKey }).IsUnique();

        builder.HasOne(p => p.Role)
            .WithMany(r => r.Permissions)
            .HasForeignKey(p => p.RoleId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class UserPermissionConfiguration : IEntityTypeConfiguration<UserPermission>
{
    public void Configure(EntityTypeBuilder<UserPermission> builder)
    {
        builder.Property(p => p.PageKey).HasMaxLength(120).IsRequired();
        builder.HasIndex(p => new { p.UserId, p.PageKey }).IsUnique();

        builder.HasOne(p => p.User)
            .WithMany(u => u.Permissions)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
