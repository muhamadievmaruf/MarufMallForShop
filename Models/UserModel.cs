using MarufMallForShop.Models.Enums;

namespace MarufMallForShop.Models
{
    public class UserModel
    {
        public int Id { get; set; }
        public string Login { get; set; }
        public string PasswordHash {  get; set; }
        public string PhoneNumber { get; set; }
        public int IsActiv {  get; set; }
        public UserRole Role { get; set; }
    }
}
