namespace MarufMallForShop.Dtos
{
    public class CreateClientDto
    {
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string PhoneNumber { get; set; }
        public string DeviceId { get; set; }
    }
}
