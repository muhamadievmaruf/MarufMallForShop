using MarufMallForShop.Dtos;
using MarufMallForShop.Dtos.DtosForClients.BookmarksDtos;
using MarufMallForShop.Models;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Repositories.RepositoriesForClients;

namespace MarufMallForShop.Services.ServicesForClients
{
    public class BookmarksService
    {
        private BookmarksRepository _bookmarksRepository;
        private IHttpContextAccessor _httpContextAccessor;
        public BookmarksService(BookmarksRepository bookmarksRepository, IHttpContextAccessor httpContextAccessor)
        {
            _bookmarksRepository = bookmarksRepository;
            _httpContextAccessor = httpContextAccessor;
        }
        public async Task<ApiResponse> CreateBokmarksAsync(int productId, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            int userId = client?.Id ?? 0;

            var chekBookmarks = await _bookmarksRepository.CheckByProductIdAsync(productId, userId, token);
            if (chekBookmarks == true)
            {
                response.Comment = "Сохраненно!";
                return response;
            }
            var result = await _bookmarksRepository.CreateBookmarksAsync(userId, productId, token);
            if (result <= 0)
            {
                response.Comment = "Не получилось сохранить в избраное";
                return response;
            }
            response.Comment = "Успешно";
            response.Code = ApiErrorCodes.Success;
            return response;
        }
        public async Task<List<ClientGetBookmarksDto?>> GetAllBookmarksAsync(CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            int userId = client?.Id ?? 0;

            var result = await _bookmarksRepository.GetBookmarksAsync(userId, token);
            if (!result.Any())
                throw new Exception("Избранное пусто");
            return result;
        }
        public async Task<ApiResponse> DeleteBookmarksAsync(int id, CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            int userId = client?.Id ?? 0;

            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            if (id <= 0)
            {
                response.Comment = "Id не можеть быть 0 или -0";
                return response;
            }
            var result = await _bookmarksRepository.DeleteBookmarksAsync(id, userId, token);
            if (result == false)
            {
                response.Comment = "Не удалось удалить";
                return response;
            }
            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешно удаленно";
            return response;
        }
    }
}
