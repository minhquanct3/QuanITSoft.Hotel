using System.Globalization;
using Dapper;
using QuanITSoft.Hotel.Application.Interfaces;
using QuanITSoft.Hotel.Infrastructure.Data;
using QuanITSoft.Licensing;

namespace QuanITSoft.Hotel.Desktop.Services;

public sealed class HotelLicenseService : ILicenseLimitProvider
{
    public const string ProductCode = "QITS_HOTEL";

    // Dán chuỗi PublicKeyXml thật được sinh từ QuanITSoft.CreateKeyGen cho sản phẩm QITS_HOTEL vào đây:
    public const string PublicKeyXml = "<RSAKeyValue><Modulus>2P2Iqsq4a3+EqDHYHgxMmUpR6fSxYulzUCLXuPif/3kbS5SMAZLUMThUg5Kp8+8P6rZVQOp2Hn5CqNXMNOC3mPGDPW/OnK8lm224PueoCwtVweakwGWOy0KNmpUryQeMAXgVtxIt//NWi5BAR/q4wCHrYUthUWQbj3MAYgAl6HlaWO+SX1nKHOmWpGUyPp/AcKXrpPgITHJ8Y2MaArPmGQlVRRx1OaPGyMeQ+C4klb77Catc18FPKFbGfo5AZ3VQIMu2/hp5tF6tzUsaRJeiDZpcS4CvlY5OpnlQUCvYNmFIe4Fqmn3b0lzS34EC+tETMmmK3TKEQDT63dZuX1CejQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

    private const string DateFormat = "yyyy-MM-dd HH:mm:ss";

    private readonly IDbConnectionFactory _connectionFactory;

    public static LicensePayload? CurrentLicense { get; private set; }

    public string CurrentEdition => CurrentLicense?.Edition ?? "Standard";

    public int MaxRooms => CurrentLicense?.GetFeatureInt("MaxRooms", 10) ?? 10;

    public bool IsProOrHigher =>
        string.Equals(CurrentEdition, "Pro", StringComparison.OrdinalIgnoreCase) ||
        string.Equals(CurrentEdition, "Enterprise", StringComparison.OrdinalIgnoreCase);

    public bool IsEnterprise =>
        string.Equals(CurrentEdition, "Enterprise", StringComparison.OrdinalIgnoreCase);

    public HotelLicenseService(IDbConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        _connectionFactory = connectionFactory;
    }

    public async Task<LicenseValidationResult> CheckCurrentLicenseAsync(
        CancellationToken cancellationToken = default)
    {
        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        const string selectSql = """
            SELECT LicenseKey, LastRunTime
            FROM AppLicenseMetadata
            WHERE Id = 1
            LIMIT 1;
            """;

        var row = await connection.QuerySingleOrDefaultAsync<LicenseMetadataRow>(
            new CommandDefinition(selectSql, cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        var lastKnownRunTime = ParseDateTime(row?.LastRunTime);

        var result = UniversalLicenseValidator.Validate(
            row?.LicenseKey,
            ProductCode,
            PublicKeyXml,
            lastKnownRunTime);

        if (result.IsValid && result.Payload is not null)
        {
            CurrentLicense = result.Payload;

            var now = DateTime.Now;
            if (!lastKnownRunTime.HasValue || now > lastKnownRunTime.Value)
            {
                const string updateSql = """
                    UPDATE AppLicenseMetadata
                    SET LastRunTime = @Now
                    WHERE Id = 1;
                    """;

                await connection.ExecuteAsync(
                    new CommandDefinition(
                        updateSql,
                        new { Now = now.ToString(DateFormat, CultureInfo.InvariantCulture) },
                        cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }
        }
        else
        {
            CurrentLicense = null;
        }

        return result;
    }

    public async Task<LicenseValidationResult> ActivateLicenseAsync(
        string inputKey,
        CancellationToken cancellationToken = default)
    {
        var trimmedKey = inputKey?.Trim() ?? string.Empty;

        var result = UniversalLicenseValidator.Validate(
            trimmedKey,
            ProductCode,
            PublicKeyXml);

        if (!result.IsValid || result.Payload is null)
        {
            return result;
        }

        using var connection = await _connectionFactory
            .CreateOpenConnectionAsync(cancellationToken)
            .ConfigureAwait(false);

        var nowStr = DateTime.Now.ToString(DateFormat, CultureInfo.InvariantCulture);

        const string updateSql = """
            INSERT INTO AppLicenseMetadata (Id, LicenseKey, LastRunTime)
            VALUES (1, @Key, @Now)
            ON CONFLICT(Id) DO UPDATE SET
                LicenseKey = excluded.LicenseKey,
                LastRunTime = excluded.LastRunTime;
            """;

        await connection.ExecuteAsync(
            new CommandDefinition(
                updateSql,
                new { Key = trimmedKey, Now = nowStr },
                cancellationToken: cancellationToken))
            .ConfigureAwait(false);

        CurrentLicense = result.Payload;
        return result;
    }

    private static DateTime? ParseDateTime(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateTime.TryParseExact(
            value.Trim(),
            DateFormat,
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out var exact))
        {
            return exact;
        }

        return DateTime.TryParse(
            value,
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeLocal,
            out var parsed)
            ? parsed
            : null;
    }

    private sealed class LicenseMetadataRow
    {
        public string? LicenseKey { get; set; }
        public string? LastRunTime { get; set; }
    }
}
