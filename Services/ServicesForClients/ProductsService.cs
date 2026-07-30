using MarufMallForShop.Dtos.DtosForClients.ProductsDto;
using MarufMallForShop.Dtos.ProductCategoryDto;
using MarufMallForShop.Models;
using MarufMallForShop.Models.ModelsForClients;
using MarufMallForShop.Repositories.RepositoriesForClients;

namespace MarufMallForShop.Services.ServicesForClients
{
    public class ProductsService
    {
        private ProductsRepository _productsRepository;
        private IHttpContextAccessor _httpContextAccessor;
        private readonly SearchHistoryRepository _searchHistoryRepository;
        public ProductsService(ProductsRepository productsRepository, IHttpContextAccessor httpContextAccessor, SearchHistoryRepository searchHistoryRepository)
        {
            _productsRepository = productsRepository;
            _httpContextAccessor = httpContextAccessor;
            _searchHistoryRepository = searchHistoryRepository;
        }
        public async Task<List<ClientProductGetAllDto?>> GetAllAsync(ProductFilterDto filter, CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            int userId = client?.Id ?? 0;

            var result = await _productsRepository.GetAllAsync(userId, filter, token);

            // если юзер что-то искал — сохраняем в историю
            if (!string.IsNullOrWhiteSpace(filter.Search) && userId != 0)
            {
                await _searchHistoryRepository.SaveSearchAsync(userId, filter.Search.Trim(), token);
            }

            return result;
        }
        public async Task<ClientGetProductByIdDto?> GetByIdAsync(int id, CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;

            var product = await _productsRepository.GetByIdAsync(id, token);

            if (product == null)
                throw new Exception("Не нашли товар!");

            if (client != null)
            {
                await _productsRepository.IncrementViewsCountAsync(id, token);
                await _productsRepository.AddViewAsync(new ProductViewModel
                {
                    UserId = client.Id,
                    ProductId = product.Id,
                }, token);
            }
            return product;
        }
        public async Task<List<ClientProductGetAllDto>> GetByCategoryIdAsync(int categoryId, int page, int pageSize, CancellationToken token = default)
        {
            if (categoryId <= 0)
                throw new Exception("Некоректный Id");

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            int userId = client?.Id ?? 0;
            var product = await _productsRepository.GetByCategoryIdAsync(userId, categoryId, page, pageSize, token);
            if (product == null)
                throw new Exception("Товаров нету!");
            await _productsRepository.AddCategoryViewsAsync(userId, categoryId, token);
            return product;
        }
        public async Task<List<ClientProductGetAllDto?>> GetAllProductByShopIdAsync(int shopId, int page, int pageSize, string? search = null, CancellationToken token = default)
        {
            if (shopId <= 0)
                throw new Exception("Некорректный Id магазина");

            var result = await _productsRepository.GetAllByShopIdAsync(shopId, page, pageSize, search, token);
            return result;
        }
    }
}
