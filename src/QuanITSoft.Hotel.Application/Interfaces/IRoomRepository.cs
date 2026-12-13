using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IRoomRepository
{
    Task<IReadOnlyList<Room>> GetListAsync(string? keyword, CancellationToken cancellationToken = default);

    Task<Room?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<int> CountActiveAsync(CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, int? excludeId, CancellationToken cancellationToken = default);

    Task<int> AddAsync(Room room, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(Room room, CancellationToken cancellationToken = default);

    Task<bool> SoftDeleteAsync(int id, string? modifiedBy, CancellationToken cancellationToken = default);
}
