namespace MarufMallForShop.Dtos.DtosForClients.ProductsDto
{
    public class ClientGetProductByIdDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public decimal? Discount { get; set; }
        public List<string> MainPhoto { get; set; }
        public List<string> Sizes { get; set; }
        public List<string> Colors { get; set; }
        public string Description { get; set; }
        public int ShopId { get; set; }
        public string ShopName { get; set; }
        public string ImgShop { get; set; }
    }
}
