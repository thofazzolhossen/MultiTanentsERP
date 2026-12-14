namespace MultiTERP.Application.Automation;

/// <summary>
/// Row payload posted by the Google Apps Script trigger. Lookup fields are
/// matched by name inside the tenant that owns the API key.
/// </summary>
public sealed class AutomationLeadRequest
{
    public int? RowNumber { get; set; }

    public string Name { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public decimal EstimatedBudget { get; set; }

    public string CustomerType { get; set; } = string.Empty;
    public string LeadSource { get; set; } = string.Empty;
    public string LeadStage { get; set; } = string.Empty;
    public string Service { get; set; } = string.Empty;
    public string? AssignedTo { get; set; }

    public DateTime? ExpectedCloseDate { get; set; }
    public DateTime? NextFollowUpDate { get; set; }

    public string? ExternalId { get; set; }
    public string? Remarks { get; set; }

    public bool IsConvertedToDeal { get; set; }
    public DateTime? ConvertedToDealTime { get; set; }
}
