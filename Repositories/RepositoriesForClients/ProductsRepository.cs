using Dapper;
using MarufMallForShop.Dtos.DtosForClients.ProductsDto;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using MarufMallForShop.Models.ModelsForClients;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MarufMallForShop.Repositories.RepositoriesForClients
{
    public class ProductsRepository
    {
        private IDbConnectionFactory _db;
        public ProductsRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<List<ClientProductGetAllDto>> GetAllAsync(int userId, int page, int pageSize, string? search = null, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT p.id, p.name, p.price, p.discount, p.is_discount,
                ph.photo_url AS MainPhoto, sh.name AS ShopName, sh.photo_url AS ImgShop, sh.id AS ShopId
         FROM products p
         LEFT JOIN product_photos ph ON ph.product_id = p.id AND ph.is_main = true
         JOIN shops sh ON sh.id = p.shop_id
         WHERE p.is_active = true
         AND (@Search IS NULL OR p.name ILIKE '%' || @Search || '%')
         ORDER BY 
             CASE WHEN EXISTS (
                 SELECT 1 FROM category_views cv
                 JOIN products_category pc ON pc.category_id = cv.category_id
                 WHERE cv.user_id = @UserId AND pc.product_id = p.id
             ) THEN 0 ELSE 1 END,
             p.views_count DESC,
             p.created_at DESC
         OFFSET @Offset
         LIMIT @PageSize
    ";
            var result = await conn.QueryAsync<ClientProductGetAllDto>(
                new CommandDefinition(sql, new
                {
                    UserId = userId,
                    Search = search,
                    Offset = (page - 1) * pageSize,
                    PageSize = pageSize
                }, cancellationToken: token)
            );
            return result.ToList();
        }
        public async Task<ClientGetProductByIdDto?> GetByIdAsync(int id, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string sql = @" SELECT p.id AS Id, p.name AS Name, p.price AS Price, p.discount AS Discount, p.description AS Description,
                                    p.shop_id AS ShopId, s.name AS ShopName, s.photo_url AS ImgShop
                                    FROM products p
                                    JOIN shops s ON s.id = p.shop_id
                                    WHERE p.id = @Id AND p.is_active = true
            ";

            const string photoSql = "SELECT photo_url FROM product_photos WHERE product_id = @Id";
            const string sizeSql = "SELECT size FROM product_sizes WHERE product_id = @Id";
            const string colorSql = "SELECT color FROM product_colors WHERE product_id = @Id";

            var product = await conn.QueryFirstOrDefaultAsync<ClientGetProductByIdDto>(
                new CommandDefinition(sql, new { Id = id }, cancellationToken: token));

            if (product == null) return null;

            product.MainPhoto = (await conn.QueryAsync<string>(
                new CommandDefinition(photoSql, new { Id = id }, cancellationToken: token))).ToList();

            product.Sizes = (await conn.QueryAsync<string>(
                new CommandDefinition(sizeSql, new { Id = id }, cancellationToken: token))).ToList();

            product.Colors = (await conn.QueryAsync<string>(
                new CommandDefinition(colorSql, new { Id = id }, cancellationToken: token))).ToList();

            return product;
        }
        public async Task IncrementViewsCountAsync(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            await conn.ExecuteAsync(new CommandDefinition(
                "UPDATE products SET views_count = views_count + 1 WHERE id = @ProductId",
                new { ProductId = productId }, cancellationToken: token));
        }

        public async Task AddViewAsync(ProductViewModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            await conn.ExecuteAsync(new CommandDefinition(
                "INSERT INTO product_views (user_id, product_id) VALUES (@UserId, @ProductId)",
                new { model.UserId, model.ProductId }, cancellationToken: token));
        }
        public async Task<List<ClientProductGetAllDto>> GetByCategoryIdAsync(int userId, int categoryId, int page, int pageSize, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT p.id, p.name, p.price, p.discount, p.is_discount,
                                        ph.photo_url AS MainPhoto
                                 FROM products p
                                 LEFT JOIN product_photos ph ON ph.product_id = p.id AND ph.is_main = true
                                 JOIN products_category prc ON prc.product_id = p.id
                                 WHERE p.is_active = true
                                 AND prc.category_id = @CategoryId
                                 ORDER BY 
                                     CASE WHEN EXISTS (
                                         SELECT 1 FROM category_views cv
                                         JOIN products_category pc ON pc.category_id = cv.category_id
                                         WHERE cv.user_id = @UserId AND pc.product_id = p.id
                                     ) THEN 0 ELSE 1 END,
                                     p.views_count DESC,
                                     p.created_at DESC
                                 OFFSET @Offset
                                 LIMIT @PageSize
            ";
            var result = await conn.QueryAsync<ClientProductGetAllDto>(
            new CommandDefinition(sql, new
            {
                UserId = userId,
                CategoryId = categoryId,
                Offset = (page - 1) * pageSize,
                PageSize = pageSize
            }, cancellationToken: token));
            return result.ToList();
        }
        public async Task AddCategoryViewsAsync(int userId, int categoryId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO category_views
                            (user_id, category_id)
                         VALUES
                            (@UserId, @CategoryId)";
            await conn.ExecuteAsync(new CommandDefinition(sql, new { UserId = userId, CategoryId = categoryId }, cancellationToken: token));
        }
        public async Task<List<ClientProductGetAllDto>> GetAllByShopIdAsync(int shopId, int page, int pageSize, string? search = null, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT p.id, p.name, p.price, p.discount, p.is_discount,
                        ph.photo_url AS MainPhoto
                 FROM products p
                 LEFT JOIN product_photos ph ON ph.product_id = p.id AND ph.is_main = true
                 WHERE p.is_active = true
                 AND p.shop_id = @ShopId
                 AND (@Search IS NULL OR p.name ILIKE '%' || @Search || '%')
                 ORDER BY 
                     p.views_count DESC,
                     p.created_at DESC
                 OFFSET @Offset
                 LIMIT @PageSize
            ";
            var result = await conn.QueryAsync<ClientProductGetAllDto>(
                new CommandDefinition(sql, new
                {
                    ShopId = shopId,
                    Search = search,
                    Offset = (page - 1) * pageSize,
                    PageSize = pageSize
                }, cancellationToken: token)
            );
            return result.ToList();
        }

    }
}
