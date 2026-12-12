using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.DTOs.Booking;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Entities;
using QuanITSoft.Hotel.Infrastructure.Data;

namespace QuanITSoft.Hotel.Infrastructure.Repositories;

public sealed class BookingRepository : IBookingRepository
{
    private readonly IDbConnectionFactory _connectionFactory;

    public BookingRepository(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyList<BookingRoomCardDto>> GetBookingRoomsAsync(
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT
                ro.Id,
                ro.Name,
                ro.Status,
                ro.FType,
                ro.Note,
                bi.Id AS OpenBillId,
                bi.Tour,
                bi.TypeRoomName,
                bi.DateInput,
                bi.MotoNumber
            FROM Rooms ro
            LEFT JOIN Bills bi ON bi.RoomId = ro.Id AND bi.Status = 0
            WHERE ro.IsCancel = 0
            ORDER BY ro.Name ASC;
            """;

        var rows = await connection.QueryAsync<BookingRoomRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return rows
            .Select(r => new BookingRoomCardDto
            {
                Id = (int)r.Id,
                Name = r.Name ?? string.Empty,
                Status = (int)r.Status,
                FType = r.FType == 2 ? 2 : 1,
                Note = r.Note,
                OpenBillId = r.OpenBillId.HasValue ? (int)r.OpenBillId.Value : null,
                Tour = r.Tour,
                TypeRoomName = r.TypeRoomName,
                DateInput = ParseDateTime(r.DateInput),
                MotoNumber = r.MotoNumber
            })
            .ToList();
    }

    public async Task<OpenRoomBillDto?> GetOpenBillByRoomIdAsync(
        int roomId,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string billSql = """
            SELECT
                bi.Id,
                bi.RoomId,
                ro.Name AS RoomName,
                ro.FType AS RoomFType,
                bi.Status,
                bi.TourId,
                bi.Tour,
                bi.TypeRoomId,
                bi.TypeRoomName,
                bi.DateInput,
                bi.MotoNumber,
                bi.Total,
                bi.PhuThu,
                bi.SaleOff,
                bi.Paymen,
                bi.PrePaymen,
                bi.HasPaymen,
                bi.Note
            FROM Bills bi
            JOIN Rooms ro ON bi.RoomId = ro.Id
            WHERE bi.RoomId = @RoomId AND bi.Status = 0
            ORDER BY bi.Id DESC
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<OpenBillRow>(
            new CommandDefinition(billSql, new { RoomId = roomId }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        const string detailSql = """
            SELECT ProductId, ProductName, UnitName, PriceOutput, Qty, Total, Note
            FROM BillDetails
            WHERE Active > 0 AND BillId = @BillId
            ORDER BY Id ASC;
            """;

        var detailRows = await connection.QueryAsync<DetailRow>(
            new CommandDefinition(detailSql, new { BillId = (int)row.Id }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return new OpenRoomBillDto
        {
            Id = (int)row.Id,
            RoomId = (int)row.RoomId,
            RoomName = row.RoomName ?? string.Empty,
            RoomFType = row.RoomFType == 2 ? 2 : 1,
            Status = (int)row.Status,
            TourId = row.TourId.HasValue ? (int)row.TourId.Value : 1,
            Tour = row.Tour ?? string.Empty,
            TypeRoomId = row.TypeRoomId.HasValue ? (int)row.TypeRoomId.Value : 1,
            TypeRoomName = row.TypeRoomName ?? string.Empty,
            DateInput = ParseDateTime(row.DateInput) ?? DateTime.Now,
            MotoNumber = row.MotoNumber,
            Total = Convert.ToDecimal(row.Total),
            PhuThu = Convert.ToDecimal(row.PhuThu),
            SaleOff = Convert.ToDecimal(row.SaleOff),
            Paymen = Convert.ToDecimal(row.Paymen),
            PrePaymen = Convert.ToDecimal(row.PrePaymen),
            HasPaymen = Convert.ToDecimal(row.HasPaymen),
            Note = row.Note,
            Details = detailRows
                .Select(d => new BookingBillDetailDraftDto
                {
                    ProductId = d.ProductId.HasValue ? (int)d.ProductId.Value : null,
                    ProductName = d.ProductName ?? string.Empty,
                    UnitName = d.UnitName,
                    PriceOutput = Convert.ToDecimal(d.PriceOutput),
                    Qty = Convert.ToDecimal(d.Qty),
                    Total = Convert.ToDecimal(d.Total),
                    Note = d.Note
                })
                .ToList()
        };
    }

    public async Task<IReadOnlyList<BookingProductOptionDto>> GetAvailableServiceProductsAsync(
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT Id, Name, PriceOutput, UnitName
            FROM Products
            WHERE IsCancel = 0 AND Id <> 1
            ORDER BY Name ASC;
            """;

        var rows = await connection.QueryAsync<ProductRow>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return rows
            .Select(p => new BookingProductOptionDto
            {
                Id = (int)p.Id,
                Name = p.Name ?? string.Empty,
                PriceOutput = Convert.ToDecimal(p.PriceOutput),
                UnitName = p.UnitName ?? string.Empty
            })
            .ToList();
    }

    public async Task<Product?> GetProductByIdAsync(int productId, CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = """
            SELECT Id, Name, PriceInput, PriceOutput, UnitId, UnitName, Note, IsCancel
            FROM Products
            WHERE Id = @Id
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<ProductRow>(
            new CommandDefinition(sql, new { Id = productId }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (row is null)
        {
            return null;
        }

        return new Product
        {
            Id = (int)row.Id,
            Name = row.Name ?? string.Empty,
            PriceInput = Convert.ToDecimal(row.PriceInput),
            PriceOutput = Convert.ToDecimal(row.PriceOutput),
            UnitId = row.UnitId.HasValue ? (int)row.UnitId.Value : 0,
            UnitName = row.UnitName ?? string.Empty,
            Note = row.Note,
            IsCancel = row.IsCancel != 0
        };
    }

    public async Task<int> AddBillAsync(
        Bill bill,
        IReadOnlyList<BillDetail> details,
        string roomName,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        using var transaction = connection.BeginTransaction();

        try
        {
            var dateInputStr = FormatDateTime(bill.DateInput ?? DateTime.Now);
            var createDateStr = FormatDateTime(bill.CreateDate == default ? DateTime.Now : bill.CreateDate);

            const string insertBillSql = """
                INSERT INTO Bills (
                    RoomId, MotoNumber, DateInput, Total, PhuThu, SaleOff,
                    Paymen, PrePaymen, HasPaymen, Note, TourId, Tour,
                    TypeRoomId, TypeRoomName, CreateDate, CreateBy, Status
                )
                VALUES (
                    @RoomId, @MotoNumber, @DateInput, @Total, @PhuThu, @SaleOff,
                    @Paymen, @PrePaymen, @HasPaymen, @Note, @TourId, @Tour,
                    @TypeRoomId, @TypeRoomName, @CreateDate, @CreateBy, 0
                );
                SELECT last_insert_rowid();
                """;

            var billId = (int)await connection.ExecuteScalarAsync<long>(
                new CommandDefinition(
                    insertBillSql,
                    new
                    {
                        bill.RoomId,
                        bill.MotoNumber,
                        DateInput = dateInputStr,
                        bill.Total,
                        bill.PhuThu,
                        bill.SaleOff,
                        bill.Paymen,
                        bill.PrePaymen,
                        bill.HasPaymen,
                        bill.Note,
                        bill.TourId,
                        bill.Tour,
                        bill.TypeRoomId,
                        bill.TypeRoomName,
                        CreateDate = createDateStr,
                        bill.CreateBy
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            const string insertDetailSql = """
                INSERT INTO BillDetails (
                    BillId, ProductId, ProductName, UnitName, PriceOutput, Qty, Total, Note, Active
                )
                VALUES (
                    @BillId, @ProductId, @ProductName, @UnitName, @PriceOutput, @Qty, @Total, @Note, 1
                );
                """;

            foreach (var d in details)
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        insertDetailSql,
                        new
                        {
                            BillId = billId,
                            d.ProductId,
                            d.ProductName,
                            d.UnitName,
                            d.PriceOutput,
                            d.Qty,
                            d.Total,
                            d.Note
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Rooms SET Status = 1 WHERE Id = @RoomId;",
                    new { bill.RoomId },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            const string insertNoteBookSql = """
                INSERT INTO NoteBooks (
                    BillId, MotoNumber, DateInput, RoomId, RoomName,
                    RoomTypeId, RoomTypeName, CreateDate, CreateBy
                )
                VALUES (
                    @BillId, @MotoNumber, @DateInput, @RoomId, @RoomName,
                    @RoomTypeId, @RoomTypeName, @CreateDate, @CreateBy
                );
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertNoteBookSql,
                    new
                    {
                        BillId = billId,
                        bill.MotoNumber,
                        DateInput = dateInputStr,
                        bill.RoomId,
                        RoomName = roomName,
                        RoomTypeId = bill.TypeRoomId,
                        RoomTypeName = bill.TypeRoomName,
                        CreateDate = createDateStr,
                        bill.CreateBy
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            transaction.Commit();
            return billId;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> UpdateBillAsync(
        Bill bill,
        IReadOnlyList<BillDetail> details,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        using var transaction = connection.BeginTransaction();

        try
        {
            var modifiedDateStr = FormatDateTime(bill.ModifiedDate ?? DateTime.Now);

            const string updateBillSql = """
                UPDATE Bills
                SET
                    MotoNumber = @MotoNumber,
                    Total = @Total,
                    PhuThu = @PhuThu,
                    SaleOff = @SaleOff,
                    Paymen = @Paymen,
                    PrePaymen = @PrePaymen,
                    HasPaymen = @HasPaymen,
                    Note = @Note,
                    TourId = @TourId,
                    Tour = @Tour,
                    TypeRoomId = @TypeRoomId,
                    TypeRoomName = @TypeRoomName,
                    ModifiedBy = @ModifiedBy,
                    ModifiedDate = @ModifiedDate
                WHERE Id = @Id AND Status = 0;
                """;

            var affected = await connection.ExecuteAsync(
                new CommandDefinition(
                    updateBillSql,
                    new
                    {
                        bill.Id,
                        bill.MotoNumber,
                        bill.Total,
                        bill.PhuThu,
                        bill.SaleOff,
                        bill.Paymen,
                        bill.PrePaymen,
                        bill.HasPaymen,
                        bill.Note,
                        bill.TourId,
                        bill.Tour,
                        bill.TypeRoomId,
                        bill.TypeRoomName,
                        bill.ModifiedBy,
                        ModifiedDate = modifiedDateStr
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE BillDetails SET Active = 0 WHERE BillId = @BillId;",
                    new { BillId = bill.Id },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            const string insertDetailSql = """
                INSERT INTO BillDetails (
                    BillId, ProductId, ProductName, UnitName, PriceOutput, Qty, Total, Note, Active
                )
                VALUES (
                    @BillId, @ProductId, @ProductName, @UnitName, @PriceOutput, @Qty, @Total, @Note, 1
                );
                """;

            foreach (var d in details)
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        insertDetailSql,
                        new
                        {
                            BillId = bill.Id,
                            d.ProductId,
                            d.ProductName,
                            d.UnitName,
                            d.PriceOutput,
                            d.Qty,
                            d.Total,
                            d.Note
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE NoteBooks SET MotoNumber = @MotoNumber, RoomTypeId = @TypeRoomId, RoomTypeName = @TypeRoomName, ModifiedDate = @ModifiedDate, ModifiedBy = @ModifiedBy WHERE BillId = @BillId;",
                    new
                    {
                        BillId = bill.Id,
                        bill.MotoNumber,
                        bill.TypeRoomId,
                        bill.TypeRoomName,
                        ModifiedDate = modifiedDateStr,
                        bill.ModifiedBy
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> CancelBillAsync(
        int billId,
        int roomId,
        string? note,
        string? modifiedBy,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        using var transaction = connection.BeginTransaction();

        try
        {
            var modifiedDateStr = FormatDateTime(DateTime.Now);

            var affected = await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Bills SET Status = 2, Note = @Note, ModifiedBy = @ModifiedBy, ModifiedDate = @ModifiedDate WHERE Id = @BillId AND Status = 0;",
                    new { BillId = billId, Note = note, ModifiedBy = modifiedBy, ModifiedDate = modifiedDateStr },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Rooms SET Status = 0 WHERE Id = @RoomId;",
                    new { RoomId = roomId },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> CompletePaymentAsync(
        Bill bill,
        IReadOnlyList<BillDetail> details,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        using var transaction = connection.BeginTransaction();

        try
        {
            var dateOutputStr = FormatDateTime(bill.DateOutput ?? DateTime.Now);

            const string updateBillSql = """
                UPDATE Bills
                SET
                    MotoNumber = @MotoNumber,
                    DateOutput = @DateOutput,
                    RealTime = @RealTime,
                    TotalTime = @TotalTime,
                    Total = @Total,
                    PhuThu = @PhuThu,
                    SaleOff = @SaleOff,
                    Paymen = @Paymen,
                    PrePaymen = @PrePaymen,
                    HasPaymen = @HasPaymen,
                    Note = @Note,
                    TourId = @TourId,
                    Tour = @Tour,
                    TypeRoomId = @TypeRoomId,
                    TypeRoomName = @TypeRoomName,
                    ModifiedBy = @ModifiedBy,
                    ModifiedDate = @ModifiedDate,
                    Status = 1
                WHERE Id = @Id AND Status = 0;
                """;

            var affected = await connection.ExecuteAsync(
                new CommandDefinition(
                    updateBillSql,
                    new
                    {
                        bill.Id,
                        bill.MotoNumber,
                        DateOutput = dateOutputStr,
                        bill.RealTime,
                        bill.TotalTime,
                        bill.Total,
                        bill.PhuThu,
                        bill.SaleOff,
                        bill.Paymen,
                        bill.PrePaymen,
                        bill.HasPaymen,
                        bill.Note,
                        bill.TourId,
                        bill.Tour,
                        bill.TypeRoomId,
                        bill.TypeRoomName,
                        bill.ModifiedBy,
                        ModifiedDate = dateOutputStr
                    },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            if (affected == 0)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "DELETE FROM BillDetails WHERE BillId = @BillId;",
                    new { BillId = bill.Id },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            const string insertDetailSql = """
                INSERT INTO BillDetails (
                    BillId, ProductId, ProductName, UnitName, PriceOutput, Qty, Total, Note, Active
                )
                VALUES (
                    @BillId, @ProductId, @ProductName, @UnitName, @PriceOutput, @Qty, @Total, @Note, 1
                );
                """;

            foreach (var d in details)
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        insertDetailSql,
                        new
                        {
                            BillId = bill.Id,
                            d.ProductId,
                            d.ProductName,
                            d.UnitName,
                            d.PriceOutput,
                            d.Qty,
                            d.Total,
                            d.Note
                        },
                        transaction: transaction,
                        cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Rooms SET Status = 0, Finish = 1 WHERE Id = @RoomId;",
                    new { bill.RoomId },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE NoteBooks SET DateOutput = @DateOutput, MotoNumber = @MotoNumber WHERE BillId = @BillId;",
                    new { BillId = bill.Id, DateOutput = dateOutputStr, bill.MotoNumber },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    public async Task<bool> ChangeRoomAsync(
        int fromRoomId,
        int toRoomId,
        string toRoomName,
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        using var transaction = connection.BeginTransaction();

        try
        {
            var openBillId = await connection.ExecuteScalarAsync<long?>(
                new CommandDefinition(
                    "SELECT Id FROM Bills WHERE RoomId = @FromRoomId AND Status = 0 ORDER BY Id DESC LIMIT 1;",
                    new { FromRoomId = fromRoomId },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            if (!openBillId.HasValue)
            {
                transaction.Rollback();
                return false;
            }

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Rooms SET Status = 0 WHERE Id = @FromRoomId;",
                    new { FromRoomId = fromRoomId },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Rooms SET Status = 1 WHERE Id = @ToRoomId;",
                    new { ToRoomId = toRoomId },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE Bills SET RoomId = @ToRoomId WHERE Id = @BillId;",
                    new { ToRoomId = toRoomId, BillId = openBillId.Value },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            await connection.ExecuteAsync(
                new CommandDefinition(
                    "UPDATE NoteBooks SET RoomId = @ToRoomId, RoomName = @ToRoomName WHERE BillId = @BillId;",
                    new { ToRoomId = toRoomId, ToRoomName = toRoomName, BillId = openBillId.Value },
                    transaction: transaction,
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            transaction.Commit();
            return true;
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }

    private static string FormatDateTime(DateTime value) =>
        value.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private static DateTime? ParseDateTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var parsed)
            ? parsed
            : null;
    }

    private sealed class BookingRoomRow
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public long Status { get; set; }
        public long FType { get; set; }
        public string? Note { get; set; }
        public long? OpenBillId { get; set; }
        public string? Tour { get; set; }
        public string? TypeRoomName { get; set; }
        public string? DateInput { get; set; }
        public string? MotoNumber { get; set; }
    }

    private sealed class OpenBillRow
    {
        public long Id { get; set; }
        public long RoomId { get; set; }
        public string? RoomName { get; set; }
        public long RoomFType { get; set; }
        public long Status { get; set; }
        public long? TourId { get; set; }
        public string? Tour { get; set; }
        public long? TypeRoomId { get; set; }
        public string? TypeRoomName { get; set; }
        public string? DateInput { get; set; }
        public string? MotoNumber { get; set; }
        public double Total { get; set; }
        public double PhuThu { get; set; }
        public double SaleOff { get; set; }
        public double Paymen { get; set; }
        public double PrePaymen { get; set; }
        public double HasPaymen { get; set; }
        public string? Note { get; set; }
    }

    private sealed class DetailRow
    {
        public long? ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? UnitName { get; set; }
        public double PriceOutput { get; set; }
        public double Qty { get; set; }
        public double Total { get; set; }
        public string? Note { get; set; }
    }

    private sealed class ProductRow
    {
        public long Id { get; set; }
        public string? Name { get; set; }
        public double PriceInput { get; set; }
        public double PriceOutput { get; set; }
        public long? UnitId { get; set; }
        public string? UnitName { get; set; }
        public string? Note { get; set; }
        public long IsCancel { get; set; }
    }
}
