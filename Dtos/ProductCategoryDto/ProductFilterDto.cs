namespace MarufMallForShop.Dtos.ProductCategoryDto
{
    public class ProductFilterDto
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }

        public decimal? MinPrice { get; set; }
        public decimal? MaxPrice { get; set; }

        public List<int>? ShopIds { get; set; }       // выбор нескольких магазинов
        public List<int>? CategoryIds { get; set; }   // выбор нескольких категорий

        public bool? OnlyDiscount { get; set; }
    }
}
