using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MultiTERP.Application.Common.Interfaces;
using MultiTERP.Application.CRM;
using MultiTERP.Shared.Enums;
using MultiTERP.Shared.Modules;
using MultiTERP.Web.Controllers;
using MultiTERP.Web.Filters;

namespace MultiTERP.Web.Areas.Sales.Controllers;

[Area("Sales")]
[Authorize]
[RequireModule(ModuleKeys.Sales)]
public sealed class QuotationsController : SalesDocumentsControllerBase
{
    public QuotationsController(
        ISalesDocumentsService documents,
        IPermissionService permissions,
        IValidator<SalesDocumentRequest> validator)
        : base(documents, permissions, validator)
    {
    }

    protected override SalesDocumentType DocumentType => SalesDocumentType.Quotation;
    protected override string PageKey => PageKeys.SalesQuotations;

    [HttpGet]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Read)]
    public Task<IActionResult> Index(CancellationToken cancellationToken) =>
        IndexCore(cancellationToken);

    [HttpGet]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Read)]
    public Task<IActionResult> List(CancellationToken cancellationToken) =>
        ListCore(cancellationToken);

    [HttpGet]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Read)]
    public Task<IActionResult> Get(Guid id, CancellationToken cancellationToken) =>
        GetCore(id, cancellationToken);

    [HttpGet]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Read)]
    public Task<IActionResult> Summary(CancellationToken cancellationToken) =>
        SummaryCore(cancellationToken);

    [HttpPost]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Create)]
    public Task<IActionResult> Create(SalesDocumentRequest request, CancellationToken cancellationToken) =>
        CreateCore(request, cancellationToken);

    [HttpPost]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Update)]
    public Task<IActionResult> Update(
        Guid id,
        SalesDocumentRequest request,
        CancellationToken cancellationToken) =>
        UpdateCore(id, request, cancellationToken);

    [HttpPost]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Delete)]
    public Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        DeleteCore(id, cancellationToken);

    [HttpGet]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Read)]
    public Task<IActionResult> DownloadPdf(Guid id, CancellationToken cancellationToken) =>
        DownloadCore(id, cancellationToken);

    [HttpPost]
    [RequirePermission(PageKeys.SalesQuotations, CrudAction.Update)]
    public Task<IActionResult> Send(
        Guid id,
        SendSalesDocumentRequest request,
        CancellationToken cancellationToken) =>
        SendCore(id, request, cancellationToken);
}
