using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.DTOs.Products;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _repository;

    public ProductService(IProductRepository repository)
    {
        ArgumentNullException.ThrowIfNull(repository);
        _repository = repository;
    }

    public async Task<IReadOnlyList<UnitOptionDto>> GetUnitsAsync(CancellationToken cancellationToken = default)
    {
        var units = await _repository.GetUnitsAsync(cancellationToken).ConfigureAwait(false);
        return units.Select(u => new UnitOptionDto(u.Id, u.Name)).ToList();
    }

    public async Task<IReadOnlyList<ProductItemDto>> GetListAsync(
        string? keyword,
        CancellationToken cancellationToken = default)
    {
        var trimmed = string.IsNullOrWhiteSpace(keyword) ? null : keyword.Trim();
        var items = await _repository.GetListAsync(trimmed, cancellationToken).ConfigureAwait(false);

        return items
            .Select((p, idx) => new ProductItemDto
            {
                Stt = idx + 1,
                Id = p.Id,
                Name = p.Name,
                PriceInput = p.PriceInput,
                PriceOutput = p.PriceOutput,
                UnitId = p.UnitId,
                UnitName = p.UnitName,
                Note = p.Note
            })
            .ToList();
    }

    public async Task<OperationResult> AddAsync(
        SaveProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult.Fail("Vui lòng nhập tên dịch vụ / món.");
        }

        if (request.UnitId <= 0)
        {
            return OperationResult.Fail("Vui lòng chọn đơn vị tính.");
        }

        if (request.PriceInput < 0 || request.PriceOutput < 0)
        {
            return OperationResult.Fail("Giá nhập và giá bán không được nhỏ hơn 0.");
        }

        var duplicated = await _repository.ExistsByNameAsync(name, null, cancellationToken).ConfigureAwait(false);
        if (duplicated)
        {
            return OperationResult.Fail($"Dịch vụ \"{name}\" đã tồn tại.");
        }

        var entity = new Product
        {
            Name = name,
            UnitId = request.UnitId,
            UnitName = request.UnitName?.Trim() ?? string.Empty,
            PriceInput = request.PriceInput,
            PriceOutput = request.PriceOutput,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            CreateDate = DateTime.Now,
            CreateBy = request.ActorUsername
        };

        var id = await _repository.AddAsync(entity, cancellationToken).ConfigureAwait(false);
        return id > 0
            ? OperationResult.Success($"Đã thêm dịch vụ \"{name}\".")
            : OperationResult.Fail("Thêm dịch vụ thất bại.");
    }

    public async Task<OperationResult> UpdateAsync(
        SaveProductRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Id <= 0)
        {
            return OperationResult.Fail("Vui lòng chọn dịch vụ cần cập nhật.");
        }

        var name = request.Name?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return OperationResult.Fail("Vui lòng nhập tên dịch vụ / món.");
        }

        if (request.UnitId <= 0)
        {
            return OperationResult.Fail("Vui lòng chọn đơn vị tính.");
        }

        if (request.PriceInput < 0 || request.PriceOutput < 0)
        {
            return OperationResult.Fail("Giá nhập và giá bán không được nhỏ hơn 0.");
        }

        var existing = await _repository.GetByIdAsync(request.Id, cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy dịch vụ cần cập nhật.");
        }

        var duplicated = await _repository.ExistsByNameAsync(name, request.Id, cancellationToken).ConfigureAwait(false);
        if (duplicated)
        {
            return OperationResult.Fail($"Tên dịch vụ \"{name}\" đã được sử dụng.");
        }

        existing.Name = name;
        existing.UnitId = request.UnitId;
        existing.UnitName = request.UnitName?.Trim() ?? string.Empty;
        existing.PriceInput = request.PriceInput;
        existing.PriceOutput = request.PriceOutput;
        existing.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        existing.ModifiedDate = DateTime.Now;
        existing.ModifiedBy = request.ActorUsername;

        var updated = await _repository.UpdateAsync(existing, cancellationToken).ConfigureAwait(false);
        return updated
            ? OperationResult.Success($"Đã cập nhật dịch vụ \"{name}\".")
            : OperationResult.Fail("Cập nhật dịch vụ thất bại.");
    }

    public async Task<OperationResult> DeleteAsync(
        int id,
        string? actorUsername,
        CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return OperationResult.Fail("Dịch vụ không hợp lệ.");
        }

        if (id == 1)
        {
            return OperationResult.Fail("Không thể xóa dịch vụ hệ thống \"Tiền giờ\" (ID = 1).");
        }

        var existing = await _repository.GetByIdAsync(id, cancellationToken).ConfigureAwait(false);
        if (existing is null || existing.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy dịch vụ cần xóa.");
        }

        var deleted = await _repository.SoftDeleteAsync(id, actorUsername, cancellationToken).ConfigureAwait(false);
        return deleted
            ? OperationResult.Success($"Đã xóa dịch vụ \"{existing.Name}\".")
            : OperationResult.Fail("Xóa dịch vụ thất bại.");
    }
}
