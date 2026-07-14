using Asp.Versioning;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Models.ModelsForClients.Request;
using MarufMallForShop.Services.ServicesForClients;
using Microsoft.AspNetCore.Mvc;


namespace MarufMallForShop.Controllers.ControllersForClients
{
    [ApiController]
    [Route("api/client/shops")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class ShopsController
    {

        private ShopService _shopsService;
        public ShopsController(ShopService shopsService)
        {
            _shopsService = shopsService;
        }
        [HttpGet("get-by-id{id}")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<ShopsModel?> GetShopsById(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int id, CancellationToken token = default) =>
            await _shopsService.GetShopsByIdAsync(id, token);
        [HttpGet("get-all")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<List<ShopsModel>> GetAllShops(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromQuery] ShopsPaination pagination, CancellationToken token = default) =>
            await _shopsService.GetAllShopsAsync(pagination, token);
    }
}
