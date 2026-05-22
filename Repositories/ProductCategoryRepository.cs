using Dapper;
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
    }
}
