using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Application.DTOs.Common;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IBookingService
{
    Task<IReadOnlyList<BookingRoomCardDto>> GetBookingRoomsAsync(CancellationToken cancellationToken = default);

    Task<OpenRoomBillDto?> GetOpenBillByRoomIdAsync(int roomId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingProductOptionDto>> GetAvailableServiceProductsAsync(CancellationToken cancellationToken = default);

    Task<BookingBillDetailDraftDto?> CalculateOvernightCheckInItemAsync(
        int roomId,
        int roomTypeId,
        DateTime dateInput,
        CancellationToken cancellationToken = default);

    Task<BookingOperationResult> CheckInAsync(
        SaveBookingBillRequest request,
        CancellationToken cancellationToken = default);

    Task<BookingOperationResult> UpdateOpenBillAsync(
        SaveBookingBillRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> CancelOpenBillAsync(
        int billId,
        int roomId,
        string? note,
        string? actorUsername,
        CancellationToken cancellationToken = default);

    Task<BookingOperationResult> CheckOutAsync(
        SaveBookingBillRequest request,
        CancellationToken cancellationToken = default);

    Task<OperationResult> ChangeRoomAsync(
        int fromRoomId,
        int toRoomId,
        CancellationToken cancellationToken = default);
}
