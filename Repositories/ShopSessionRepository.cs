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

            const string sql = @"INSERT INTO shop_sessions
                                   (
                                        shop_id, device_id, hash_id
                                    )
                              VALUES
                                   (
                                       @ShopId, @DeviceId, @HashId
                                   )
                                    RETURNING id;";

            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
    }
}
