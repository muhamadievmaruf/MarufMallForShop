using MarufMallForShop.Filters;
using Asp.Versioning;
using MarufMallForShop.Helpers;
using Microsoft.AspNetCore.Mvc;
using MarufMallForShop.Dtos;
using MarufMallForShop.Services.ServicesForClients;
using MarufMallForShop.Dtos.DtosForClients.BookmarksDtos;

namespace MarufMallForShop.Controllers.ControllersForClients
{
    [ApiController]
    [Route("api/bookmarks")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class BookmarksController
    {
        private BookmarksService _bookmarksService;
        public BookmarksController(BookmarksService bookmarksService)
        {
            _bookmarksService = bookmarksService;
        }
        [HttpPost("add-favorite")]
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<ApiResponse> AddBookmarksAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, 
            int productId, CancellationToken token = default) =>
            await _bookmarksService.CreateBokmarksAsync(productId, token);
        [HttpGet("get-favorite")]
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<List<ClientGetBookmarksDto?>> GetAllBookmarksAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, 
            CancellationToken token = default) =>
            await _bookmarksService.GetAllBookmarksAsync(token);
        [HttpDelete("delete-by-id{id}")]
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<ApiResponse> DeleteBookmarksAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, 
            int id, CancellationToken token = default) =>
            await _bookmarksService.DeleteBookmarksAsync(id, token);
    }
}
