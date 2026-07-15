namespace MarufMallForShop.Models
{
    public class ShopSessionModel
    {
        public int Id { get; set; }
        public int ShopId { get; set; }
        public int DeviceId { get; set; }
        public string Device {  get; set; }
        public string HashId { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}
