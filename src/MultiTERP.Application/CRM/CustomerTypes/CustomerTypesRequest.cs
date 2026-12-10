namespace MultiTERP.Application.CRM;

public sealed class CustomerTypesRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
