using Asp.Versioning;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models.Enums;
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
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<List<string>> GetRecentSearches(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, int limit = 10, CancellationToken token = default)
           => await _searchHistoryService.GetRecentSearchesAsync(limit, token);

        [HttpGet("search-history/popular")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<List<string>> GetPopularSearches(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int limit = 10, CancellationToken token = default)
            => await _searchHistoryService.GetPopularSearchesAsync(limit, token);

        [HttpDelete("search-history")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task DeleteSearch(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, string query, CancellationToken token = default)
            => await _searchHistoryService.DeleteSearchAsync(query, token);

        [HttpDelete("search-history/clear")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task ClearHistory(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, CancellationToken token = default)
            => await _searchHistoryService.ClearHistoryAsync(token);
    }
}
