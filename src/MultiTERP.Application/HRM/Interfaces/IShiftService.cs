using MultiTERP.Application.HRM.DTOs;

namespace MultiTERP.Application.HRM.Interfaces;

public interface IShiftService
{
    Task<IReadOnlyList<ShiftDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<ShiftDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);
    Task<ShiftDto> CreateAsync(ShiftRequest request, CancellationToken cancellationToken = default);
    Task UpdateAsync(Guid id, ShiftRequest request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
