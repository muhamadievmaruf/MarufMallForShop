using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace MarufMallForShop.Repositories
{
    public class OtpRepository
    {
        private readonly IDbConnectionFactory _db;
        public OtpRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<int> CreateOtpAsync(OtpModels model, CancellationToken token = default)
        {
                using var conn = await _db.CreateConnectionAsync(token);

                const string sql = @"INSERT INTO [Otp] (PhoneNumber, Code, ExpiresAt, Status)
                                    VALUES (@PhoneNumber, @Code, @ExpiresAt, @Status);

                                    SELECT CAST(SCOPE_IDENTITY() as int);
                ";
            
                return await conn.QueryFirstOrDefaultAsync<int>(
                     new CommandDefinition(sql, model, cancellationToken: token)
                );
        }
        public async Task<OtpModels?> GetLastOtp(string phone, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"SELECT TOP 1 *
                                FROM Otp
                                WHERE PhoneNumber = @PhoneNumber
                                ORDER BY CreatedAt DESC";

            return await conn.QueryFirstOrDefaultAsync<OtpModels>(
                new CommandDefinition(sql, new { PhoneNumber = phone }, cancellationToken: token)
            );
        }
        public async Task<bool> UpdateStatus(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE [Otp]
                                SET [Status] = 1
                                WHERE [Id] = @Id AND Status = 0;
        
                                SELECT @@ROWCOUNT;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new { Id = id});

            return rowsAffected > 0;
        }
        public async Task<bool> BlockOtp(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE [Otp]
                                SET [Status] = -1
                                WHERE [Id] = @Id;
                                SELECT @@ROWCOUNT;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new {Id = id});

            return rowsAffected > 0;
        }
        public async Task<bool> UpdateAttempts(int id,int attemptCount, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE [Otp]
                                SET [AttemptCount] = @attemptCount
                                WHERE [Id] = @Id;
                                SELECT @@ROWCOUNT;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new { Id = id, AttemptCount = attemptCount });

            return rowsAffected > 0;
        }
    }
}
