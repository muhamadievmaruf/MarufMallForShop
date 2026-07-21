namespace MarufMallForShop.Dtos.ImageSearch
{
    public class ImageSearchResultDto
    {
        public int ProductId { get; set; }
        public string ObjectName { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string PhotoUrl { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public int? ParentCategoryId { get; set; }
        public double SimilarityPercent { get; set; }
    }
}
