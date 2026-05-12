namespace MarufMallForShop.Models
{
    public class ProductPhotosModel
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string PhotoUrl { get; set; }
        public bool IsMain { get; set; }
    }
}
