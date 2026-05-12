using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;

namespace MarufMallForShop.Repositories
{
    public class ShopSessionRepository
    {

        private readonly IDbConnectionFactory _db;
        public ShopSessionRepository(IDbConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> CreateShopSessionAsync(ShopSessionModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"INSERT INTO [dbo].[ShopSessions]
                                   (
                                        [ShopId], [DeviceId], [HashId]
                                    )
                              VALUES
                                   (
                                       @ShopId, @DeviceId, @HashId
                                   );
                                    SELECT CAST(SCOPE_IDENTITY() as int);";

            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
    }
}
