using MultiTERP.Domain.CRM.Entities;

namespace MultiTERP.Application.CRM;

public static class CrmLeadsMappings
{
    public static CrmLeadsDto ToDto(
        this CrmLeads lead,
        string customerTypeName,
        string leadSourceName,
        string leadStageName,
        string serviceName,
        string? assignedUserName) =>
        new(lead.Id, lead.Name, lead.CompanyName, lead.Email, lead.Phone,
            lead.EstimatedBudget, lead.ExpectedCloseDate, lead.NextFollowUpDate,
            lead.Remarks, lead.CustomerTypeId, customerTypeName,
            lead.LeadSourceId, leadSourceName, lead.LeadStageId, leadStageName,
            lead.ServiceId, serviceName, lead.AssignedUserId, assignedUserName,
            lead.ExternalId, lead.ConvertedToDealTime, lead.IsConvertedToDeal,
            lead.CreationTime);

    public static void Apply(this CrmLeads lead, CrmLeadsRequest request)
    {
        lead.Name = request.Name.Trim();
        lead.CompanyName = request.CompanyName.Trim();
        lead.Email = request.Email.Trim();
        lead.Phone = request.Phone.Trim();
        lead.EstimatedBudget = request.EstimatedBudget;
        lead.ExpectedCloseDate = request.ExpectedCloseDate;
        lead.NextFollowUpDate = request.NextFollowUpDate;
        lead.Remarks = request.Remarks?.Trim();
        lead.CustomerTypeId = request.CustomerTypeId;
        lead.LeadSourceId = request.LeadSourceId;
        lead.LeadStageId = request.LeadStageId;
        lead.ServiceId = request.ServiceId;
        lead.AssignedUserId = request.AssignedUserId;
        lead.ExternalId = request.ExternalId?.Trim();
        lead.ConvertedToDealTime = request.ConvertedToDealTime;
        lead.IsConvertedToDeal = request.IsConvertedToDeal;
    }
}
