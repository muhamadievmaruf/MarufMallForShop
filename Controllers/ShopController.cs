using Asp.Versioning;
using log4net;
using MarufMallForShop.Dtos;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers
{
    [ApiController]
    [Route("api/shop")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class ShopController : ControllerBase
    {
        private readonly ILog _log;
        private readonly ShopsService _shopService;
        public ShopController(ILog log, ShopsService shopService)
        {
            _shopService = shopService;
            _log = log;
        }
        [HttpPost("create-shop")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> CreateShopAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromForm] CreateShopsDto dto,
            CancellationToken token = default) =>
            await _shopService.CreateShopAsync(dto, token);


        [HttpPost("login-by-login-password")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> LoginByPasswordAndLogin(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, 
            CheckShopDto dto, CancellationToken token = default) =>
            await _shopService.CheckByLoginAndPassword(dto, token);


        [HttpGet("get-by-hashId")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ShopDtoByGet> GetById(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, 
            CancellationToken token = default) =>
            await _shopService.GetByIdShop(token);


        [HttpPut("update-shop")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> UpdateShopById(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromForm] UpdateShopDto dto,
            CancellationToken token = default) =>
            await _shopService.UpdateShopById(dto, token);
    }
}
