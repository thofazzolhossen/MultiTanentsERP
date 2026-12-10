using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class SalesPipelinesMappings
{
    public static SalesPipelinesDto ToDto(this SalesPipelines salesPipelines) =>
        new(salesPipelines.Id, salesPipelines.Name, salesPipelines.Description,
            salesPipelines.IsActive, salesPipelines.CreationTime);

    public static void Apply(this SalesPipelines salesPipelines, SalesPipelinesRequest request)
    {
        salesPipelines.Name = request.Name.Trim();
        salesPipelines.Description = request.Description?.Trim();
        salesPipelines.IsActive = request.IsActive;
    }
}
