namespace MarufMallForShop.Dtos.DtosForClients.ProductsDto
{
    public class ClientProductGetAllDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public decimal? Discount { get; set; }
        public bool IsDiscount { get; set; }
        public string MainPhoto { get; set; }
        public int ShopId { get; set; } 
        public string ShopName { get; set; }
        public string ImgShop { get; set; }
        //public int? CategoryId { get; set; }
        //public string? CategoryName { get; set; }
        //public int? SubcategoryId { get; set; }
        //public string? SubcategoryName { get; set; }
    }
    public class ProductSearchResultDto
    {
        public List<ClientProductGetAllDto> Items { get; set; } = new();
        public bool IsFallback { get; set; } // true = "ничего не найдено точно, но вот похожее"
    }
}
