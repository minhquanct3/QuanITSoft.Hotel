using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Rooms;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class RoomService : IRoomService
{
    private readonly IRoomRepository _repository;
    private readonly ILicenseLimitProvider _licenseLimitProvider;

    public RoomService(
        IRoomRepository repository,
        ILicenseLimitProvider licenseLimitProvider)
    {
        ArgumentNullException.ThrowIfNull(repository);
        ArgumentNullException.ThrowIfNull(licenseLimitProvider);

        _repository = repository;
        _licenseLimitProvider = licenseLimitProvider;
    }

    public async Task<IReadOnlyList<RoomItemDto>> GetListAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var trimmed = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        var rooms = await _repository.GetListAsync(trimmed, cancellationToken).ConfigureAwait(false);

        return rooms
            .Select(r => new RoomItemDto
            {
                Id = r.Id,
                AreaId = r.AreaId,
                Name = r.Name,
                Note = r.Note,
                Status = r.Status,
                Finish = r.Finish,
                IsCancel = r.IsCancel,
                FType = r.FType == 2 ? 2 : 1
            })
            .ToList();
    }

    public async Task<OperationResult> AddAsync(
        SaveRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult.Fail("Vui lòng nhập tên phòng.");
        }

        var fType = request.FType == 2 ? 2 : 1;

        var maxRooms = _licenseLimitProvider.MaxRooms;
        if (maxRooms > 0)
        {
            var currentRoomCount = await _repository.CountActiveAsync(cancellationToken).ConfigureAwait(false);
            if (currentRoomCount >= maxRooms)
            {
                return OperationResult.Fail(
                    $"Gói bản quyền {_licenseLimitProvider.CurrentEdition} chỉ cho phép tối đa {maxRooms} phòng (hiện có {currentRoomCount} phòng). Vui lòng nâng cấp bản quyền.");
            }
        }

        var duplicated = await _repository.ExistsByNameAsync(name, null, cancellationToken).ConfigureAwait(false);
        if (duplicated)
        {
            return OperationResult.Fail($"Phòng \"{name}\" đã tồn tại.");
        }

        var entity = new Room
        {
            AreaId = 1,
            Name = name,
            FType = fType,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            Status = 0,
            Finish = 0,
            IsCancel = false,
            CreateDate = DateTime.Now,
            CreateBy = request.ActorUsername
        };

        var newId = await _repository.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        return newId > 0
            ? OperationResult.Success($"Đã thêm phòng \"{name}\".")
            : OperationResult.Fail("Thêm phòng mới thất bại.");
    }

    public async Task<OperationResult> UpdateAsync(
        SaveRoomRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return OperationResult.Fail("Vui lòng chọn phòng cần cập nhật.");
        }

        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult.Fail("Vui lòng nhập tên phòng.");
        }

        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy phòng cần cập nhật.");
        }

        if (existing.Status != 0)
        {
            return OperationResult.Fail("Phòng đang có khách, không thể chỉnh sửa lúc này.");
        }

        var duplicated = await _repository.ExistsByNameAsync(name, request.Id, cancellationToken).ConfigureAwait(false);
        if (duplicated)
        {
            return OperationResult.Fail($"Tên phòng \"{name}\" đã được sử dụng.");
        }

        existing.Name = name;
        existing.FType = request.FType == 2 ? 2 : 1;
        existing.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        existing.ModifiedDate = DateTime.Now;
        existing.ModifiedBy = request.ActorUsername;

        var updated = await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
        return updated
            ? OperationResult.Success($"Đã cập nhật phòng \"{name}\".")
            : OperationResult.Fail("Cập nhật phòng thất bại.");
    }

    public async Task<OperationResult> DeleteAsync(
        int id,
        string? actorUsername,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return OperationResult.Fail("Phòng không hợp lệ.");
        }

        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy phòng cần xóa.");
        }

        if (existing.Status != 0)
        {
            return OperationResult.Fail("Phòng đang có khách, không thể xóa.");
        }

        var deleted = await _repository.SoftDeleteAsync(id, actorUsername, cancellationToken).ConfigureAwait(false);
        return deleted
            ? OperationResult.Success($"Đã xóa phòng \"{existing.Name}\".")
            : OperationResult.Fail("Xóa phòng thất bại.");
    }
}
