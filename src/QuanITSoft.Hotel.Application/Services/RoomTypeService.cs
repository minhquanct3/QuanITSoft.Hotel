using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Rooms;
using QuanITSoft.Hotel.Application.Interfaces;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class RoomTypeService : IRoomTypeService
{
    private readonly IRoomTypeRepository _repository;

    public RoomTypeService(IRoomTypeRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<IReadOnlyList<RoomTypeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var entities = await _repository.GetAllActiveAsync(cancellationToken).ConfigureAwait(false);
        return entities
            .Select(e => new RoomTypeDto
            {
                Id = e.Id,
                Name = e.Name,
                FirstTime = e.FirstTime,
                NextHour = e.NextHour,
                FullDay = e.FullDay,
                FullDayDoi = e.FullDayDoi,
                SurchargeHour = e.SurchargeHour,
                SurchargeHourDoi = e.SurchargeHourDoi,
                RoundingTime = e.RoundingTime,
                Note = e.Note
            })
            .ToList();
    }

    public async Task<OperationResult> UpdateAsync(
        UpdateRoomTypeRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return OperationResult.Fail("Vui lòng chọn loại phòng cần cập nhật.");
        }

        if (request.FirstTime <= 0 || request.NextHour < 0 || request.FullDay <= 0 || request.SurchargeHour < 0)
        {
            return OperationResult.Fail("Vui lòng nhập đơn giá hợp lệ (Giá giờ đầu và Qua đêm phải lớn hơn 0).");
        }

        if (request.FullDayDoi < 0 || request.SurchargeHourDoi < 0)
        {
            return OperationResult.Fail("Giá phòng đôi không được nhỏ hơn 0.");
        }

        if (request.RoundingTime is < 0 or > 59)
        {
            return OperationResult.Fail("Thời gian làm tròn phải nằm trong khoảng từ 0 đến 59 phút.");
        }

        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null)
        {
            return OperationResult.Fail("Không tìm thấy cấu hình loại phòng.");
        }

        existing.FirstTime = request.FirstTime;
        existing.NextHour = request.NextHour;
        existing.FullDay = request.FullDay;
        existing.FullDayDoi = request.FullDayDoi;
        existing.SurchargeHour = request.SurchargeHour;
        existing.SurchargeHourDoi = request.SurchargeHourDoi;
        existing.RoundingTime = request.RoundingTime;
        existing.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();

        var updated = await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
        return updated
            ? OperationResult.Success($"Đã cập nhật cấu hình tiền giờ cho \"{existing.Name}\".")
            : OperationResult.Fail("Cập nhật cấu hình tiền giờ thất bại.");
    }
}
