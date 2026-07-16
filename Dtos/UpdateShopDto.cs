namespace MarufMallForShop.Dtos
{
    public class UpdateShopDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Address { get; set; }
        public IFormFile Photo { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? PhoneNumber { get; set; }
        public string? City { get; set; }
        public string? WorkingHours { get; set; } // JSON-строка, как и в CreateShopsDto
    }
}
