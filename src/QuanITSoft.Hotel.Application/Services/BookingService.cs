using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Application.DTOs.Common;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Application.Services;

public sealed class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;
    private readonly IRoomRepository _roomRepository;
    private readonly IRoomTypeRepository _roomTypeRepository;
    private readonly IBillRepository _billRepository;

    public BookingService(
        IBookingRepository bookingRepository,
        IRoomRepository roomRepository,
        IRoomTypeRepository roomTypeRepository,
        IBillRepository billRepository)
    {
        ArgumentNullException.ThrowIfNull(bookingRepository);
        ArgumentNullException.ThrowIfNull(roomRepository);
        ArgumentNullException.ThrowIfNull(roomTypeRepository);
        ArgumentNullException.ThrowIfNull(billRepository);

        _bookingRepository = bookingRepository;
        _roomRepository = roomRepository;
        _roomTypeRepository = roomTypeRepository;
        _billRepository = billRepository;
    }

    public Task<IReadOnlyList<BookingRoomCardDto>> GetBookingRoomsAsync(CancellationToken cancellationToken = default)
        => _bookingRepository.GetBookingRoomsAsync(cancellationToken);

    public Task<OpenRoomBillDto?> GetOpenBillByRoomIdAsync(int roomId, CancellationToken cancellationToken = default)
        => _bookingRepository.GetOpenBillByRoomIdAsync(roomId, cancellationToken);

    public Task<IReadOnlyList<BookingProductOptionDto>> GetAvailableServiceProductsAsync(CancellationToken cancellationToken = default)
        => _bookingRepository.GetAvailableServiceProductsAsync(cancellationToken);

    public async Task<BookingBillDetailDraftDto?> CalculateOvernightCheckInItemAsync(
        int roomId,
        int roomTypeId,
        DateTime dateInput,
        CancellationToken cancellationToken = default)
    {
        var room = await _roomRepository.GetByIdAsync(roomId, cancellationToken).ConfigureAwait(false);
        var roomType = await _roomTypeRepository.GetByIdAsync(roomTypeId, cancellationToken).ConfigureAwait(false);
        var hourlyProduct = await GetHourlyProductOrFallbackAsync(cancellationToken).ConfigureAwait(false);

        if (room is null || roomType is null)
        {
            return null;
        }

        return BookingPricingCalculator.CalculateOvernightCheckInItem(room, roomType, dateInput, hourlyProduct);
    }

    public async Task<BookingOperationResult> CheckInAsync(
        SaveBookingBillRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.RoomId <= 0)
        {
            return BookingOperationResult.Fail("Phòng không hợp lệ.");
        }

        if (request.TypeRoomId <= 0)
        {
            return BookingOperationResult.Fail("Vui lòng chọn loại phòng thuê (Phòng Lạnh / Phòng Quạt).");
        }

        if (request.TourId is not (1 or 2))
        {
            return BookingOperationResult.Fail("Vui lòng chọn hình thức Thuê giờ hoặc Qua đêm.");
        }

        var room = await _roomRepository.GetByIdAsync(request.RoomId, cancellationToken).ConfigureAwait(false);
        if (room is null || room.IsCancel)
        {
            return BookingOperationResult.Fail("Không tìm thấy phòng.");
        }

        if (room.Status != 0)
        {
            return BookingOperationResult.Fail($"Phòng \"{room.Name}\" hiện đang có khách.");
        }

        var roomType = await _roomTypeRepository.GetByIdAsync(request.TypeRoomId, cancellationToken).ConfigureAwait(false);
        var typeRoomName = roomType?.Name ?? (request.TypeRoomId == 1 ? "Phòng Lạnh" : "Phòng Quạt");
        var tourName = request.TourId == 1 ? "Thuê giờ" : "Qua đêm";

        var total = request.Details.Sum(d => d.Total);
        var paymen = total + request.PhuThu - request.SaleOff;
        var hasPaymen = paymen - request.PrePaymen;

        var bill = new Bill
        {
            RoomId = room.Id,
            MotoNumber = string.IsNullOrWhiteSpace(request.MotoNumber) ? null : request.MotoNumber.Trim(),
            DateInput = request.DateInput == default ? DateTime.Now : request.DateInput,
            Total = total,
            PhuThu = request.PhuThu,
            SaleOff = request.SaleOff,
            Paymen = paymen,
            PrePaymen = request.PrePaymen,
            HasPaymen = hasPaymen,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            TourId = request.TourId,
            Tour = tourName,
            TypeRoomId = request.TypeRoomId,
            TypeRoomName = typeRoomName,
            CreateDate = DateTime.Now,
            CreateBy = request.ActorUsername,
            Status = BillStatus.Open
        };

        var details = MapDetails(request.Details);
        var newBillId = await _bookingRepository
            .AddBillAsync(bill, details, room.Name, cancellationToken)
            .ConfigureAwait(false);

        return newBillId > 0
            ? BookingOperationResult.Success($"Đã mở phòng \"{room.Name}\" thành công.", newBillId)
            : BookingOperationResult.Fail("Mở phòng thất bại.");
    }

    public async Task<BookingOperationResult> UpdateOpenBillAsync(
        SaveBookingBillRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.BillId <= 0)
        {
            return BookingOperationResult.Fail("Không tìm thấy hóa đơn đang mở.");
        }

        if (request.TourId is not (1 or 2))
        {
            return BookingOperationResult.Fail("Vui lòng chọn hình thức Thuê giờ hoặc Qua đêm.");
        }

        var roomType = await _roomTypeRepository.GetByIdAsync(request.TypeRoomId, cancellationToken).ConfigureAwait(false);
        var typeRoomName = roomType?.Name ?? (request.TypeRoomId == 1 ? "Phòng Lạnh" : "Phòng Quạt");
        var tourName = request.TourId == 1 ? "Thuê giờ" : "Qua đêm";

        var total = request.Details.Sum(d => d.Total);
        var paymen = total + request.PhuThu - request.SaleOff;
        var hasPaymen = paymen - request.PrePaymen;

        var bill = new Bill
        {
            Id = request.BillId,
            RoomId = request.RoomId,
            MotoNumber = string.IsNullOrWhiteSpace(request.MotoNumber) ? null : request.MotoNumber.Trim(),
            Total = total,
            PhuThu = request.PhuThu,
            SaleOff = request.SaleOff,
            Paymen = paymen,
            PrePaymen = request.PrePaymen,
            HasPaymen = hasPaymen,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            TourId = request.TourId,
            Tour = tourName,
            TypeRoomId = request.TypeRoomId,
            TypeRoomName = typeRoomName,
            ModifiedDate = DateTime.Now,
            ModifiedBy = request.ActorUsername
        };

        var details = MapDetails(request.Details);
        var updated = await _bookingRepository.UpdateBillAsync(bill, details, cancellationToken).ConfigureAwait(false);

        return updated
            ? BookingOperationResult.Success("Cập nhật thông tin phòng thành công.", bill.Id)
            : BookingOperationResult.Fail("Cập nhật thông tin phòng thất bại.");
    }

    public async Task<OperationResult> CancelOpenBillAsync(
        int billId,
        int roomId,
        string? note,
        string? actorUsername,
        CancellationToken cancellationToken = default)
    {
        if (billId <= 0 || roomId <= 0)
        {
            return OperationResult.Fail("Thông tin hóa đơn không hợp lệ.");
        }

        var existingBill = await _billRepository.GetBillByIdAsync(billId, cancellationToken).ConfigureAwait(false);
        if (existingBill is null || existingBill.Status != BillStatus.Open)
        {
            return OperationResult.Fail("Hóa đơn không tồn tại hoặc đã thanh toán.");
        }

        if (existingBill.DateInput.HasValue &&
            !BookingPricingCalculator.CanCancelWithinWindow(existingBill.DateInput.Value, DateTime.Now))
        {
            return OperationResult.Fail($"Đã quá {BookingPricingCalculator.MaxCancelMinutes} phút kể từ lúc nhận phòng, không thể hủy phòng.");
        }

        var cancelled = await _bookingRepository
            .CancelBillAsync(billId, roomId, note, actorUsername, cancellationToken)
            .ConfigureAwait(false);

        return cancelled
            ? OperationResult.Success("Hủy phòng thành công.")
            : OperationResult.Fail("Hủy phòng thất bại.");
    }

    public async Task<BookingOperationResult> CheckOutAsync(
        SaveBookingBillRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.BillId <= 0 || request.RoomId <= 0)
        {
            return BookingOperationResult.Fail("Không tìm thấy hóa đơn để thanh toán.");
        }

        var room = await _roomRepository.GetByIdAsync(request.RoomId, cancellationToken).ConfigureAwait(false);
        var roomType = await _roomTypeRepository.GetByIdAsync(request.TypeRoomId, cancellationToken).ConfigureAwait(false);
        var hourlyProduct = await GetHourlyProductOrFallbackAsync(cancellationToken).ConfigureAwait(false);

        if (room is null || roomType is null)
        {
            return BookingOperationResult.Fail("Không tìm thấy thông tin phòng hoặc bảng giá phòng.");
        }

        var dateOutput = DateTime.Now;
        var dateInput = request.DateInput == default ? dateOutput : request.DateInput;

        var (realTime, totalTime, finalDraftDetails) = request.TourId == 2
            ? BookingPricingCalculator.CalculateOvernightCheckout(
                room, roomType, dateInput, dateOutput, request.Details, hourlyProduct)
            : BookingPricingCalculator.CalculateHourlyCheckout(
                room, roomType, dateInput, dateOutput, request.Details, hourlyProduct);

        if (finalDraftDetails.Count == 0)
        {
            return BookingOperationResult.Fail("Không tính được tiền giờ, vui lòng kiểm tra lại.");
        }

        var totalMoney = finalDraftDetails.Sum(d => d.Total);
        var paymen = totalMoney + request.PhuThu - request.SaleOff;
        var hasPaymen = paymen - request.PrePaymen;

        var bill = new Bill
        {
            Id = request.BillId,
            RoomId = room.Id,
            MotoNumber = string.IsNullOrWhiteSpace(request.MotoNumber) ? null : request.MotoNumber.Trim(),
            DateInput = dateInput,
            DateOutput = dateOutput,
            RealTime = realTime,
            TotalTime = totalTime,
            Total = totalMoney,
            PhuThu = request.PhuThu,
            SaleOff = request.SaleOff,
            Paymen = paymen,
            PrePaymen = request.PrePaymen,
            HasPaymen = hasPaymen,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
            TourId = request.TourId,
            Tour = request.TourId == 2 ? "Qua đêm" : "Thuê giờ",
            TypeRoomId = request.TypeRoomId,
            TypeRoomName = roomType.Name,
            ModifiedDate = dateOutput,
            ModifiedBy = request.ActorUsername,
            Status = BillStatus.Paid
        };

        var details = MapDetails(finalDraftDetails);
        var paid = await _bookingRepository.CompletePaymentAsync(bill, details, cancellationToken).ConfigureAwait(false);

        return paid
            ? BookingOperationResult.Success($"Thanh toán phòng \"{room.Name}\" thành công ({paymen:N0} đ).", bill.Id)
            : BookingOperationResult.Fail("Thanh toán hóa đơn thất bại.");
    }

    public async Task<OperationResult> ChangeRoomAsync(
        int fromRoomId,
        int toRoomId,
        CancellationToken cancellationToken = default)
    {
        if (fromRoomId <= 0 || toRoomId <= 0)
        {
            return OperationResult.Fail("Vui lòng chọn phòng chuyển đi và phòng chuyển tới.");
        }

        if (fromRoomId == toRoomId)
        {
            return OperationResult.Fail("Phòng chuyển tới phải khác phòng hiện tại.");
        }

        var fromRoom = await _roomRepository.GetByIdAsync(fromRoomId, cancellationToken).ConfigureAwait(false);
        var toRoom = await _roomRepository.GetByIdAsync(toRoomId, cancellationToken).ConfigureAwait(false);

        if (fromRoom is null || toRoom is null || fromRoom.IsCancel || toRoom.IsCancel)
        {
            return OperationResult.Fail("Không tìm thấy thông tin phòng.");
        }

        if (fromRoom.Status != 1)
        {
            return OperationResult.Fail($"Phòng \"{fromRoom.Name}\" hiện không có khách.");
        }

        if (toRoom.Status != 0)
        {
            return OperationResult.Fail($"Phòng \"{toRoom.Name}\" đang có khách, không thể chuyển tới.");
        }

        var changed = await _bookingRepository
            .ChangeRoomAsync(fromRoom.Id, toRoom.Id, toRoom.Name, cancellationToken)
            .ConfigureAwait(false);

        return changed
            ? OperationResult.Success($"Đã đổi từ phòng \"{fromRoom.Name}\" sang \"{toRoom.Name}\".")
            : OperationResult.Fail("Đổi phòng thất bại.");
    }

    private async Task<Product> GetHourlyProductOrFallbackAsync(CancellationToken cancellationToken)
    {
        var product = await _bookingRepository.GetProductByIdAsync(1, cancellationToken).ConfigureAwait(false);
        return product ?? new Product
        {
            Id = 1,
            Name = "Tiền giờ",
            UnitId = 1,
            UnitName = "Giờ"
        };
    }

    private static List<BillDetail> MapDetails(IEnumerable<BookingBillDetailDraftDto> drafts)
    {
        return drafts
            .Select(d => new BillDetail
            {
                ProductId = d.ProductId,
                ProductName = d.ProductName,
                UnitName = d.UnitName,
                PriceOutput = d.PriceOutput,
                Qty = d.Qty,
                Total = d.Total,
                Note = string.IsNullOrWhiteSpace(d.Note) ? null : d.Note.Trim(),
                Active = true
            })
            .ToList();
    }
}
