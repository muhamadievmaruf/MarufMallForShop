using MarufMallForShop.Dtos.StatisticaDtos;
using MarufMallForShop.Models;
using MarufMallForShop.Repositories;

namespace MarufMallForShop.Services
{
    public class StatisticService
    {
        private StatisticaRepository _statisticsRepository;
        private IHttpContextAccessor _httpContextAccessor;
        private ShopSessionRepository _shopSessionRepository;
        private ShopRepository _shopRepository;
        public StatisticService(StatisticaRepository statisticsRepository, IHttpContextAccessor httpContextAccessor, 
            ShopSessionRepository shopSessionRepository, ShopRepository shopRepository)
        {
            _statisticsRepository = statisticsRepository;
            _httpContextAccessor = httpContextAccessor;
            _shopSessionRepository = shopSessionRepository;
            _shopRepository = shopRepository;
        }
        public async Task<ShopStatsDto> GetShopStatsAsync(CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
                throw new Exception("Пользователь не авторизован");

            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;
            if (shopSession != null)
            {
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            }
            else
            {
                shop = await _shopRepository.GetByOwnerId(client.Id, token);
            }
            if (shop == null)
                throw new Exception("Магазин не найден");

            return await _statisticsRepository.GetShopStatsAsync(shop.Id, token);
        }
    }
}
