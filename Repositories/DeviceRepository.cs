using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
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

            const string sql = @"INSERT INTO [Device] (DeviceId, HashId, ClientId)
                                SELECT TOP 1 @DeviceId, @HashId, Id
                                FROM [UserShop]
                                WHERE PhoneNumber = @PhoneNumber;

                                SELECT SCOPE_IDENTITY();
            ";
            var parameters = new
            {
                model.DeviceId,
                model.HashId,
                PhoneNumber = phoneNumber
            };
            return await conn.QueryFirstOrDefaultAsync<int>(
            new CommandDefinition(sql, parameters, cancellationToken: token)
        );

        }
        public async Task<int> GetByHashId(string hashId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = "SELECT ClientId FROM [Device] WHERE [HashId] = @HashId";
            return await conn.ExecuteScalarAsync<int?>(new CommandDefinition(sql, new { HashId = hashId }, cancellationToken: token)) ?? 0;
        }
        public async Task<DeviceModel?> GetByAlltHashId( string hashId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string sql = "SELECT * FROM [Device] WHERE [HashId] =@HashId";

            return await conn.QueryFirstOrDefaultAsync<DeviceModel>(
                new CommandDefinition(sql, new { HashId = hashId }, cancellationToken: token));
        }
        public async Task<UserModel?> CheckClientAsync(string deviceId, string hash)
        {
            using var conn = await _db.CreateConnectionAsync();
            const string query = @"SELECT 
                                        c.Id AS Id, 
                                        c.PhoneNumber AS PhoneNumber
                                    FROM Device AS d
                                    JOIN UserShop AS c ON c.Id = d.ClientId
                                    WHERE 
                                        c.IsActive = 1
                                        AND d.DeviceId = @DeviceId
                                        AND d.HashId = @Hash";

            return await conn.QueryFirstOrDefaultAsync<UserModel>(query, new { DeviceId = deviceId, Hash = hash });
        }
    } 
}
