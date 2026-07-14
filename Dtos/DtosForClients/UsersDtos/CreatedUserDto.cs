using MarufMallForShop.Models.Enums;

namespace MarufMallForShop.Dtos.DtosForClients.UsersDtos
{
    public class CreatedUserDto
    {
        public string PhoneNumber { get; set; }
        public string DeviceId { get; set; }
        //public UserRole Role { get; set; } = UserRole.Buyer;
    }
}
