namespace MultiTERP.Application.Common.Interfaces;

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? UserName { get; }
    string? DisplayName { get; }
    Guid? TenantId { get; }
    string? TenantSlug { get; }
    bool IsHost { get; }
    bool IsAuthenticated { get; }
}
