using Dapper;
using MarufMallForShop.Dtos;
using MarufMallForShop.Dtos.ClientsDtos;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;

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

            const string sql = @"INSERT INTO public.user_shop
                                   (
                                        login, password_hash, phone_number, is_active, role
                                    )
                              VALUES
                                   (
                                        @Login, @PasswordHash, @PhoneNumber, false, 1
                                   )
                                    RETURNING id;

            ";
            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
        public async Task<int> CreateClientAsync(UserModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"INSERT INTO public.user_shop
                                   (
                                       phone_number, is_active, role
                                    )
                              VALUES
                                   (
                                        @PhoneNumber, false, 2
                                   )
                                    RETURNING id;

            ";
            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
        public async Task<bool> GetUserByLogin(string login, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string query = "SELECT COUNT(1) FROM public.user_shop WHERE login = @Login";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(query, new { Login = login }, cancellationToken: token)) > 0;
        }
        public async Task<bool> GetUserByPhoneNumber(string phoneNumber, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string query = "SELECT COUNT(1) FROM public.user_shop WHERE (phone_number = @PhoneNumber)";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(query, new { PhoneNumber = phoneNumber }, cancellationToken: token)) > 0;
        }
        public async Task<bool> ChangeIsActive(string phoneNumber)
        {
            using var conn = await _db.CreateConnectionAsync();
            const string sql = @"UPDATE public.user_shop
                                SET is_active = true
                                WHERE phone_number = @PhoneNumber;

                                SELECT COUNT(*) FROM public.user_shop WHERE phone_number = @PhoneNumber;";
            var rowsAffected = await conn.ExecuteScalarAsync<int>(sql, new { PhoneNumber = phoneNumber });

            return rowsAffected > 0;
        }
        public async Task<UserModel> CheckForLoginAndPassword(string login, string password, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string sql = @"SELECT * FROM public.user_shop WHERE (login = @Login AND password_hash = @Password    
                                AND is_active = true);";

           return await conn.QueryFirstOrDefaultAsync<UserModel>(sql, new { Login = login, Password = password });
        }
        public async Task<bool> CheckForPassword(string login, string password, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync();

            const string sql = @"SELECT COUNT(1) FROM public.user_shop WHERE (login = @Login AND password_hash = @Password);";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { Login =login, Password = password }, cancellationToken: token)) > 0;


        }
        public async Task<bool> UpdatePasswordAsync(UpdateUserShopPasswordDto dto, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"UPDATE user_shop
                SET password_hash = @Password
                WHERE phone_number = @PhoneNumber";
            var rows = await conn.ExecuteAsync(
                new CommandDefinition(sql, new { Password = dto.Password, PhoneNumber = dto.PhoneNumber }, cancellationToken: token));
            return rows > 0;
        }
        //public async Task<bool> UpdateClientAsync(int id, UpdateClientDto model, CancellationToken token = default)
        //{
        //    using var conn = await _db.CreateConnectionAsync(token);
        //    var setClauses = new List<string>();
        //    var parameters = new DynamicParameters();
        //    parameters.Add("Id", id);

        //    if (!string.IsNullOrWhiteSpace(model.Name))
        //    {
        //        setClauses.Add("name = @Name");
        //        parameters.Add("Name", model.Name);
        //    }

        //    if (!string.IsNullOrWhiteSpace(model.ImgUrl))
        //    {
        //        setClauses.Add("img_url = @ImgUrl");
        //        parameters.Add("ImgUrl", model.ImgUrl);
        //    }

        //    if (!setClauses.Any())
        //    {
        //        return false;
        //    }

        //    var sql = $"UPDATE user_shop SET {string.Join(", ", setClauses)} WHERE id = @Id";
        //    var affectedRows = await conn.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: token));
        //    return affectedRows > 0;
        //}
    }
}
