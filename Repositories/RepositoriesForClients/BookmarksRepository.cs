using Dapper;
using MarufMallForShop.Dtos.DtosForClients.BookmarksDtos;
using MarufMallForShop.Interface;

namespace MarufMallForShop.Repositories.RepositoriesForClients
{
    public class BookmarksRepository
    {
        private IDbConnectionFactory _db;
        public BookmarksRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<int> CreateBookmarksAsync(int userId, int productId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"INSERT INTO bookmarks
                            (user_id, product_id)
                         VALUES
                            (@UserId, @ProductId)
                         RETURNING id;";
            return await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(sql, new { UserId = userId, ProductId = productId }, cancellationToken: token));
        }
        public async Task<List<ClientGetBookmarksDto>> GetBookmarksAsync(int userId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT b.id, b.product_id AS ProductId, p.name AS NameProduct, 
                                p.price AS PriceProduct, p.discount, p.is_discount,
                                ph.photo_url AS ImgUrl
                         FROM bookmarks b
                         JOIN products p ON p.id = b.product_id
                         LEFT JOIN product_photos ph ON ph.product_id = p.id AND ph.is_main = true
                         WHERE b.user_id = @UserId
                         ORDER BY b.created_at DESC";
            var result = await conn.QueryAsync<ClientGetBookmarksDto>(
                new CommandDefinition(sql, new { UserId = userId }, cancellationToken: token));
            return result.ToList();
        }
        public async Task<bool> CheckByProductIdAsync(int productId, int userId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"SELECT COUNT(1) FROM bookmarks 
                         WHERE product_id = @ProductId AND user_id = @UserId";
            var count = await conn.ExecuteScalarAsync<int>(
                new CommandDefinition(sql, new { ProductId = productId, UserId = userId }, cancellationToken: token));
            return count > 0;
        }
        public async Task<bool> DeleteBookmarksAsync(int id, int userId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"DELETE FROM bookmarks 
                         WHERE id = @Id AND user_id = @UserId";
            var result = await conn.ExecuteAsync(
                new CommandDefinition(sql, new { Id = id, UserId = userId }, cancellationToken: token));
            return result > 0;
        }
    }
}
