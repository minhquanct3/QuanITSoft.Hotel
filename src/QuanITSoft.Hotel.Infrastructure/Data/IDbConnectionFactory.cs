using System.Data;

namespace QuanITSoft.Hotel.Infrastructure.Data;

public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();

    Task<IDbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
}
