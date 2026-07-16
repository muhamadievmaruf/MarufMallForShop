using FluentValidation;
using MarufMallForShop.Dtos;
using MarufMallForShop.Helpers;
using MarufMallForShop.Mappers;
using MarufMallForShop.Models;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Repositories;

namespace MarufMallForShop.Services
{
    public class ShopsService
    {
        private ShopRepository _shopRepository;
        private DeviceRepository _deviceRepository;
        private IValidator<CreateShopsDto> _createShopValidator;
        private IValidator<UpdateShopDto> _updateShopValidator;
        private FunctionsHelper _functionsHelper;
        private ShopSessionRepository _shopSessionRepository;
        private IHttpContextAccessor _httpContextAccessor;
        private readonly CloudinaryService _cloudinaryService;

        public ShopsService(ShopRepository shopRepository, IValidator<CreateShopsDto> createShopValidator,
            FunctionsHelper functionsHelper, DeviceRepository deviceRepository,ShopSessionRepository shopSessionRepository, 
            IHttpContextAccessor httpContextAccessor,IValidator<UpdateShopDto> updateShopValidator,
            CloudinaryService cloudinaryService)
        {
            _shopRepository = shopRepository;
            _createShopValidator = createShopValidator;
            _functionsHelper = functionsHelper;
            _deviceRepository = deviceRepository;
            _shopSessionRepository = shopSessionRepository;
            _httpContextAccessor = httpContextAccessor;
            _updateShopValidator = updateShopValidator;
            _cloudinaryService = cloudinaryService;
        }
        public async Task<ApiResponse> CreateShopAsync(CreateShopsDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;
            var validationResult = _createShopValidator.Validate(dto);
            if (!validationResult.IsValid)
            {
                response.Comment = validationResult.Errors.First().ErrorMessage;
                return response;
            }

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }

            var hasShop = await _shopRepository.CheckUserId(client.Id);
            if (hasShop)
            {
                response.Comment = "У вас уже есть магазин";
                return response;
            }

            var loginExist = await _shopRepository.GetByLogin(dto.Login);
            if (loginExist == true)
            {
                response.Comment = "Такой логин уже есть";
                return response;
            }

            // Загружаем фото в Cloudinary
            string photoUrl = null;
            if (dto.Photo != null)
            {
                photoUrl = await _cloudinaryService.UploadImageAsync(dto.Photo);
            }

            var shop = dto.ShopDtoToShopModel();
            shop.UserId = client.Id;
            shop.Password = _functionsHelper.GetSHA1String(dto.Password);
            shop.PhotoUrl = photoUrl; // ← сохраняем URL из Cloudinary
            shop.PhoneNumber = dto.PhoneNumber;
            shop.City = dto.City;
            shop.WorkingHours = string.IsNullOrWhiteSpace(dto.WorkingHours) ? null : dto.WorkingHours;

            await _shopRepository.CreateShopAsync(shop);

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Магазин создан успешно";
            return response;
        }
        public async Task<ApiResponse> CheckByLoginAndPassword(CheckShopDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }

            var shop = await _shopRepository.GetByLoginAsync(dto.Login);
            if (shop == null)
            {
                response.Comment = "Такого логина нету";
                return response;
            }

            var passwordHash = _functionsHelper.GetSHA1String(dto.Password);
            if (shop.Password != passwordHash)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Неверный пароль";
                return response;
            }

            var device = await _deviceRepository.GetById(client.Id);
            if (device == null)
            {
                response.Comment = "Устройство не найдено";
                return response;
            }

            // удаляем старую сессию с этого устройства, чтобы не плодить дубли
            await _shopSessionRepository.DeleteByDeviceIdAsync(client.Id);

            var session = new ShopSessionModel
            {
                ShopId = shop.Id,
                DeviceId = client.Id,
                Device = device.DeviceId,
                HashId = device.HashId,
                ExpiresAt = DateTime.UtcNow.AddDays(30)
            };
            await _shopSessionRepository.CreateShopSessionAsync(session);

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешный вход";
            response.Params.Add(new Param { Name = "DeviceId", Value = device.DeviceId });
            response.Params.Add(new Param { Name = "HashId", Value = device.HashId });
            return response;
        }
        public async Task<ShopDtoByGet> GetByIdShop(CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
                throw new Exception("Пользователь не авторизован");

            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;

            if (shopSession != null)
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            else
                shop = await _shopRepository.GetByOwnerId(client.Id, token);

            if (shop == null)
                throw new Exception("Магазин не найден");

            return new ShopDtoByGet
            {
                Id = shop.Id,
                Name = shop.Name,
                Description = shop.Description,
                Address = shop.Address,
                PhotoUrl = shop.PhotoUrl,
                Latitude = shop.Latitude,
                Longitude = shop.Longitude,
                PhoneNumber = shop.PhoneNumber,
                City = shop.City,
                WorkingHours = shop.WorkingHours
            };
        }
        public async Task<ApiResponse> UpdateShopById(UpdateShopDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;
            await _updateShopValidator.ValidateAndThrowAsync(dto, token);

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }

            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;

            if (shopSession != null)
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            else
                shop = await _shopRepository.GetByOwnerId(client.Id, token);

            if (shop == null)
            {
                response.Comment = "Магазин не найден";
                return response;
            }

            bool isOwner = shop.UserId == client.Id;
            bool isEmployee = shopSession != null && shopSession.ShopId == shop.Id;

            if (!isOwner && !isEmployee)
            {
                response.Comment = "Нет доступа";
                return response;
            }

            string photoUrl = null;
            if (dto.Photo != null)
            {
                photoUrl = await _cloudinaryService.UploadImageAsync(dto.Photo);
            }
            var model = new ShopsModel
            {
                Id = shop.Id,
                Name = dto.Name,
                Description = dto.Description,
                Address = dto.Address,
                PhotoUrl = photoUrl,
                Latitude = dto.Latitude,
                Longitude = dto.Longitude,
                PhoneNumber = dto.PhoneNumber,
                City = dto.City,
                WorkingHours = string.IsNullOrWhiteSpace(dto.WorkingHours) ? null : dto.WorkingHours
            };

            bool updated = await _shopRepository.UpdateShopAsync(model, token);
            if (!updated)
            {
                response.Comment = "Ошибка обновления";
                return response;
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешно обновлено";
            return response;
        }
    }
}
