using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Rooms;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IRoomTypeService
{
    Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<OperationResult> UpdateAsync(UpdateRoomTypeRequest request, CancellationToken cancellationToken = default);
}
