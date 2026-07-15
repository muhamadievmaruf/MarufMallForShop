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
        public async Task DeleteByDeviceIdAsync(int deviceId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"DELETE FROM shop_sessions WHERE device_id = @DeviceId";
            await conn.ExecuteAsync(new CommandDefinition(sql, new { DeviceId = deviceId }, cancellationToken: token));
        }
        public async Task<int> CreateShopSessionAsync(ShopSessionModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO shop_sessions
                           (
                                shop_id, device_id, hash_id, device, expires_at, last_active_at, is_active
                            )
                      VALUES
                           (
                               @ShopId, @DeviceId, @HashId, @Device, @ExpiresAt, now(), true
                           )
                            RETURNING id;";
            var id = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));
            return id;
        }
        public async Task<ShopSessionModel?> GetId(int deviceId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT shop_id AS ShopId 
                          FROM shop_sessions 
                          WHERE device_id = @DeviceId
                            AND is_active = true
                            AND (expires_at IS NULL OR expires_at > now())";
            return await conn.QueryFirstOrDefaultAsync<ShopSessionModel>(
               new CommandDefinition(sql, new { DeviceId = deviceId }, cancellationToken: token));
        }
        public async Task<bool> CheckShopSessionAsync(int deviceId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT COUNT(*) FROM shop_sessions WHERE device_id = @DeviceId";
            var count = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { DeviceId = deviceId }, cancellationToken: token));
            return count > 0;
        }
    }
}
