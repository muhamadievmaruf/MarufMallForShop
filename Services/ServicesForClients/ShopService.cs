using MarufMallForShop.Models;
using MarufMallForShop.Repositories.RepositoriesForClients;
using MarufMallForShop.Models.ModelsForClients.Request;

namespace MarufMallForShop.Services.ServicesForClients
{
    public class ShopService
    {
        private readonly ShopsRepository _shopRepository;
        public ShopService(ShopsRepository shopRepository)
        {
            _shopRepository = shopRepository;
        }
        public async Task<ShopsModel?> GetShopsByIdAsync(int id, CancellationToken token = default)
        {
            if (id <= 0)
                throw new Exception("Некоректный Id");
            var result = await _shopRepository.GetByIdShopsAsync(id, token);
            if (result == null)
                throw new Exception("Магазин не найден");
            return result;
        }
        public async Task<List<ShopsModel>> GetAllShopsAsync(ShopsPaination pagination, CancellationToken token = default)
        {
            if (pagination.Page <= 0 || pagination.PageSize <= 0)
                throw new Exception("Некоректные параметры пагинации");
            var result = await _shopRepository.GetAllShopsAsync(pagination, token);
            return result;
        }
    }
}
