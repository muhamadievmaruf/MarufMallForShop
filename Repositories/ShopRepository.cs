using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using System.Net;
using System.Xml.Linq;

namespace MarufMallForShop.Repositories
{
    public class ShopRepository
    {
        private readonly IDbConnectionFactory _db;
        public ShopRepository(IDbConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> CreateShopAsync(ShopsModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"INSERT INTO shops
                                    (login, password, name, is_active, user_id, description, address, photo_url, latitude, longitude, phone_number, city, working_hours)
                                VALUES
                                    (@Login, @Password, @Name, false, @UserId, @Description, @Address, @PhotoUrl, @Latitude, @Longitude, @PhoneNumber, @City, @WorkingHours::jsonb)
                                RETURNING id;
            ";

            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
        public async Task<bool> GetByLogin(string login, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = "SELECT COUNT(1) FROM shops WHERE ( login = @Login AND is_active = true);";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { Login = login }, cancellationToken: token)) > 0;

        }
        public async Task<ShopsModel?> GetByLoginAsync(string login, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM shops WHERE login = @Login";
            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
                new CommandDefinition(sql, new { Login = login }, cancellationToken: token));
        }
        public async Task<ShopsModel?> GetById(int clientId, int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"SELECT 
                        id AS Id,
                        name AS Name,
                        description AS Description,
                        address AS Address,
                        photo_url AS PhotoUrl,
                        user_id AS UserId,
                        latitude AS Latitude,
                        longitude AS Longitude,
                        phone_number AS PhoneNumber,
                        city AS City,
                        working_hours AS WorkingHours
                        FROM shops WHERE user_id = @ClientId OR id = @Id";

            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
            new CommandDefinition(sql, new { ClientId = clientId, Id = id }, cancellationToken: token));
        }
        public async Task<bool> UpdateShopAsync(ShopsModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            var setClauses = new List<string>();
            var parameters = new DynamicParameters();
            parameters.Add("id", model.Id);

            if (!string.IsNullOrWhiteSpace(model.Name))
            {
                setClauses.Add("name = @Name");
                parameters.Add("Name", model.Name);
            }
            if (!string.IsNullOrWhiteSpace(model.Description))
            {
                setClauses.Add("description = @Description");
                parameters.Add("Description", model.Description);
            }
            if (!string.IsNullOrWhiteSpace(model.Address))
            {
                setClauses.Add("address = @Address");
                parameters.Add("Address", model.Address);
            }
            if (!string.IsNullOrWhiteSpace(model.PhotoUrl))
            {
                setClauses.Add("photo_url = @PhotoUrl");
                parameters.Add("PhotoUrl", model.PhotoUrl);
            }
            Console.WriteLine(model.Latitude);
            Console.WriteLine(model.Longitude);
            if (model.Latitude.HasValue)
            {
                setClauses.Add("latitude = @Latitude");
                parameters.Add("Latitude", (double)model.Latitude);
            }
            if (model.Longitude.HasValue)
            {
                setClauses.Add("longitude = @Longitude");
                parameters.Add("Longitude", (double)model.Longitude);
            }
            if (!string.IsNullOrWhiteSpace(model.PhoneNumber))
            {
                setClauses.Add("phone_number = @PhoneNumber");
                parameters.Add("PhoneNumber", model.PhoneNumber);
            }
            if (!string.IsNullOrWhiteSpace(model.City))
            {
                setClauses.Add("city = @City");
                parameters.Add("City", model.City);
            }
            if (!string.IsNullOrWhiteSpace(model.WorkingHours))
            {
                setClauses.Add("working_hours = @WorkingHours::jsonb");
                parameters.Add("WorkingHours", model.WorkingHours);
            }

            if (!setClauses.Any())
            {
                return false;
            }

            var sql = $"UPDATE shops SET {string.Join(", ", setClauses)} WHERE id = @Id";
            var affectedRows = await conn.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: token));
            return affectedRows > 0;
        }
        public async Task<ShopsModel?> GetByIdOnly(int shopId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT 
                id AS Id,
                name AS Name,
                description AS Description,
                address AS Address,
                photo_url AS PhotoUrl,
                user_id AS UserId,
                latitude AS Latitude,
                longitude AS Longitude,
                phone_number AS PhoneNumber,
                city AS City,
                working_hours AS WorkingHours
                FROM shops WHERE id = @ShopId";
            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
                new CommandDefinition(sql, new { ShopId = shopId }, cancellationToken: token));
        }
        public async Task<ShopsModel?> GetByOwnerId(int clientId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT id AS Id, name AS Name, description AS Description,
                address AS Address, photo_url AS PhotoUrl, user_id AS UserId, latitude AS Latitude, longitude AS Longitude,
                phone_number AS PhoneNumber, city AS City, working_hours AS WorkingHours
                FROM shops WHERE user_id = @ClientId";
            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
                new CommandDefinition(sql, new { ClientId = clientId }, cancellationToken: token));
        }
        public async Task<bool> CheckUserId(int userId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT COUNT(*) FROM shops WHERE user_id = @UserId;";
            var count = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { UserId = userId }, cancellationToken: token));
            return count > 0;
        }
    }
}
