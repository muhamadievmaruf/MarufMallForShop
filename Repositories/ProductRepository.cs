using Dapper;
using MarufMallForShop.Dtos;
using MarufMallForShop.Helpers;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using System.Reflection;

namespace MarufMallForShop.Repositories
{
    public class ProductRepository
    {
        private readonly IDbConnectionFactory _db;
        public ProductRepository(IDbConnectionFactory db)
        {
            _db = db;
        }

        public async Task<int> CreateProductsAsync(ProductModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO products
                                    (
                                        shop_id, name, description, price, is_active
                                    )
                                    VALUES
                                    (
                                        @ShopId, @Name, @Description, @Price, @IsActive
                                    )
                                    RETURNING id;";

            return await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(sql, model, cancellationToken: token));
        }
        public async Task<bool> CreateProductPhotos(ProductPhotosModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO product_photos
                                    (
                                        product_id, photo_url, is_main
                                    )
                                    VALUES
                                    (
                                        @ProductId, @PhotoUrl, @IsMain
                                    )";

            var result = await conn.ExecuteAsync(
                new CommandDefinition(sql, model, cancellationToken: token));

            return result > 0;
        }
        public async Task<bool> CreateProductColor(ProductColorModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO product_colors
                                (
                                    product_id, color
                                )
                                VALUES
                                (
                                    @ProductId, @Color
                                )
            ";
            var result = await conn.ExecuteAsync(new CommandDefinition(sql, model, cancellationToken: token));
            return result > 0;
        }
        public async Task<bool> CreateProductSize(ProductSizesModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO product_sizes
                                (
                                    product_id, size
                                )         
                                VALUES
                                (
                                    @ProductId, @Size
                                )
            ";
            var result = await conn.ExecuteAsync(new CommandDefinition(sql, model, cancellationToken: token));
            return result > 0;
        }
        public async Task<ProductModel?> ProductGetById(int id,int shopId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM products WHERE id = @Id AND shop_id = @ShopId AND is_active = true";

            return await conn.QueryFirstOrDefaultAsync<ProductModel>(
            new CommandDefinition(sql, new { Id = id, ShopId = shopId }, cancellationToken: token));
        }
        public async Task<IEnumerable<ProductColorModel?>> ProductColorGetById(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM product_colors WHERE product_id = @ProductId";

            return await conn.QueryAsync<ProductColorModel>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
        }
        public async Task<IEnumerable<ProductPhotosModel?>> ProductPhotoGetById(int? productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT
                                 id AS Id,
                                 product_id AS ProductId,
                                 photo_url AS PhotoUrl,
                                 is_main AS IsMain
                                 FROM product_photos WHERE product_id = @ProductId";

            return await conn.QueryAsync<ProductPhotosModel>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
        }
        public async Task<IEnumerable<ProductSizesModel?>> ProductSizeGetById(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM product_sizes WHERE product_id = @ProductId";

            return await conn.QueryAsync<ProductSizesModel>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
        }
        public async Task<List<ProductGetAllDto>> ProductGetAll(int shopId, int page, int pageSize, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT p.id, p.name, p.price, p.discount, p.is_discount,
                                       ph.photo_url AS MainPhoto
                                FROM products p
                                LEFT JOIN product_photos ph ON ph.product_id = p.id AND ph.is_main = true
                                WHERE p.shop_id = @ShopId AND p.is_active = true
                                ORDER BY p.created_at DESC
                                OFFSET @Offset
                                LIMIT @PageSize
            ";
            var result = await conn.QueryAsync<ProductGetAllDto>(
                 new CommandDefinition(sql, new
                 {
                     ShopId = shopId,
                     Offset = (page - 1) * pageSize,  // страница 1 = 0, страница 2 = 20
                     PageSize = pageSize
                 }, cancellationToken: token)
            );

            return result.ToList();
        }
        public async Task<bool> UpdateProductAsync(ProductModel model, CancellationToken token = default)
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
            if (model.Discount > 0)
            {
                setClauses.Add("discount = @Discount");
                setClauses.Add("is_discount = @IsDiscount");
                parameters.Add("Discount", model.Discount);
                parameters.Add("IsDiscount", true);
            }
            else if (model.Discount == 0)
            {
                setClauses.Add("discount = @Discount");
                setClauses.Add("is_discount = @IsDiscount");
                parameters.Add("Discount", 0);
                parameters.Add("IsDiscount", false);
            }
            if (model.Price > 0)
            {
                setClauses.Add("price = @Price");
                parameters.Add("Price", model.Price);
            }

            if (!setClauses.Any())
            {
                return false;
            }

            var sql = $"UPDATE products SET {string.Join(", ", setClauses)} WHERE id = @Id";
            var affectedRows = await conn.ExecuteAsync(new CommandDefinition(sql, parameters, cancellationToken: token));
            return affectedRows > 0;
        }
        public async Task<bool> DeletePhotosExceptAsync(int? productId, List<int>? keepIds, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            if (keepIds == null || !keepIds.Any())
            {
                var result = await conn.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM product_photos WHERE product_id = @ProductId",
                    new { ProductId = productId }, cancellationToken: token));
                return result > 0;
            }
            else
            {
                var result = await conn.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM product_photos WHERE product_id = @ProductId AND id != ALL(@KeepIds)",
                    new { ProductId = productId, KeepIds = keepIds.ToArray() }, cancellationToken: token));
                return result > 0;
            }
        }
        public async Task<bool> DeleteSizesExceptAsync(int productId, List<int> keepIds, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            if (keepIds == null || !keepIds.Any())
            {
                var result = await conn.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM product_sizes WHERE product_id = @ProductId",
                    new {ProductId = productId }, cancellationToken: token));
                return result > 0;
            }
            else
            {
                var result = await conn.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM product_sizes WHERE product_id = @ProductId AND id != ALL(@KeepIds)",
                    new {ProductId = productId, KeepIds = keepIds.ToArray()}, cancellationToken: token));
                return result > 0;
            }
        }
        public async Task<bool> DeleteColorsExceptAsync(int productId, List<int> keepIds, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            if (keepIds == null || !keepIds.Any())
            {
                var result = await conn.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM product_colors WHERE product_id = @ProductId",
                    new { ProductId = productId }, cancellationToken: token));
                return result > 0;
            }
            else
            {
                var result = await conn.ExecuteAsync(new CommandDefinition(
                    "DELETE FROM product_colors WHERE product_id = @ProductId AND id != ALL(@KeepIds)",
                    new { ProductId = productId, KeepIds = keepIds.ToArray() }, cancellationToken: token));
                return result > 0;
            }
        }
        public async Task<bool> DeleteProductAsync(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "DELETE FROM products WHERE id = @Id";
            var result = await conn.ExecuteAsync(new CommandDefinition(sql, new { Id = productId }, cancellationToken: token));
            return result > 0;
        }
        public async Task<bool> DeleteProductColor(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "DELETE FROM product_colors WHERE product_id = @ProductId";
            var result = await conn.ExecuteAsync(new CommandDefinition(sql, new {ProductId =  productId}, cancellationToken: token));
            return result > 0;
        }
        public async Task<bool> DeleteProductSize(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "DELETE FROM product_sizes WHERE product_id = @ProductId";
            var result = await conn.ExecuteAsync(new CommandDefinition(sql, new {ProductId = productId}, cancellationToken: token));
            return result > 0;
        }
        public async Task<bool> DeleteProductPhoto(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "DELETE FROM product_photos WHERE product_id = @ProductId";
            var result = await conn.ExecuteAsync(new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
            return result > 0;
        }

    }
}
