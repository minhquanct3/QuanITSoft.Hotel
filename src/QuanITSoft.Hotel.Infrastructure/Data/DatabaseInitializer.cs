using System.Data;
using Dapper;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Core.Enums;

namespace QuanITSoft.Hotel.Infrastructure.Data;

public sealed class DatabaseInitializer
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly IPasswordHasher _passwordHasher;

    public DatabaseInitializer(
        IDbConnectionFactory connectionFactory,
        IPasswordHasher passwordHasher)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(passwordHasher);

        _connectionFactory = connectionFactory;
        _passwordHasher = passwordHasher;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string pragmaSql = """
            PRAGMA journal_mode = WAL;
            PRAGMA foreign_keys = ON;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(pragmaSql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        const string createSchemaSql = """
            CREATE TABLE IF NOT EXISTS AppMetadata (
                Key TEXT PRIMARY KEY,
                Value TEXT NOT NULL,
                UpdatedAt TEXT NOT NULL
            );

            CREATE TABLE IF NOT EXISTS Users (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FullName TEXT NOT NULL DEFAULT '',
                Username TEXT NOT NULL UNIQUE COLLATE NOCASE,
                PasswordHash TEXT NOT NULL,
                Note TEXT NULL,
                Role INTEGER NOT NULL DEFAULT 2,
                Tel TEXT NULL,
                Address TEXT NULL,
                Born TEXT NULL,
                IsCancel INTEGER NOT NULL DEFAULT 0,
                CreateDate TEXT NOT NULL,
                CreateBy TEXT NULL,
                ModifiedDate TEXT NULL,
                ModifiedBy TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS RoomTypes (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                FirstTime REAL NOT NULL DEFAULT 0,
                NextHour REAL NOT NULL DEFAULT 0,
                FullDay REAL NOT NULL DEFAULT 0,
                FullDayDoi REAL NOT NULL DEFAULT 0,
                SurchargeHour REAL NOT NULL DEFAULT 0,
                SurchargeHourDoi REAL NOT NULL DEFAULT 0,
                RoundingTime INTEGER NOT NULL DEFAULT 15,
                Note TEXT NULL,
                IsCancel INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Rooms (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                AreaId INTEGER NOT NULL DEFAULT 1,
                Name TEXT NOT NULL,
                Note TEXT NULL,
                Status INTEGER NOT NULL DEFAULT 0,
                Finish INTEGER NOT NULL DEFAULT 0,
                IsCancel INTEGER NOT NULL DEFAULT 0,
                FType INTEGER NOT NULL DEFAULT 1,
                CreateDate TEXT NULL,
                CreateBy TEXT NULL,
                ModifiedDate TEXT NULL,
                ModifiedBy TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS Bills (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                RoomId INTEGER NOT NULL,
                MotoNumber TEXT NULL,
                DateInput TEXT NULL,
                DateOutput TEXT NULL,
                RealTime TEXT NULL,
                TotalTime INTEGER NULL,
                Total REAL NOT NULL DEFAULT 0,
                PhuThu REAL NOT NULL DEFAULT 0,
                SaleOff REAL NOT NULL DEFAULT 0,
                Paymen REAL NOT NULL DEFAULT 0,
                PrePaymen REAL NOT NULL DEFAULT 0,
                HasPaymen REAL NOT NULL DEFAULT 0,
                Note TEXT NULL,
                TourId INTEGER NULL,
                Tour TEXT NULL,
                TypeRoomId INTEGER NULL,
                TypeRoomName TEXT NULL,
                CreateDate TEXT NOT NULL,
                CreateBy TEXT NULL,
                ModifiedDate TEXT NULL,
                ModifiedBy TEXT NULL,
                Status INTEGER NOT NULL DEFAULT 0,
                FOREIGN KEY (RoomId) REFERENCES Rooms(Id)
            );

            CREATE TABLE IF NOT EXISTS BillDetails (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BillId INTEGER NOT NULL,
                ProductId INTEGER NULL,
                ProductName TEXT NULL,
                UnitName TEXT NULL,
                PriceInput REAL NOT NULL DEFAULT 0,
                PriceOutput REAL NOT NULL DEFAULT 0,
                Qty REAL NOT NULL DEFAULT 0,
                Total REAL NOT NULL DEFAULT 0,
                Note TEXT NULL,
                Active INTEGER NOT NULL DEFAULT 1,
                FOREIGN KEY (BillId) REFERENCES Bills(Id)
            );

            CREATE TABLE IF NOT EXISTS Units (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                IsCancel INTEGER NOT NULL DEFAULT 0
            );

            CREATE TABLE IF NOT EXISTS Products (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                Name TEXT NOT NULL,
                PriceInput REAL NOT NULL DEFAULT 0,
                PriceOutput REAL NOT NULL DEFAULT 0,
                UnitId INTEGER NULL,
                UnitName TEXT NULL,
                Note TEXT NULL,
                IsCancel INTEGER NOT NULL DEFAULT 0,
                CreateDate TEXT NULL,
                CreateBy TEXT NULL,
                ModifiedDate TEXT NULL,
                ModifiedBy TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS NoteBooks (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                BillId INTEGER NULL,
                CusName TEXT NULL,
                Sex TEXT NULL,
                Born TEXT NULL,
                Nationality TEXT NULL,
                CardNumber TEXT NULL,
                Address TEXT NULL,
                MotoNumber TEXT NULL,
                DateInput TEXT NULL,
                DateOutput TEXT NULL,
                RoomId INTEGER NULL,
                RoomName TEXT NULL,
                RoomTypeId INTEGER NULL,
                RoomTypeName TEXT NULL,
                Note TEXT NULL,
                CreateDate TEXT NOT NULL,
                CreateBy TEXT NULL,
                ModifiedDate TEXT NULL,
                ModifiedBy TEXT NULL,
                FOREIGN KEY (BillId) REFERENCES Bills(Id)
            );

            CREATE TABLE IF NOT EXISTS Costs (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DateInput TEXT NOT NULL,
                Content TEXT NOT NULL,
                Value REAL NOT NULL DEFAULT 0,
                Note TEXT NULL,
                TypeId INTEGER NOT NULL,
                TypeName TEXT NOT NULL,
                IsCancel INTEGER NOT NULL DEFAULT 0,
                CreateDate TEXT NOT NULL,
                CreateBy TEXT NULL,
                ModifiedDate TEXT NULL,
                ModifiedBy TEXT NULL
            );

            CREATE TABLE IF NOT EXISTS AppLicenseMetadata (
                Id INTEGER PRIMARY KEY CHECK (Id = 1),
                LicenseKey TEXT,
                LastRunTime TEXT
            );
            INSERT OR IGNORE INTO AppLicenseMetadata (Id, LicenseKey, LastRunTime) VALUES (1, '', '');

            CREATE INDEX IF NOT EXISTS IX_Rooms_IsCancel_Name ON Rooms(IsCancel, Name);
            CREATE INDEX IF NOT EXISTS IX_Costs_IsCancel_TypeId_DateInput ON Costs(IsCancel, TypeId, DateInput);
            CREATE INDEX IF NOT EXISTS IX_Products_IsCancel_Name ON Products(IsCancel, Name);
            CREATE INDEX IF NOT EXISTS IX_NoteBooks_BillId ON NoteBooks(BillId);
            CREATE INDEX IF NOT EXISTS IX_NoteBooks_DateInput ON NoteBooks(DateInput);
            CREATE INDEX IF NOT EXISTS IX_Bills_Status_DateInput ON Bills(Status, DateInput);
            CREATE INDEX IF NOT EXISTS IX_Bills_DateOutput ON Bills(DateOutput);
            CREATE INDEX IF NOT EXISTS IX_BillDetails_BillId_Active ON BillDetails(BillId, Active);
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(createSchemaSql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        await EnsureRoomColumnsAsync(connection, cancellationToken).ConfigureAwait(false);

        var now = DateTime.UtcNow.ToString("O");

        const string upsertMetadataSql = """
            INSERT INTO AppMetadata (Key, Value, UpdatedAt)
            VALUES (@Key, @Value, @UpdatedAt)
            ON CONFLICT(Key) DO UPDATE SET
                Value = excluded.Value,
                UpdatedAt = excluded.UpdatedAt;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(
                upsertMetadataSql,
                new { Key = "AppName", Value = "QuanITSoft Hotel", UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        await connection.ExecuteAsync(
            new CommandDefinition(
                upsertMetadataSql,
                new { Key = "SchemaVersion", Value = "8", UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        await SeedDefaultUsersAsync(connection, now, cancellationToken).ConfigureAwait(false);
        await SeedDefaultRoomTypesAsync(connection, now, cancellationToken).ConfigureAwait(false);
        await SeedDefaultRoomsAsync(connection, now, cancellationToken).ConfigureAwait(false);
        await SeedDefaultUnitsAndHourlyProductAsync(connection, now, cancellationToken).ConfigureAwait(false);
    }

    public async Task<string> GetSqliteVersionAsync(CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string sql = "SELECT sqlite_version();";

        var version = await connection.ExecuteScalarAsync<string>(
            new CommandDefinition(sql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        return version ?? string.Empty;
    }

    private static async Task EnsureRoomColumnsAsync(IDbConnection connection, CancellationToken cancellationToken)
    {
        var existingColumns = (await connection.QueryAsync<string>(
            new CommandDefinition("SELECT name FROM pragma_table_info('Rooms');", cancellationToken: cancellationToken))
            .ConfigureAwait(false))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var requiredColumns = new (string Name, string AlterSql)[]
        {
            ("AreaId", "ALTER TABLE Rooms ADD COLUMN AreaId INTEGER NOT NULL DEFAULT 1;"),
            ("CreateDate", "ALTER TABLE Rooms ADD COLUMN CreateDate TEXT NULL;"),
            ("CreateBy", "ALTER TABLE Rooms ADD COLUMN CreateBy TEXT NULL;"),
            ("ModifiedDate", "ALTER TABLE Rooms ADD COLUMN ModifiedDate TEXT NULL;"),
            ("ModifiedBy", "ALTER TABLE Rooms ADD COLUMN ModifiedBy TEXT NULL;")
        };

        foreach (var (name, alterSql) in requiredColumns)
        {
            if (!existingColumns.Contains(name))
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(alterSql, cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }
        }
    }

    private static async Task SeedDefaultRoomTypesAsync(
        IDbConnection connection,
        string now,
        CancellationToken cancellationToken)
    {
        const string markerKey = "SeedRoomTypesLeVanV1";
        var alreadySeeded = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                "SELECT COUNT(1) FROM AppMetadata WHERE Key = @Key;",
                new { Key = markerKey },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (alreadySeeded > 0)
        {
            return;
        }

        const string upsertRoomTypeSql = """
            INSERT INTO RoomTypes (
                Id,
                Name,
                FirstTime,
                NextHour,
                FullDay,
                FullDayDoi,
                SurchargeHour,
                SurchargeHourDoi,
                RoundingTime,
                Note,
                IsCancel
            )
            VALUES (
                @Id,
                @Name,
                @FirstTime,
                @NextHour,
                @FullDay,
                @FullDayDoi,
                @SurchargeHour,
                @SurchargeHourDoi,
                @RoundingTime,
                @Note,
                0
            )
            ON CONFLICT(Id) DO UPDATE SET
                Name = excluded.Name,
                FirstTime = excluded.FirstTime,
                NextHour = excluded.NextHour,
                FullDay = excluded.FullDay,
                FullDayDoi = excluded.FullDayDoi,
                SurchargeHour = excluded.SurchargeHour,
                SurchargeHourDoi = excluded.SurchargeHourDoi,
                RoundingTime = excluded.RoundingTime,
                Note = excluded.Note,
                IsCancel = excluded.IsCancel;
            """;

        var defaultRoomTypes = new[]
        {
            new
            {
                Id = 1,
                Name = "Phòng Lạnh",
                FirstTime = 80000m,
                NextHour = 20000m,
                FullDay = 120000m,
                FullDayDoi = 250000m,
                SurchargeHour = 20000m,
                SurchargeHourDoi = 25000m,
                RoundingTime = 31,
                Note = "Phòng máy lạnh"
            },
            new
            {
                Id = 2,
                Name = "Phòng Quạt",
                FirstTime = 80000m,
                NextHour = 10000m,
                FullDay = 110000m,
                FullDayDoi = 250000m,
                SurchargeHour = 20000m,
                SurchargeHourDoi = 25000m,
                RoundingTime = 31,
                Note = "Phòng quạt"
            }
        };

        foreach (var rt in defaultRoomTypes)
        {
            await connection.ExecuteAsync(
                new CommandDefinition(upsertRoomTypeSql, rt, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                "INSERT INTO AppMetadata (Key, Value, UpdatedAt) VALUES (@Key, '1', @UpdatedAt);",
                new { Key = markerKey, UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private static async Task SeedDefaultRoomsAsync(
        IDbConnection connection,
        string now,
        CancellationToken cancellationToken)
    {
        const string markerKey = "SeedRoomsLeVanV1";
        var alreadySeeded = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                "SELECT COUNT(1) FROM AppMetadata WHERE Key = @Key;",
                new { Key = markerKey },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (alreadySeeded > 0)
        {
            return;
        }

        var defaultRooms = new (string Name, int FType)[]
        {
            ("L1P1", 1),
            ("L1P2(đôi)", 2),
            ("L1P3", 1),
            ("L1P4", 1),
            ("L1P5", 1),
            ("L2P1", 1),
            ("L2P2(đôi)", 2),
            ("L2P3", 1),
            ("L2P4", 1),
            ("L2P5", 1),
            ("L3P1", 1),
            ("L3P2", 1),
            ("L3P3", 1),
            ("L3P4", 1),
            ("L3P5", 1),
            ("L1P6", 1),
            ("L1P7", 1),
            ("L2P6", 1),
            ("L2P7", 1),
            ("L4P1", 1),
            ("L4P2", 1),
            ("L4P3", 1),
            ("L4P4", 1),
            ("L4P5", 1)
        };

        const string existsSql = "SELECT COUNT(1) FROM Rooms WHERE Name = @Name COLLATE NOCASE AND IsCancel = 0;";
        const string insertSql = """
            INSERT INTO Rooms (
                AreaId,
                Name,
                Note,
                Status,
                Finish,
                IsCancel,
                FType,
                CreateDate,
                CreateBy
            )
            VALUES (
                1,
                @Name,
                '',
                0,
                1,
                0,
                @FType,
                @CreateDate,
                'system'
            );
            """;

        var createDateStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        foreach (var (name, fType) in defaultRooms)
        {
            var exists = await connection.ExecuteScalarAsync<long>(
                new CommandDefinition(existsSql, new { Name = name }, cancellationToken: cancellationToken))
                .ConfigureAwait(false);

            if (exists == 0)
            {
                await connection.ExecuteAsync(
                    new CommandDefinition(
                        insertSql,
                        new { Name = name, FType = fType, CreateDate = createDateStr },
                        cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                "INSERT INTO AppMetadata (Key, Value, UpdatedAt) VALUES (@Key, '1', @UpdatedAt);",
                new { Key = markerKey, UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private static async Task SeedDefaultUnitsAndHourlyProductAsync(
        IDbConnection connection,
        string now,
        CancellationToken cancellationToken)
    {
        var unitCount = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition("SELECT COUNT(1) FROM Units;", cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (unitCount == 0)
        {
            const string insertUnitsSql = """
                INSERT INTO Units (Id, Name, IsCancel)
                VALUES
                    (1, 'Giờ', 0),
                    (2, 'Chai', 0),
                    (3, 'Lon', 0),
                    (4, 'Gói', 0),
                    (5, 'Ly', 0);
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(insertUnitsSql, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }

        var hourlyProductExists = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition("SELECT COUNT(1) FROM Products WHERE Id = 1;", cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (hourlyProductExists == 0)
        {
            const string insertHourlyProductSql = """
                INSERT INTO Products (
                    Id, Name, PriceInput, PriceOutput, UnitId, UnitName, Note, IsCancel, CreateDate, CreateBy
                )
                VALUES (
                    1, 'Tiền giờ', 0, 0, 1, 'Giờ', 'Dịch vụ tính tiền phòng mặc định', 0, @CreateDate, 'system'
                );
                """;

            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertHourlyProductSql,
                    new { CreateDate = now },
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }

        // Bổ sung đơn vị "Phụ" nếu chưa có
        var phuUnitExists = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition("SELECT COUNT(1) FROM Units WHERE Name = 'Phụ' COLLATE NOCASE;", cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (phuUnitExists == 0)
        {
            await connection.ExecuteAsync(
                new CommandDefinition("INSERT INTO Units (Name, IsCancel) VALUES ('Phụ', 0);", cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }

        const string markerKey = "SeedProductsLeVanV1";
        var alreadySeededProducts = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(
                "SELECT COUNT(1) FROM AppMetadata WHERE Key = @Key;",
                new { Key = markerKey },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (alreadySeededProducts > 0)
        {
            return;
        }

        var unitIdByName = (await connection.QueryAsync<(long Id, string Name)>(
            new CommandDefinition("SELECT Id, Name FROM Units WHERE IsCancel = 0;", cancellationToken: cancellationToken))
            .ConfigureAwait(false))
            .ToDictionary(u => u.Name, u => (int)u.Id, StringComparer.OrdinalIgnoreCase);

        var defaultProducts = new (string Name, decimal PriceInput, decimal PriceOutput, string UnitName)[]
        {
            ("SỮA NUTRI", 10_000m, 15_000m, "Lon"),
            ("BÒ HÚC", 10_000m, 15_000m, "Lon"),
            ("Phụ thu", 8_000m, 70_000m, "Lon"),
            ("Trà sữa", 18_000m, 25_000m, "Chai"),
            ("TRÀ XANH O ĐỘ", 8_000m, 15_000m, "Chai"),
            ("STING", 7_500m, 15_000m, "Lon"),
            ("NƯỚC SUỐI", 3_000m, 5_000m, "Lon"),
            ("COCA", 8_000m, 15_000m, "Chai"),
            ("Ô LONG", 8_000m, 15_000m, "Chai"),
            ("PHỤ THU", 0m, 130_000m, "Phụ"),
            ("Phụ thu", 0m, 100_000m, "Chai"),
            ("DR THANH", 10_000m, 15_000m, "Chai"),
            ("BIA", 15_000m, 20_000m, "Lon")
        };

        const string insertProductSql = """
            INSERT INTO Products (
                Name, PriceInput, PriceOutput, UnitId, UnitName, Note, IsCancel, CreateDate, CreateBy
            )
            VALUES (
                @Name, @PriceInput, @PriceOutput, @UnitId, @UnitName, NULL, 0, @CreateDate, 'system'
            );
            """;

        var createDateStr = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");

        foreach (var (name, priceInput, priceOutput, unitName) in defaultProducts)
        {
            var unitId = unitIdByName.TryGetValue(unitName, out var foundId) ? foundId : 2;
            await connection.ExecuteAsync(
                new CommandDefinition(
                    insertProductSql,
                    new
                    {
                        Name = name,
                        PriceInput = priceInput,
                        PriceOutput = priceOutput,
                        UnitId = unitId,
                        UnitName = unitName,
                        CreateDate = createDateStr
                    },
                    cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }

        await connection.ExecuteAsync(
            new CommandDefinition(
                "INSERT INTO AppMetadata (Key, Value, UpdatedAt) VALUES (@Key, '1', @UpdatedAt);",
                new { Key = markerKey, UpdatedAt = now },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task SeedDefaultUsersAsync(
        IDbConnection connection,
        string now,
        CancellationToken cancellationToken)
    {
        await SeedUserIfNotExistsAsync(
            connection,
            username: "admin",
            plainPassword: "123456",
            fullName: "Quản trị viên",
            role: UserRole.Admin,
            note: "Tài khoản quản trị toàn quyền",
            createdAt: now,
            cancellationToken: cancellationToken).ConfigureAwait(false);

        await SeedUserIfNotExistsAsync(
            connection,
            username: "levan",
            plainPassword: "123456",
            fullName: "Lê Văn",
            role: UserRole.Receptionist,
            note: "Tài khoản nhân viên lễ tân",
            createdAt: now,
            cancellationToken: cancellationToken).ConfigureAwait(false);
    }

    private async Task SeedUserIfNotExistsAsync(
        IDbConnection connection,
        string username,
        string plainPassword,
        string fullName,
        UserRole role,
        string note,
        string createdAt,
        CancellationToken cancellationToken)
    {
        const string existsSql = "SELECT COUNT(1) FROM Users WHERE Username = @Username;";
        var exists = await connection.ExecuteScalarAsync<long>(
            new CommandDefinition(existsSql, new { Username = username }, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        if (exists > 0)
        {
            return;
        }

        const string insertSql = """
            INSERT INTO Users (
                FullName,
                Username,
                PasswordHash,
                Note,
                Role,
                Tel,
                Address,
                Born,
                IsCancel,
                CreateDate,
                CreateBy
            )
            VALUES (
                @FullName,
                @Username,
                @PasswordHash,
                @Note,
                @Role,
                NULL,
                NULL,
                NULL,
                0,
                @CreateDate,
                @CreateBy
            );
            """;

        var passwordHash = _passwordHasher.HashPassword(plainPassword);

        await connection.ExecuteAsync(
            new CommandDefinition(
                insertSql,
                new
                {
                    FullName = fullName,
                    Username = username,
                    PasswordHash = passwordHash,
                    Note = note,
                    Role = (int)role,
                    CreateDate = createdAt,
                    CreateBy = "system"
                },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }
}
