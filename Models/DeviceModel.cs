namespace MarufMallForShop.Models
{
    public class DeviceModel
    {
        public int Id { get; set; }
        public string DeviceId { get; set; }
        public string HashId { get; set; }
        public DateTime CreatedDate { get; set; }
        public int ClientId { get; set; }
        public string ToKen { get; set; }
    }
}
