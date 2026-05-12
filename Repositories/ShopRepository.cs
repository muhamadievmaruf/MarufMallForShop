using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;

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

            const string sql = @"INSERT INTO [dbo].[shops]
                                   (
                                        [Login], [Password], [Name], [IsActive], [UserId], [Description], [Address], [PhotoUrl]
                                    )
                              VALUES
                                   (
                                        @Login, @Password, @Name, 1, @UserId, @Description, @Address, @PhotoUrl
                                   );
                                    SELECT CAST(SCOPE_IDENTITY() as int);

            ";

            var userId = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, model, cancellationToken: token));

            return userId;
        }
        public async Task<bool> GetByLogin(string login, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = "SELECT COUNT(1) FROM [shops] WHERE ( [Login] = @Login AND IsActive = 1);";

            return await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { Login = login }, cancellationToken: token)) > 0;

        }
        public async Task<ShopsModel?> GetByLoginAsync(string login, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM [shops] WHERE [Login] = @Login";
            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
                new CommandDefinition(sql, new { Login = login }, cancellationToken: token));
        }
        public async Task<ShopsModel?> GetById(int clientId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = "SELECT * FROM [shops] WHERE [UserId] = @ClientId";

            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
            new CommandDefinition(sql, new { ClientId = clientId }, cancellationToken: token));
        }
        public async Task<bool> UpdateShopAsync(ShopsModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            var setClauses = new List<string>();
            var parameters = new DynamicParameters();
            parameters.Add("Id", model.Id);

            if (!string.IsNullOrWhiteSpace(model.Name))
            {
                setClauses.Add("[Name] = @Name");
                parameters.Add("Name", model.Name);
            }
            if (!string.IsNullOrWhiteSpace(model.Description))
            {
                setClauses.Add("[Description] = @Description");
                parameters.Add("Description", model.Description);
            }
            if (!string.IsNullOrWhiteSpace(model.Address))
            {
                setClauses.Add("[Address] = @Address");
                parameters.Add("Address", model.Address);
            }
            if (!string.IsNullOrWhiteSpace(model.PhotoUrl))
            {
                setClauses.Add("[PhotoUrl] = @PhotoUrl");
                parameters.Add("PhotoUrl", model.PhotoUrl);
            }

            if (!setClauses.Any())
            {
                return false;
            }

            var sql = $"UPDATE [dbo].[shops] SET {string.Join(", ", setClauses)} WHERE [Id] = @Id";
            var affectedRows = await conn.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: token));
            return affectedRows > 0;
        }
    }
}
