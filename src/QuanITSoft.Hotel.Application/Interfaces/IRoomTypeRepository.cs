using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IRoomTypeRepository
{
    Task<IReadOnlyList<RoomType>> GetAllActiveAsync(CancellationToken cancellationToken = default);

    Task<RoomType?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<bool> UpdateAsync(RoomType roomType, CancellationToken cancellationToken = default);
}
