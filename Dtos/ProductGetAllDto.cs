namespace MarufMallForShop.Dtos
{
    public class ProductGetAllDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public decimal? Discount { get; set; }
        public bool IsDiscount { get; set; }
        public string MainPhoto { get; set; }
    }
}
