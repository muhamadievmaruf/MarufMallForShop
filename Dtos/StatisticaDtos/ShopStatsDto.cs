namespace MarufMallForShop.Dtos.StatisticaDtos
{
    public class ShopStatsDto
    {
        public int TotalProducts { get; set; }
        public long TotalViews { get; set; }
        public int TotalBookmarks { get; set; }
        public List<TopProductDto> TopProducts { get; set; } = new();
        public List<DailyViewsDto> DailyViews { get; set; } = new();
    }
}
