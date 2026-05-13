using Dapper;
using MarufMallForShop.Dtos;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;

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
        public async Task<IEnumerable<ProductPhotosModel?>> ProductPhotoGetById(int productId, CancellationToken token = default)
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
    }
}
