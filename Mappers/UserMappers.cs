using MarufMallForShop.Dtos;
using MarufMallForShop.Models;

namespace MarufMallForShop.Mappers
{
    public static class UserMappers
    {
        public static UserModel UserDtoToUserModel(this CreateClientDto dto)
        {
            return new UserModel
            {
                Login = dto.Login,
                PasswordHash = dto.PasswordHash,
                PhoneNumber = dto.PhoneNumber
            };
        }
    }
}
