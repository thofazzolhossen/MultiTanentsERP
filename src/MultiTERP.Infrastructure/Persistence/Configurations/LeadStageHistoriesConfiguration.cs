using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Infrastructure.Persistence.Configurations;

public sealed class LeadStageHistoriesConfiguration : IEntityTypeConfiguration<LeadStageHistories>
{
    public void Configure(EntityTypeBuilder<LeadStageHistories> builder)
    {
        builder.ToTable("CrmLeadStageHistories");

        builder.Property(x => x.Remarks).HasMaxLength(1000);
        builder.Property(x => x.CreationTime).IsRequired();

        builder.HasIndex(x => new { x.TenantId, x.LeadId });

        builder.HasOne<CrmLeads>()
            .WithMany()
            .HasForeignKey(x => x.LeadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LeadStages>()
            .WithMany()
            .HasForeignKey(x => x.NewStageId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<LeadStages>()
            .WithMany()
            .HasForeignKey(x => x.OldStageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
