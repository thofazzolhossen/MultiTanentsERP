using MultiTERP.Application.CRM.DTOs;
using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM.Mappings;

public static class CrmMappings
{
    public static CustomerTypeDto ToDto(this CustomerType customerType) =>
        new(customerType.Id, customerType.Name, customerType.Description,
            customerType.IsActive, customerType.CreationTime);

    public static void Apply(this CustomerType customerType, CustomerTypeRequest request)
    {
        customerType.Name = request.Name.Trim();
        customerType.Description = request.Description?.Trim();
        customerType.IsActive = request.IsActive;
    }

    public static CustomerDto ToDto(this Customer customer) =>
        new(customer.Id, customer.Name, customer.Email, customer.Phone, customer.Website,
            customer.Industry, customer.Notes, customer.IsActive, customer.CreatedAtUtc);

    public static LeadDto ToDto(this Lead lead) =>
        new(lead.Id, lead.CompanyName, lead.ContactName, lead.Email, lead.Phone,
            lead.Status, lead.EstimatedValue, lead.Notes, lead.CreatedAtUtc);

    public static OpportunityDto ToDto(this Opportunity opportunity, string customerName) =>
        new(opportunity.Id, opportunity.CustomerId, customerName, opportunity.Name,
            opportunity.Amount, opportunity.Stage, opportunity.ExpectedCloseDate,
            opportunity.Notes, opportunity.CreatedAtUtc);

    public static void Apply(this Customer customer, CustomerRequest request)
    {
        customer.Name = request.Name.Trim();
        customer.Email = request.Email?.Trim();
        customer.Phone = request.Phone?.Trim();
        customer.Website = request.Website?.Trim();
        customer.Industry = request.Industry?.Trim();
        customer.Notes = request.Notes?.Trim();
        customer.IsActive = request.IsActive;
    }

    public static void Apply(this Lead lead, LeadRequest request)
    {
        lead.CompanyName = request.CompanyName.Trim();
        lead.ContactName = request.ContactName.Trim();
        lead.Email = request.Email?.Trim();
        lead.Phone = request.Phone?.Trim();
        lead.Status = request.Status;
        lead.EstimatedValue = request.EstimatedValue;
        lead.Notes = request.Notes?.Trim();
    }

    public static void Apply(this Opportunity opportunity, OpportunityRequest request)
    {
        opportunity.CustomerId = request.CustomerId;
        opportunity.Name = request.Name.Trim();
        opportunity.Amount = request.Amount;
        opportunity.Stage = request.Stage;
        opportunity.ExpectedCloseDate = request.ExpectedCloseDate;
        opportunity.Notes = request.Notes?.Trim();
    }
}
