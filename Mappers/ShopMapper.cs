using MarufMallForShop.Dtos;
using MarufMallForShop.Models;

namespace MarufMallForShop.Mappers
{
    public static class ShopMapper
    {
        public static ShopsModel ShopDtoToShopModel(this CreateShopsDto shopsDto)
        {
            return new ShopsModel
            {
                Name = shopsDto.Name,
                Description = shopsDto.Description,
                Address = shopsDto.Address,
                Login = shopsDto.Login,
                Password = shopsDto.Password,
                PhotoUrl = null,
                Latitude = shopsDto.Latitude,
                Longitude = shopsDto.Longitude,
            };
        }
        public static ShopsModel UpdateShopDtoToShopModel(this UpdateShopDto updateShopDto)
        {
            return new ShopsModel
            {
                Name = updateShopDto.Name,
                Description = updateShopDto.Description,
                Address = updateShopDto.Address,

            };
        }
    }
}
