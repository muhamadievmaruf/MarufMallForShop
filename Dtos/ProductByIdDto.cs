using MarufMallForShop.Dtos.ProductCategoryDto;

namespace MarufMallForShop.Dtos
{
    public class ProductByIdDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public decimal? Discount { get; set; }
        public bool IsDiscount { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public int? SubcategoryId { get; set; }
        public string? SubcategoryName { get; set; }
        public List<ProductPhotoDto> Photos { get; set; }
        public List<ProductSizeDto> Sizes { get; set; }
        public List<ProductColorDto> Colors { get; set; }
    }
}
