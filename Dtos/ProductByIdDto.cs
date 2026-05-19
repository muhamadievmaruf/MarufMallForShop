namespace MarufMallForShop.Dtos
{
    public class ProductByIdDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public decimal? Discount { get; set; }
        public bool IsDiscount { get; set; }
        public List<ProductPhotoDto> Photos { get; set; }
        public List<ProductSizeDto> Sizes { get; set; }
        public List<ProductColorDto> Colors { get; set; }
    }
}
