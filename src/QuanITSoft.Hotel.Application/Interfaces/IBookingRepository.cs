using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Core.Entities;

namespace QuanITSoft.Hotel.Application.Interfaces;

public interface IBookingRepository
{
    Task<IReadOnlyList<BookingRoomCardDto>> GetBookingRoomsAsync(CancellationToken cancellationToken = default);

    Task<OpenRoomBillDto?> GetOpenBillByRoomIdAsync(int roomId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<BookingProductOptionDto>> GetAvailableServiceProductsAsync(CancellationToken cancellationToken = default);

    Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default);

    Task<int> AddBillAsync(Bill bill, IReadOnlyList<BillDetail> details, string roomName, CancellationToken cancellationToken = default);

    Task<bool> UpdateBillAsync(Bill bill, IReadOnlyList<BillDetail> details, CancellationToken cancellationToken = default);

    Task<bool> CancelBillAsync(int billId, int roomId, string? note, string? modifiedBy, CancellationToken cancellationToken = default);

    Task<bool> CompletePaymentAsync(Bill bill, IReadOnlyList<BillDetail> details, CancellationToken cancellationToken = default);

    Task<bool> ChangeRoomAsync(int fromRoomId, int toRoomId, string toRoomName, CancellationToken cancellationToken = default);
}
