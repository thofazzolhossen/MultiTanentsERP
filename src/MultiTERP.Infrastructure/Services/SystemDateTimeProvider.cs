using MultiTERP.Application.Common.Interfaces;

namespace MultiTERP.Infrastructure.Services;

public sealed class SystemDateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
