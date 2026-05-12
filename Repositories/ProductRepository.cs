using Dapper;
using MarufMallForShop.Dtos;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using Microsoft.Data.SqlClient;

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
            const string sql = @"INSERT INTO [dbo].[Products]
                        (
                            [ShopId], [Name], [Description], [Price], [IsActive]
                        )
                        VALUES
                        (
                            @ShopId, @Name, @Description, @Price, @IsActive
                        );
                        SELECT SCOPE_IDENTITY();";

            return await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(sql, model, cancellationToken: token));
        }
        public async Task<bool> CreateProductPhotos(ProductPhotosModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO [dbo].[ProductPhotos]
                                (
                                    [ProductId], [PhotoUrl], [IsMain]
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
            const string sql = @"INSERT INTO [dbo].[ProductColors]
                                (
                                    [ProductId], [Color]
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
            const string sql = @"INSERT INTO [dbo].[ProductSizes]
                                (
                                    [ProductId], [Size]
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
            const string sql = "SELECT * FROM [Products] WHERE [Id] = @Id AND [ShopId] = @ShopId AND [IsActive] = 1";

            return await conn.QueryFirstOrDefaultAsync<ProductModel>(
            new CommandDefinition(sql, new { Id = id, ShopId = shopId }, cancellationToken: token));
        }
        public async Task<IEnumerable<ProductColorModel?>> ProductColorGetById(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM [ProductColors] WHERE [ProductId] = @ProductId";

            return await conn.QueryAsync<ProductColorModel>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
        }
        public async Task<IEnumerable<ProductPhotosModel?>> ProductPhotoGetById(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM [ProductPhotos] WHERE [ProductId] = @ProductId";

            return await conn.QueryAsync<ProductPhotosModel>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
        }
        public async Task<IEnumerable<ProductSizesModel?>> ProductSizeGetById(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = "SELECT * FROM [ProductSizes] WHERE [ProductId] = @ProductId";

            return await conn.QueryAsync<ProductSizesModel>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));
        }
        public async Task<List<ProductGetAllDto>> ProductGetAll(int shopId, int page, int pageSize, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT p.[Id], p.[Name], p.[Price], p.[Discount], p.[IsDiscount],
                                       ph.[PhotoUrl] as MainPhoto
                                FROM [Products] p
                                LEFT JOIN [ProductPhotos] ph ON ph.[ProductId] = p.[Id] AND ph.[IsMain] = 1
                                WHERE p.[ShopId] = @ShopId AND p.[IsActive] = 1
                                ORDER BY p.[CreatedAt] DESC    -- ← вот это
                                OFFSET @Offset ROWS
                                FETCH NEXT @PageSize ROWS ONLY";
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
