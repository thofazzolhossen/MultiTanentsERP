namespace MultiTERP.Application.CRM;

public sealed class ServicesRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}
