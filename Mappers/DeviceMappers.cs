using MarufMallForShop.Dtos;
using MarufMallForShop.Models;

namespace MarufMallForShop.Mappers
{
    public static class DeviceMappers
    {
        public static DeviceModel DeviceDtoToDeviceModel(this CreateDeviceDto dto)
        {
            return new DeviceModel
            {
                DeviceId = dto.DeviceId,
                HashId = dto.HashId,
                ClientId = dto.ClientId
            };
        }
    }
}
