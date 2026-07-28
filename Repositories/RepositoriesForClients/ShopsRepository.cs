using Dapper;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using MarufMallForShop.Models.ModelsForClients.Request;
using System.Data;

namespace MarufMallForShop.Repositories.RepositoriesForClients
{
    public class ShopsRepository
    {
        private IDbConnectionFactory _db;
        public ShopsRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<ShopsModel?> GetByIdShopsAsync(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT
                            id AS Id,
                            name AS Name,
                            description AS Description,
                            address AS Address,
                            photo_url AS PhotoUrl,
                            latitude AS Latitude,
                            longitude AS Longitude,
                            created_at AS CreatedAt,
                            is_active AS IsActive,
                            city AS City,
                            working_hours AS WorkingHours,
                            phone_number AS PhoneNUmber
                         FROM shops
                         WHERE id = @Id AND is_active = true";
            return await conn.QueryFirstOrDefaultAsync<ShopsModel>(
                new CommandDefinition(sql, new { Id = id }, cancellationToken: token));
        }
        public async Task<List<ShopsModel>> GetAllShopsAsync(ShopsPaination pagination, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @"SELECT
            id AS Id,
            name AS Name,
            description AS Description,
            address AS Address,
            photo_url AS PhotoUrl,
            latitude AS Latitude,
            longitude AS Longitude,
            created_at AS CreatedAt,
            is_active AS IsActive,
            city AS City,
            working_hours AS WorkingHours
         FROM shops
         WHERE is_active = true
            AND (@Search IS NULL OR name ILIKE '%' || @Search || '%')
            AND (@SearchAddress IS NULL OR address ILIKE '%' || @SearchAddress || '%')
         ORDER BY created_at DESC
         OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

            var offset = (pagination.Page - 1) * pagination.PageSize;

            var command = new CommandDefinition(
                sql,
                new
                {
                    Offset = offset,
                    PageSize = pagination.PageSize,
                    Search = string.IsNullOrWhiteSpace(pagination.Search) ? null : pagination.Search,
                    SearchAddress = string.IsNullOrWhiteSpace(pagination.SearchAddress) ? null : pagination.SearchAddress
                },
                cancellationToken: token
            );

            var shops = await conn.QueryAsync<ShopsModel>(command);
            return shops.ToList();
        }
    }
}
