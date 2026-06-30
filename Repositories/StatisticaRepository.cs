using Dapper;
using MarufMallForShop.Dtos.StatisticaDtos;
using MarufMallForShop.Interface;

namespace MarufMallForShop.Repositories
{
    public class StatisticaRepository
    {
        private IDbConnectionFactory _db;
        public StatisticaRepository(IDbConnectionFactory db)
        {
            _db = db;
        }
        public async Task<ShopStatsDto> GetShopStatsAsync(int shopId, CancellationToken token = default)
        {
            using var conn = await _db.CreateConnectionAsync(token);

            const string countsSql = @"SELECT 
            (SELECT COUNT(*) FROM products WHERE shop_id = @ShopId) AS TotalProducts,
            (SELECT COALESCE(SUM(views_count), 0) FROM products WHERE shop_id = @ShopId) AS TotalViews,
            (SELECT COUNT(*) FROM bookmarks b 
             JOIN products p ON p.id = b.product_id 
             WHERE p.shop_id = @ShopId) AS TotalBookmarks";

            const string topSql = @"SELECT p.id, p.name, p.views_count AS ViewsCount, ph.photo_url AS PhotoUrl
                FROM products p
                LEFT JOIN product_photos ph ON ph.product_id = p.id AND ph.is_main = true
                WHERE p.shop_id = @ShopId
                ORDER BY p.views_count DESC
                LIMIT 5";

            const string dailySql = @"SELECT DATE(pv.viewed_at) AS Date, COUNT(*) AS Count
            FROM product_views pv
            JOIN products p ON p.id = pv.product_id
            WHERE p.shop_id = @ShopId
            AND pv.viewed_at >= NOW() - INTERVAL '7 days'
            GROUP BY DATE(pv.viewed_at)
            ORDER BY Date";

            var stats = await conn.QueryFirstOrDefaultAsync<ShopStatsDto>(
                new CommandDefinition(countsSql, new { ShopId = shopId }, cancellationToken: token));

            var topProducts = await conn.QueryAsync<TopProductDto>(
                new CommandDefinition(topSql, new { ShopId = shopId }, cancellationToken: token));

            var dailyViews = await conn.QueryAsync<DailyViewsDto>(
                new CommandDefinition(dailySql, new { ShopId = shopId }, cancellationToken: token));

            stats!.TopProducts = topProducts.ToList();
            stats.DailyViews = dailyViews.ToList();

            return stats;
        }
    }
}
