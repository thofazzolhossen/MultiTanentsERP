using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class CrmLeadsConfiguration : IEntityTypeConfiguration<CrmLeads>
{
    public void Configure(EntityTypeBuilder<CrmLeads> builder)
    {
        builder.ToTable("CrmLeads");

        builder.Property(x => x.Name).HasMaxLength(128).IsRequired();
        builder.Property(x => x.CompanyName).HasMaxLength(128).IsRequired();
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.Phone).HasMaxLength(32).IsRequired();
        builder.Property(x => x.EstimatedBudget).HasPrecision(18, 2);
        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.ExtraProperties).IsRequired();
        builder.Property(x => x.ExternalId).HasMaxLength(64);

        // Grid default view: newest first, tenant + soft-delete scoped. Keep the
        // index narrow (Id is the clustered key and is included automatically);
        // the page row fetch resolves by primary key after the offset.
        builder.HasIndex(x => new { x.TenantId, x.IsDeleted, x.CreationTime, x.Id })
            .HasDatabaseName("IX_CrmLeads_Tenant_IsDeleted_CreationTime_Id")
            .IsDescending(false, false, true, false);

        builder.HasIndex(x => new { x.TenantId, x.IsDeleted, x.Name, x.Id })
            .HasDatabaseName("IX_CrmLeads_Tenant_IsDeleted_Name_Id");

        builder.HasIndex(x => new { x.TenantId, x.IsDeleted, x.EstimatedBudget, x.Id })
            .HasDatabaseName("IX_CrmLeads_Tenant_IsDeleted_EstimatedBudget_Id");

        builder.HasIndex(x => new { x.TenantId, x.IsDeleted, x.NextFollowUpDate, x.Id })
            .HasDatabaseName("IX_CrmLeads_Tenant_IsDeleted_NextFollowUpDate_Id");

        builder.HasIndex(x => x.AssignedUserId);

        builder.HasOne<CustomerTypes>()
            .WithMany()
            .HasForeignKey(x => x.CustomerTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LeadSources>()
            .WithMany()
            .HasForeignKey(x => x.LeadSourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LeadStages>()
            .WithMany()
            .HasForeignKey(x => x.LeadStageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<CrmServices>()
            .WithMany()
            .HasForeignKey(x => x.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
