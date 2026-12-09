using MultiTERP.Domain.CRM.Enums;

namespace MultiTERP.Application.CRM.DTOs;

public sealed record CustomerTypeDto(
    Guid Id,
    string Name,
    string? Description,
    bool IsActive,
    DateTime CreationTime);

public sealed class CustomerTypeRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record CustomerDto(
    Guid Id,
    string Name,
    string? Email,
    string? Phone,
    string? Website,
    string? Industry,
    string? Notes,
    bool IsActive,
    DateTime CreatedAtUtc);

public sealed class CustomerRequest
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Website { get; set; }
    public string? Industry { get; set; }
    public string? Notes { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed record LeadDto(
    Guid Id,
    string CompanyName,
    string ContactName,
    string? Email,
    string? Phone,
    LeadStatus Status,
    decimal EstimatedValue,
    string? Notes,
    DateTime CreatedAtUtc);

public sealed class LeadRequest
{
    public string CompanyName { get; set; } = string.Empty;
    public string ContactName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public LeadStatus Status { get; set; } = LeadStatus.New;
    public decimal EstimatedValue { get; set; }
    public string? Notes { get; set; }
}

public sealed record OpportunityDto(
    Guid Id,
    Guid CustomerId,
    string CustomerName,
    string Name,
    decimal Amount,
    OpportunityStage Stage,
    DateTime? ExpectedCloseDate,
    string? Notes,
    DateTime CreatedAtUtc);

public sealed class OpportunityRequest
{
    public Guid CustomerId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public OpportunityStage Stage { get; set; } = OpportunityStage.Prospecting;
    public DateTime? ExpectedCloseDate { get; set; }
    public string? Notes { get; set; }
}
