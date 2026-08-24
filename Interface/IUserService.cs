using MarufMallForShop.Dtos;
using MarufMallForShop.Models;

namespace MarufMallForShop.Interface
{
    public interface IUserService
    {
        Task<ApiResponse> CreateUserAsync(CreateClientDto dto, CancellationToken token = default);
        Task<ApiResponse> CheckForLoginAndPassword(string login, string password, CancellationToken token = default);
        Task<ApiResponse> UpdatePassword(UpdateUserShopPasswordDto dto, CancellationToken token = default);
        Task<ApiResponse> CreateClientAsync(CreateUserDto dto, CancellationToken token = default);
        Task<UserModel?> CheckClientAsync(string deviceId, string hash);
    }
}
