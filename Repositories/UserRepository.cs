using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using Dapper;

namespace MarufMallForShop.Repositories
{
    public class UserRepository
    {
        private readonly IDbConnectionFactory _db;
        public UserRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<int> CreateUserAsync(UserModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"INSERT INTO [dbo].[UserShop]
                                   (
                                        [Login], [PasswordHash], [PhoneNumber], [IsActive], [Role]
                                    )
                              VALUES
                                   (
                                        @Login, @PasswordHash, @PhoneNumber, 0, 1
                                   );
                                    SELECT CAST(SCOPE_IDENTITY() as int);

            ";
            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
        public async Task<bool> GetUserByLogin(string login, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string query = "SELECT COUNT(1) FROM [UserShop] WHERE [Login] = @Login";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(query, new { Login = login }, cancellationToken: token)) > 0;
        }
        public async Task<bool> GetUserByPhoneNumber(string phoneNumber, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string query = "SELECT COUNT(1) FROM [UserShop] WHERE ([PhoneNumber] = @PhoneNumber)";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(query, new { PhoneNumber = phoneNumber }, cancellationToken: token)) > 0;
        }
        public async Task<bool> ChangeIsActive(string phoneNumber)
        {
            using var conn = await _db.CreateConnectionAsync();
            const string sql = @"UPDATE [UserShop]
                                SET [IsActive] = 1
                                WHERE [PhoneNumber] = @PhoneNumber;
        
                                SELECT @@ROWCOUNT;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new { PhoneNumber = phoneNumber });

            return rowsAffected > 0;
        }
        public async Task<UserModel> CheckForLoginAndPassword(string login, string password, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string sql = @"SELECT * FROM [UserShop] WHERE ([Login] = @Login AND [PasswordHash] = @Password    
                                AND IsActive = 1);";

           return await conn.QueryFirstOrDefaultAsync<UserModel>(sql, new { Login = login, Password = password });
        }
        public async Task<bool> CheckForPassword(string login, string password, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string sql = @"SELECT COUNT(1) FROM [UserShop] WHERE ([Login] = @Login AND [PasswordHash] = @Password);";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { Login =login, Password = password }, cancellationToken: token)) > 0;


        }
    }
}
