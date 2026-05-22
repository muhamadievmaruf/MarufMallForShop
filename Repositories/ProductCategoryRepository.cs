using Dapper;
using MarufMallForShop.Dtos.ProductCategoryDto;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;

namespace MarufMallForShop.Repositories
{
    public class ProductCategoryRepository
    {
        private readonly IDbConnectionFactory _db;
        public ProductCategoryRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<int> CreateProductCategoryAsync(ProductsCategoryModel model, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO products_category
                                    (
                                        product_id, category_id, is_active
                                    )
                                 VALUES
                                    (
                                        @ProductId, @CategoryId, true
                                    )
                                 RETURNING id;
            ";

            return await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(sql, model, cancellationToken: token));
        }
        public async Task<GetByIdProductCategoryDto?> GetByProductId(int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT 
                                category_id AS CategoryId
                                FROM products_category
                                WHERE product_id = @ProductId";
            return await conn.QueryFirstOrDefaultAsync<GetByIdProductCategoryDto>(
            new CommandDefinition(sql, new { ProductId = productId }, cancellationToken: token));

        }
    }
}
