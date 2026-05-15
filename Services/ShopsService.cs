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
            await _shopRepository.CreateShopAsync(shop);

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Магазин создан успешно";
            return response;
        }
        public async Task<ApiResponse> CheckByLoginAndPassword(string login, string password, string hashId, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var shop = await _shopRepository.GetByLoginAsync(login);
            if (shop == null)
            {
                response.Comment = "Такого логина нету";
                return response;
            }

            var passwordHash = _functionsHelper.GetSHA1String(password);
            if (shop.Password != passwordHash)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Неверный пароль";
                return response;
            }
            var Device = await _deviceRepository.GetByAlltHashId(hashId);
            var session = new ShopSessionModel
            {
                ShopId = shop.Id,
                DeviceId = Device.DeviceId,
                HashId = Device.HashId,
            };
            await _shopSessionRepository.CreateShopSessionAsync(session);

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешный вход";
            return response;
        }
        public async Task<ShopDtoByGet> GetByIdShop( CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            var shop = await _shopRepository.GetById(client.Id);
            if (shop == null)
            {
                throw new Exception("Магазин не найден");
            }

            var getShop = new ShopDtoByGet
            {
                Id = shop.Id,
                Name = shop.Name,
                Description = shop.Description,
                Address = shop.Address,
                PhotoUrl = shop.PhotoUrl
            };
            return getShop;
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

            var shop = await _shopRepository.GetById(client.Id, token);

            if (shop == null)
            {
                response.Comment = "Магазин не найден";
                return response;
            }

            Console.WriteLine($"ShopUserId: {shop.UserId}");
            Console.WriteLine($"ClientId: {client.Id}");

            if (shop.UserId != client.Id)
            {
                response.Comment = "Нет доступа";
                return response;
            }
            var model = dto.UpdateShopDtoToShopModel();

            bool updated = await _shopRepository.UpdateShopAsync(model, token);

            if (!updated)
            {
                response.Comment = "Ошибка";
                return response;
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешно обновлено";
            return response;
        }
    }
}
