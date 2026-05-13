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

                const string sql = @"INSERT INTO otp (phone_number, code, expires_at, status)
                                        VALUES (@PhoneNumber, @Code, @ExpiresAt, @Status)
                                        RETURNING id;
                ";
            
                return await conn.QueryFirstOrDefaultAsync<int>(
                     new CommandDefinition(sql, model, cancellationToken: token)
                );
        }
        public async Task<OtpModels?> GetLastOtp(string phone, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);


            const string sql = @"SELECT
                                    id,
                                    phone_number AS PhoneNumber,
                                    code,
                                    created_at AS CreatedAt,
                                    expires_at AS ExpiresAt,
                                    status,
                                    attempt_count AS AttemptCount
                                FROM otp
                                WHERE phone_number = @PhoneNumber
                                ORDER BY created_at DESC
                                LIMIT 1";


            return await conn.QueryFirstOrDefaultAsync<OtpModels>(
                new CommandDefinition(sql, new { PhoneNumber = phone }, cancellationToken: token)
            );
        }
        public async Task<bool> UpdateStatus(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE otp
                                SET status = 1
                                WHERE id = @Id AND status = 0;

                                SELECT COUNT(*) FROM otp WHERE id = @Id;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new { Id = id});

            return rowsAffected > 0;
        }
        public async Task<bool> BlockOtp(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE otp
                    SET status = 1
                    WHERE id = @Id AND status = 0;
                    
                    SELECT COUNT(*) FROM otp WHERE id = @Id;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new {Id = id});

            return rowsAffected > 0;
        }
        public async Task<bool> UpdateAttempts(int id,int attemptCount, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE otp
                    SET attempt_count = @AttemptCount
                    WHERE id = @Id;
                    
                    SELECT COUNT(*) FROM otp WHERE id = @Id;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new { Id = id, AttemptCount = attemptCount });

            return rowsAffected > 0;
        }
    }
}
