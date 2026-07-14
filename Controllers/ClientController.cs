
using Asp.Versioning;
using log4net;
using MarufMallForShop.Dtos;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controlers
{
    [ApiController]
    [Route("api/client")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class ClientController : ControllerBase
    {
        private readonly ILog _log;
        private readonly UserService _userService;
        public ClientController(ILog log, UserService userService)
        {
            _userService = userService;
            _log = log; 
        }

        [HttpPost("create-user-for-shop")]
        public async Task<ApiResponse> CreateUser(CreateClientDto dto, CancellationToken token = default) =>
            await _userService.CreateUserAsync(dto, token);
        [HttpPost("create-client")]
        public async Task<ApiResponse> CreateClientAsync(CreateUserDto dto, CancellationToken token = default) =>
            await _userService.CreateClientAsync(dto, token);
        [HttpPost("check-otp-code")]
        public async Task<ApiResponse> CheckOtpAsync(CreateOtpDto dto,CancellationToken token = default) =>
            await _userService.CheckOtp(dto, token);
        [HttpPost("resend-otp")]
        public async Task<ApiResponse> ResendOtpAsync(ResendOtpDto dto, CancellationToken token = default) =>
            await _userService.ResendOtp(dto, token);
        [HttpPost("check-login-password")]
        public async Task<ApiResponse> CheckFroLoginAndPassword(string login, string password, CancellationToken token = default) =>
            await _userService.CheckForLoginAndPassword(login, password, token);
        [HttpPost("create-otp")]
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<ApiResponse> CreateOtpAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            string phoneNumber,
            CancellationToken token = default) =>
            await _userService.CreateOtpAsync(phoneNumber, token);
        [HttpPut("cheng-password")]
        public async Task<ApiResponse> UpdatePasswordAsync(
            [FromBody]UpdateUserShopPasswordDto dto,
            CancellationToken token = default) =>
            await _userService.UpdatePassword(dto, token);
    }
}
