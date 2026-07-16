namespace MarufMallForShop.Dtos
{
    public class CreateShopsDto
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public IFormFile Photo { get; set; }
        public string Address { get; set; }
        public string Login { get; set; }
        public string Password { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public string? PhoneNumber { get; set; }
        public string? City { get; set; }
        public string? WorkingHours { get; set; } // JSON-строка, фронт передаёт JSON.stringify(...)
    }
}
