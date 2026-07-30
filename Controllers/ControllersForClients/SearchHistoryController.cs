using Asp.Versioning;
using MarufMallForShop.Helpers;
using MarufMallForShop.Services.ServicesForClients;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers.ControllersForClients
{
    [ApiController]
    [Route("api/search-history")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class SearchHistoryController : ControllerBase
    {
        private SearchHistoryService _searchHistoryService;
        public SearchHistoryController (SearchHistoryService searchHistoryService)
        {
            _searchHistoryService = searchHistoryService;
        }
        [HttpGet("search-history/recent")]
        public async Task<List<string>> GetRecentSearches(int limit = 10, CancellationToken token = default)
           => await _searchHistoryService.GetRecentSearchesAsync(limit, token);

        [HttpGet("search-history/popular")]
        public async Task<List<string>> GetPopularSearches(int limit = 10, CancellationToken token = default)
            => await _searchHistoryService.GetPopularSearchesAsync(limit, token);

        [HttpDelete("search-history")]
        public async Task DeleteSearch(string query, CancellationToken token = default)
            => await _searchHistoryService.DeleteSearchAsync(query, token);

        [HttpDelete("search-history/clear")]
        public async Task ClearHistory(CancellationToken token = default)
            => await _searchHistoryService.ClearHistoryAsync(token);
    }
}
