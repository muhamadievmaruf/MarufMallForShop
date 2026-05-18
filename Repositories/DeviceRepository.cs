using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using System.Security.Policy;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MarufMallForShop.Repositories
{
    public class DeviceRepository
    {
        private readonly IDbConnectionFactory _db;

        public DeviceRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<int> CreateDeviceAsync(DeviceModel model,string phoneNumber, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"INSERT INTO public.device (device_id, hash_id, client_id)
                                SELECT @DeviceId, @HashId, Id
                                FROM user_shop
                                WHERE phone_number = @PhoneNumber
                                LIMIT 1
                                RETURNING id;
            ";
            var parameters = new
            {
                model.DeviceId,
                model.HashId,
                PhoneNumber = phoneNumber
            };
            return await conn.QuerySingleAsync<int>(
            new CommandDefinition(sql, parameters, cancellationToken: token)
        );

        }
        public async Task<int> GetByHashId(string hashId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = "SELECT client_id FROM public.device WHERE hash_id = @HashId";
            return await conn.ExecuteScalarAsync<int?>(new CommandDefinition(sql, new { HashId = hashId }, cancellationToken: token)) ?? 0;
        }
        public async Task<DeviceModel?> GetByAlltHashId( string hashId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string sql = @"SELECT
                                 id AS Id,
                                 device_id AS DeviceId,
                                 hash_id AS HashId,
                                 created_date AS CreatedDate,
                                 client_id AS ClientId,
                                 token AS Token
                                 FROM public.device WHERE hash_id =@HashId";

            return await conn.QueryFirstOrDefaultAsync<DeviceModel>(
                new CommandDefinition(sql, new { HashId = hashId }, cancellationToken: token));
        }
        public async Task<UserModel?> CheckClientAsync(string deviceId, string hash)
        {
            using var conn = await _db.CreateConnectionAsync();
            const string query = @"SELECT 
                                        c.id AS id, 
                                        c.phone_number AS phone_number
                                    FROM public.device AS d
                                    JOIN public.user_shop AS c ON c.id = d.client_id
                                    WHERE 
                                        c.is_active = true
                                        AND d.device_id = @DeviceId
                                        AND d.hash_id = @Hash";

            return await conn.QueryFirstOrDefaultAsync<UserModel>(query, new { DeviceId = deviceId, Hash = hash });
        }
        public async Task<DeviceModel?> GetById(int clientId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();
            const string sql = @"SELECT 
                                    device_id AS DeviceId,
                                    hash_id AS HashId,
                                    id AS Id
                                 FROM public.device WHERE client_id =@ClientId";

            return await conn.QueryFirstOrDefaultAsync<DeviceModel>(
               new CommandDefinition(sql, new { ClientId = clientId }, cancellationToken: token));
        }
    } 
}
