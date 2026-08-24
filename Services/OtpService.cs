using MarufMallForShop.Dtos;
using MarufMallForShop.Helpers;
using MarufMallForShop.Interface;
using MarufMallForShop.Models;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Repositories;
using System.Security.Cryptography;

namespace MarufMallForShop.Services
{
    public class OtpService : IOtpService
    {
        private OtpRepository _otpRepository;
        private UserRepository _userRepository;
        public OtpService(OtpRepository otpRepository, UserRepository userRepository)
        {
            _otpRepository = otpRepository;
            _userRepository = userRepository;
        }

        public async Task<ApiResponse> CheckOtp(CreateOtpDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();

            var otp = await _otpRepository.GetLastOtp(dto.PhoneNumber);

            Console.WriteLine($"UtcNow: {DateTime.UtcNow}");
            Console.WriteLine($"ExpiresAt: {otp.ExpiresAt}");
            // 1. проверка времени
            if (DateTime.UtcNow > otp.ExpiresAt)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Код истёк";
                return response;
            }

            // 2. проверка кода
            if (otp.Code != dto.Code)
            {
                otp.AttemptCount++;

                // 🚫 достиг лимита
                if (otp.AttemptCount >= 3)
                {
                    await _otpRepository.BlockOtp(otp.Id); // Status = -1

                    response.Comment = "Неверный код";
                    return response;
                }

                await _otpRepository.UpdateAttempts(otp.Id, otp.AttemptCount);

                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Неверный код";
                return response;
            }

            if (otp.AttemptCount != -1)
            {
                // 3. успех
                otp.Status = OtpStatus.Pending;
                await _otpRepository.UpdateStatus(otp.Id);

                response.Code = ApiErrorCodes.Success;
                response.Comment = "Успешно зарегестрировалис";

                await _userRepository.ChangeIsActive(dto.PhoneNumber);
            }
            return response;
        }
        public async Task<ApiResponse> ResendOtp(ResendOtpDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();

            var lastOtp = await _otpRepository.GetLastOtp(dto.PhoneNumber);

            if (lastOtp == null)
            {
                response.Comment = "OTP не найден";
                return response;
            }

            var secondsPassed = (DateTime.UtcNow - lastOtp.CreatedAt).TotalSeconds;

            if (secondsPassed < 30)
            {
                response.Comment = "Подождите перед повторной отправкой";
                return response;
            }

            // ❌ инвалидируем старый
            await _otpRepository.BlockOtp(lastOtp.Id);

            // 🔢 новый OTP
            var newOtp = new OtpModels
            {
                PhoneNumber = dto.PhoneNumber,
                Code = GenerateOtp(),
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                Status = 0,
                AttemptCount = 0,

            };

            await _otpRepository.CreateOtpAsync(newOtp);

            response.Code = ApiErrorCodes.Success;
            response.Comment = $"{newOtp.Code}";

            return response;
        }
        public async Task<ApiResponse> CreateOtpAsync(string phoneNumber, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            int otpCode = GenerateOtp();

            var otpData = new OtpModels
            {
                PhoneNumber = phoneNumber,
                Code = otpCode,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                Status = OtpStatus.Pending
            };
            var resultOtp = await _otpRepository.CreateOtpAsync(otpData, token);

            if (resultOtp > 0)
            {
                response.Code = ApiErrorCodes.Success;
                response.Comment = $"{otpCode}";
                response.Params.Add(new Param { Name = "Id", Value = resultOtp.ToString() });
            }
            return response;

        }
        private int GenerateOtp()
        {
            return RandomNumberGenerator.GetInt32(10000, 100000);
        }
    }
}
