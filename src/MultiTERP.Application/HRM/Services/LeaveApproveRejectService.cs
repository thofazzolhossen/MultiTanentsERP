using MultiTERP.Application.HRM.DTOs;
using MultiTERP.Application.HRM.Interfaces;

namespace MultiTERP.Application.HRM.Services;

public sealed class LeaveApproveRejectService : ILeaveApproveRejectService
{
    private readonly ILeaveApprovalService _approvals;

    public LeaveApproveRejectService(ILeaveApprovalService approvals)
    {
        _approvals = approvals;
    }

    public Task<IReadOnlyList<LeaveApplicationDto>> GetAllAsync(
        string? status,
        Guid? employeeId,
        Guid? leaveTypeId,
        CancellationToken cancellationToken = default) =>
        _approvals.GetAllAsync(status, employeeId, leaveTypeId, cancellationToken);

    public Task<LeaveLookupsDto> GetLookupsAsync(CancellationToken cancellationToken = default) =>
        _approvals.GetLookupsAsync(cancellationToken);

    public Task<LeaveApplicationDto> ApproveAsync(
        Guid id,
        LeaveDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        _approvals.ApproveAsync(
            id,
            new AttendanceDecisionRequest { Remarks = request.Remarks },
            cancellationToken);

    public Task<LeaveApplicationDto> RejectAsync(
        Guid id,
        LeaveDecisionRequest request,
        CancellationToken cancellationToken = default) =>
        _approvals.RejectAsync(
            id,
            new AttendanceDecisionRequest { Remarks = request.Remarks },
            cancellationToken);
}
