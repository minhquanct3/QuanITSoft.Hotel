using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Costs;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class CostService : ICostService
{
    private readonly ICostRepository _repository;

    public CostService(ICostRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public Task<CostQueryResult> GetListAsync(
        DateTime fromDate,
        DateTime toDate,
        int typeId,
        string? keyword,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var normalizedFrom = fromDate.Date;
        var normalizedTo = toDate.Date;

        if (normalizedFrom > normalizedTo)
        {
            (normalizedFrom, normalizedTo) = (normalizedTo, normalizedFrom);
        }

        var safeTypeId = typeId is 1 or 2 ? typeId : 0;
        var safePage = page < 1 ? 1 : page;
        var safePageSize = pageSize is < 1 or > 200 ? 10 : pageSize;
        var trimmedKeyword = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();

        return _repository.GetListAsync(
            normalizedFrom,
            normalizedTo,
            safeTypeId,
            trimmedKeyword,
            safePage,
            safePageSize,
            cancellationToken);
    }

    public async Task<CostItemDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return null;
        }

        var entity = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (entity is null || entity.IsCancel)
        {
            return null;
        }

        return new CostItemDto
        {
            Stt = 1,
            Id = entity.Id,
            DateInput = entity.DateInput,
            Content = entity.Content,
            Value = entity.Value,
            Note = entity.Note,
            TypeId = entity.TypeId,
            TypeName = entity.TypeName
        };
    }

    public async Task<OperationResult> AddAsync(
        SaveCostRequest request,
        CancellationToken cancellationToken = default)
    {
        var validationError = ValidateRequest(request);
        if (validationError is not null)
        {
            return OperationResult.Fail(validationError);
        }

        var costType = (CostType)request.TypeId;
        var typeName = GetTypeName(costType);

        var entity = new Cost
        {
            DateInput = request.DateInput.Date,
            Content = request.Content.Trim(),
            Value = request.Value,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            TypeId = costType,
            TypeName = typeName,
            CreateDate = DateTime.Now,
            CreateBy = request.ActorUsername
        };

        var newId = await _repository.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        return newId > 0
            ? OperationResult.Success($"Đã lưu {typeName.ToLowerInvariant()} thành công.")
            : OperationResult.Fail("Lưu phiếu thu chi thất bại.");
    }

    public async Task<OperationResult> UpdateAsync(
        SaveCostRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return OperationResult.Fail("Phiếu thu chi không hợp lệ.");
        }

        var validationError = ValidateRequest(request);
        if (validationError is not null)
        {
            return OperationResult.Fail(validationError);
        }

        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy phiếu thu chi cần cập nhật.");
        }

        var costType = (CostType)request.TypeId;
        var typeName = GetTypeName(costType);

        existing.DateInput = request.DateInput.Date;
        existing.Content = request.Content.Trim();
        existing.Value = request.Value;
        existing.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        existing.TypeId = costType;
        existing.TypeName = typeName;
        existing.ModifiedDate = DateTime.Now;
        existing.ModifiedBy = request.ActorUsername;

        var updated = await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
        return updated
            ? OperationResult.Success("Cập nhật phiếu thu chi thành công.")
            : OperationResult.Fail("Cập nhật phiếu thu chi thất bại.");
    }

    public async Task<OperationResult> DeleteAsync(
        int id,
        string? actorUsername,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return OperationResult.Fail("Phiếu thu chi không hợp lệ.");
        }

        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy phiếu thu chi cần xóa.");
        }

        var deleted = await _repository.SoftDeleteAsync(id, actorUsername, cancellationToken).ConfigureAwait(false);
        return deleted
            ? OperationResult.Success("Đã xóa phiếu thu chi.")
            : OperationResult.Fail("Xóa phiếu thu chi thất bại.");
    }

    private static string? ValidateRequest(SaveCostRequest request)
    {
        if (request.DateInput == default)
        {
            return "Vui lòng chọn ngày tạo phiếu.";
        }

        if (request.TypeId is not (1 or 2))
        {
            return "Vui lòng chọn loại phiếu (Phiếu thu hoặc Phiếu chi).";
        }

        if (string.IsNullOrWhiteSpace(request.Content))
        {
            return "Vui lòng nhập nội dung thu chi.";
        }

        if (request.Value <= 0)
        {
            return "Số tiền phải lớn hơn 0.";
        }

        return null;
    }

    private static string GetTypeName(CostType type) => type switch
    {
        CostType.Receipt => "Phiếu thu",
        CostType.Expense => "Phiếu chi",
        _ => "Khác"
    };
}
