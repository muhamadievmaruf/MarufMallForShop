namespace MarufMallForShop.Dtos.DtosForClients.BookmarksDtos
{
    public class ClientGetBookmarksDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string NameProduct { get; set; }
        public string ImgUrl { get; set; }
        public decimal PriceProduct { get; set; }
        public decimal Discount { get; set; }
        public bool IsDiscount { get; set; }
    }
}
