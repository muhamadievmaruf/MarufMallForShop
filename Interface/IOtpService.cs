using MarufMallForShop.Dtos;

namespace MarufMallForShop.Interface
{
    public interface IOtpService
    {
        Task<ApiResponse> CheckOtp(CreateOtpDto dto, CancellationToken token = default);
        Task<ApiResponse> ResendOtp(ResendOtpDto dto, CancellationToken token = default);
        Task<ApiResponse> CreateOtpAsync(string phoneNumber, CancellationToken token = default);
    }
}
