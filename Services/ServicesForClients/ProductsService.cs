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
        public async Task<ProductSearchResultDto> GetAllAsync(ProductFilterDto filter, CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            int userId = client?.Id ?? 0;

            // сначала обычный, строгий поиск
            var result = await _productsRepository.GetAllAsync(userId, filter, similarityThreshold: 0.2, token);

            bool isFallback = false;

            // если пусто и был поисковый запрос — пробуем более мягкий порог
            if (result.Count == 0 && !string.IsNullOrWhiteSpace(filter.Search))
            {
                result = await _productsRepository.GetAllAsync(userId, filter, similarityThreshold: 0.1, token);
                isFallback = result.Count > 0;
            }

            // сохраняем историю поиска, как договаривались раньше
            if (!string.IsNullOrWhiteSpace(filter.Search) && userId != 0)
            {
                await _searchHistoryRepository.SaveSearchAsync(userId, filter.Search.Trim(), token);
            }

            return new ProductSearchResultDto
            {
                Items = result,
                IsFallback = isFallback
            };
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
        public async Task<List<string>> GetSuggestionsAsync(string query, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(query))
                return new List<string>();

            return await _productsRepository.GetSuggestionsAsync(query, token);
        }
    }
}
