namespace MarufMallForShop.Models
{
    public class ProductModel
    {
        public int Id { get; set; }
        public int ShopId { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public decimal Price { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public decimal Discount { get; set; }
        public bool IsDiscount {  get; set; }
    }
}
