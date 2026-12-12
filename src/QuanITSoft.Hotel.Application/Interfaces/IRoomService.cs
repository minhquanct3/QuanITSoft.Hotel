using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Rooms;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IRoomService
{
    Task<IReadOnlyList<RoomItemDto>> GetListAsync(string? keyword, CancellationToken cancellationToken = default);

    Task<OperationResult> AddAsync(SaveRoomRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateAsync(SaveRoomRequest request, CancellationToken cancellationToken = default);

    Task<OperationResult> DeleteAsync(int id, string? actorUsername, CancellationToken cancellationToken = default);
}
