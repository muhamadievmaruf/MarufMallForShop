using CloudinaryDotNet.Core;
using FluentValidation;
using MarufMallForShop.Dtos;
using MarufMallForShop.Helpers;
using MarufMallForShop.Mappers;
using MarufMallForShop.Models;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Repositories;
using MarufMallForShop.Validators;
using System.Reflection;
using System.Security.Cryptography;
using static System.Net.WebRequestMethods;

namespace MarufMallForShop.Services
{
    public class UserService
    {
        private UserRepository _userRepository;
        private DeviceRepository _deviceRepository;
        private OtpRepository _otpRepository;
        private IValidator<CreateClientDto> _createUserValidator;
        private IValidator<UpdateUserShopPasswordDto> _updateShopUserPasswordValidator;
        private IValidator<CreateUserDto> _createClientValidator;
        private FunctionsHelper _functionsHelper;
        private IHttpContextAccessor _httpContextAccessor;
        public UserService(
             UserRepository userRepository,
             FunctionsHelper functionsHelper,
             IValidator<CreateClientDto> createUserValidator,
             IValidator<UpdateUserShopPasswordDto> updateShopUserPasswordValidator,
             IValidator<CreateUserDto> createClientValidator,
             DeviceRepository deviceRepository,
             OtpRepository otpRepository,
             IHttpContextAccessor httpContextAccessor)
        {
            _createUserValidator = createUserValidator;
            _userRepository = userRepository;
            _functionsHelper = functionsHelper;
            _deviceRepository = deviceRepository;
            _otpRepository = otpRepository;
            _httpContextAccessor = httpContextAccessor;
            _updateShopUserPasswordValidator = updateShopUserPasswordValidator;
            _createClientValidator = createClientValidator;
        }

        public async Task<ApiResponse> CreateUserAsync(CreateClientDto dto, CancellationToken token = default)
        {
            ApiResponse response = new();

            _createUserValidator.ValidateAndThrow(dto);

            dto.PasswordHash = _functionsHelper.GetSHA1String(dto.PasswordHash);

            var user = dto.UserDtoToUserModel();

            var checkUserExist = await _userRepository.GetUserByLogin(dto.Login);
            
            if (checkUserExist)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Такой логин уже занять!";
                return response;
            }

            var checkPhoneNumber = await _userRepository.GetUserByPhoneNumber(dto.PhoneNumber);
            if (checkPhoneNumber)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment ="Такой номер уже занять!";
                return response;
            }
            int userId = await _userRepository.CreateUserAsync(user, token);

            var device = new DeviceModel
            {
                DeviceId = dto.DeviceId,
                HashId = _functionsHelper.ComputeMd5Hash(),
                ClientId = userId,
            };

            string hashIdClinte = device.HashId;

            await _deviceRepository.CreateDeviceAsync(device, dto.PhoneNumber);

            int otpCode = GenerateOtp();

            var otpData = new OtpModels
            {
                PhoneNumber = dto.PhoneNumber,
                Code = otpCode,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                Status = OtpStatus.Pending
            };
            await _otpRepository.CreateOtpAsync(otpData);

            response.Code = ApiErrorCodes.Failed;
            response.Comment = "Пожалюста повторите еще раз";

            if (userId > 0)
            {
                response.Code = ApiErrorCodes.Success;
                response.Comment = $"{otpCode}";
                response.Params.Add(new Param { Name = "Id", Value = userId.ToString() });
                response.Params.Add(new Param { Name = "DeviceId", Value = dto.DeviceId });
                response.Params.Add(new Param { Name = "HashId", Value = hashIdClinte });
            }

            return response;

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
        public async Task<ApiResponse> CheckForLoginAndPassword(string login, string password, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            password = _functionsHelper.GetSHA1String(password);

            var checkuser = await _userRepository.CheckForLoginAndPassword(login, password, token);
            var checkPassword = await _userRepository.CheckForPassword(login, password, token);

            if (checkPassword == false)
            {
                response.Comment = "Пароль неправилный!";
                return response;
            }

            if (checkuser == null)
            {
                response.Comment = "Такого пользователя нету";
                return response;
            }
            var device = await _deviceRepository.GetById(checkuser.Id);
            if (device == null)
            {
                response.Comment = "Устройство не найдено";
                return response;
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешно зашли в свой аккаунт";
            response.Params.Add(new Param { Name = "DeviceId", Value = device.DeviceId });
            response.Params.Add(new Param { Name = "HashId", Value = device.HashId });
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
        public async Task<ApiResponse> UpdatePassword(UpdateUserShopPasswordDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            _updateShopUserPasswordValidator.ValidateAndThrow(dto);

            dto.Password = _functionsHelper.GetSHA1String(dto.Password);
            var result = await _userRepository.UpdatePasswordAsync(dto, token);
            if (result == false)
            {
                response.Comment = "Ошибка обновления пароля";
                return response;
            }
            response.Comment = "Успешно обновлено";
            response.Code = ApiErrorCodes.Success;
            return response;

        }
        public async Task<ApiResponse> CreateClientAsync(CreateUserDto dto, CancellationToken token = default)
        {
            ApiResponse response = new();

            _createClientValidator.ValidateAndThrow(dto);

            var checkPhoneNumber = await _userRepository.GetUserByPhoneNumber(dto.PhoneNumber);
            if (checkPhoneNumber)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Такой номер уже занять!";
                return response;
            }
            var model = new UserModel
            {
                PhoneNumber = dto.PhoneNumber,
            };
            int userId = await _userRepository.CreateClientAsync(model, token);

            var device = new DeviceModel
            {
                DeviceId = dto.DeviceId,
                HashId = _functionsHelper.ComputeMd5Hash(),
                ClientId = userId,
            };

            string hashIdClinte = device.HashId;

            await _deviceRepository.CreateDeviceAsync(device, dto.PhoneNumber);

            int otpCode = GenerateOtp();

            var otpData = new OtpModels
            {
                PhoneNumber = dto.PhoneNumber,
                Code = otpCode,
                ExpiresAt = DateTime.UtcNow.AddMinutes(10),
                Status = OtpStatus.Pending
            };
            await _otpRepository.CreateOtpAsync(otpData);

            response.Code = ApiErrorCodes.Failed;
            response.Comment = "Пожалюста повторите еще раз";

            if (userId > 0)
            {
                response.Code = ApiErrorCodes.Success;
                response.Comment = $"{otpCode}";
                response.Params.Add(new Param { Name = "Id", Value = userId.ToString() });
                response.Params.Add(new Param { Name = "DeviceId", Value = dto.DeviceId });
                response.Params.Add(new Param { Name = "HashId", Value = hashIdClinte });
            }

            return response;

        }
        public async Task<UserModel?> CheckClientAsync(string deviceId,string hash)
        {
            if (string.IsNullOrEmpty(deviceId) || string.IsNullOrEmpty(hash)) return null;

            return await _deviceRepository.CheckClientAsync(deviceId, hash);
        }

        private int GenerateOtp()
        {
            return RandomNumberGenerator.GetInt32(10000, 100000);
        }

    }
}
