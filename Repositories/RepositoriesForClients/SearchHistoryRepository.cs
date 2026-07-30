using Dapper;
using MarufMallForShop.Interface;

namespace MarufMallForShop.Repositories.RepositoriesForClients
{
    public class SearchHistoryRepository
    {
        private readonly IDbConnectionFactory _db;
        public SearchHistoryRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task SaveSearchAsync(int userId, string query, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
            INSERT INTO search_history (user_id, query, created_at)
            VALUES (@UserId, @Query, now())
        ";
            await conn.ExecuteAsync(new CommandDefinition(sql, new { UserId = userId, Query = query }, cancellationToken: token));
        }
        public async Task<List<string>> GetRecentSearchesAsync(int userId, int limit, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
            SELECT DISTINCT ON (query) query
            FROM search_history
            WHERE user_id = @UserId
            ORDER BY query, created_at DESC
            LIMIT @Limit
        ";
            var result = await conn.QueryAsync<string>(new CommandDefinition(sql, new { UserId = userId, Limit = limit }, cancellationToken: token));
            return result.ToList();
        }
        public async Task<List<string>> GetPopularSearchesAsync(int limit, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
            SELECT query
            FROM search_history
            WHERE created_at > now() - INTERVAL '7 days'
            GROUP BY query
            ORDER BY COUNT(*) DESC
            LIMIT @Limit
        ";
            var result = await conn.QueryAsync<string>(new CommandDefinition(sql, new { Limit = limit }, cancellationToken: token));
            return result.ToList();
        }
        public async Task DeleteSearchAsync(int userId, string query, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"
            DELETE FROM search_history
            WHERE user_id = @UserId AND query = @Query
        ";
            await conn.ExecuteAsync(new CommandDefinition(sql, new { UserId = userId, Query = query }, cancellationToken: token));
        }
        public async Task ClearHistoryAsync(int userId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);
            const string sql = @"DELETE FROM search_history WHERE user_id = @UserId";
            await conn.ExecuteAsync(new CommandDefinition(sql, new { UserId = userId }, cancellationToken: token));
        }
    }

}
