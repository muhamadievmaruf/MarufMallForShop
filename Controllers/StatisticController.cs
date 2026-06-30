using Asp.Versioning;
using MarufMallForShop.Dtos.StatisticaDtos;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers
{

    [ApiController]
    [Route("api/statistic")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class StatisticController : ControllerBase
    {
        private StatisticService _statisticService;
        public StatisticController(StatisticService statisticService)
        {
            _statisticService = statisticService;
        }
        [HttpGet("get-stats")]
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<ShopStatsDto> GetShopStatsAsync(
        [FromHeader(Name = "DeviceId")] string? deviceId,
        [FromHeader(Name = "HashCode")] string? hashId,
        CancellationToken token = default) =>
        await _statisticService.GetShopStatsAsync(token);
    }
}
