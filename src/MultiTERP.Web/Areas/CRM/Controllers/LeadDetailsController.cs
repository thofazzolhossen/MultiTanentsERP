using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.CRM.Controllers;

[Area("CRM")]
[Authorize]
[RequireModule(ModuleKeys.Crm)]
public sealed class LeadDetailsController : BaseController
{
    private readonly ICrmLeadsService _leads;
    private readonly ILeadStageHistoriesService _histories;

    public LeadDetailsController(
        ICrmLeadsService leads,
        ILeadStageHistoriesService histories)
    {
        _leads = leads;
        _histories = histories;
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadDetails, CrudAction.Read)]
    public IActionResult Index()
    {
        return View("LeadDetailsIndex");
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadDetails, CrudAction.Read)]
    public async Task<IActionResult> List(CancellationToken cancellationToken)
    {
        var leads = await _leads.GetAllAsync(cancellationToken);

        return Json(leads.Select(lead => new
        {
            lead.Id,
            lead.Name,
            lead.CompanyName,
            lead.Email,
            lead.Phone,
            lead.LeadStageName,
            lead.LeadSourceName,
            lead.AssignedUserName,
            lead.EstimatedBudget,
            lead.NextFollowUpDate,
            lead.IsConvertedToDeal,
            lead.CreationTime
        }));
    }

    [HttpGet]
    [RequirePermission(PageKeys.CrmLeadDetails, CrudAction.Read)]
    public async Task<IActionResult> Detail(Guid id, CancellationToken cancellationToken)
    {
        var lead = await _leads.GetAsync(id, cancellationToken);
        if (lead is null)
        {
            return NotFound(new
            {
                success = false,
                message = "Lead not found."
            });
        }

        var history = await _histories.GetByLeadAsync(id, cancellationToken);

        return Json(new
        {
            lead,
            history
        });
    }
}
