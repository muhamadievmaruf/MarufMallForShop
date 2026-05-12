namespace MarufMallForShop.Dtos
{
    public class CreateUserDto
    {
        public string Login { get; set; }
        public string PasswordHash { get; set; }
        public string PhoneNumber { get; set; }
    }
}
