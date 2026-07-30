using MarufMallForShop.Models;
using MarufMallForShop.Repositories.RepositoriesForClients;

namespace MarufMallForShop.Services.ServicesForClients
{
    public class SearchHistoryService
    {
        private readonly SearchHistoryRepository _repository;
        private readonly IHttpContextAccessor _httpContextAccessor;
        public SearchHistoryService(SearchHistoryRepository repository, IHttpContextAccessor httpContextAccessor)
        {
            _repository = repository;
            _httpContextAccessor = httpContextAccessor;
        }
        private int GetUserId()
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            return client?.Id ?? 0;
        }
        public async Task<List<string>> GetRecentSearchesAsync(int limit = 10, CancellationToken token = default)
              => await _repository.GetRecentSearchesAsync(GetUserId(), limit, token);

        public async Task<List<string>> GetPopularSearchesAsync(int limit = 10, CancellationToken token = default)
            => await _repository.GetPopularSearchesAsync(limit, token);

        public async Task DeleteSearchAsync(string query, CancellationToken token = default)
            => await _repository.DeleteSearchAsync(GetUserId(), query, token);

        public async Task ClearHistoryAsync(CancellationToken token = default)
            => await _repository.ClearHistoryAsync(GetUserId(), token);
    }
}
