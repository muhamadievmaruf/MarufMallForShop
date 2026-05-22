using MarufMallForShop.Dtos.Catedory;
using MarufMallForShop.Helpers;
using MarufMallForShop.Repositories;
using FluentValidation;
using MarufMallForShop.Dtos;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Models;

namespace MarufMallForShop.Services
{
    public class CategoryService
    {
        private CategoryRepository _categoryRepository;
        private IValidator<CreatedCategoryDto> _createCategoryValidator;
        private IHttpContextAccessor _httpContextAccessor;
        private readonly CloudinaryService _cloudinaryService;
        private FunctionsHelper _functionsHelper;
        private ShopRepository _shopRepository;
        private ShopSessionRepository _shopSessionRepository;
        public CategoryService(CategoryRepository categoryRepository,IValidator<CreatedCategoryDto> createCategoryValidator,
            IHttpContextAccessor httpContextAccessor,FunctionsHelper functionsHelper, CloudinaryService cloudinaryService,
            ShopRepository shopRepository, ShopSessionRepository shopSessionRepository)
        {
            _categoryRepository = categoryRepository;
            _createCategoryValidator = createCategoryValidator;
            _httpContextAccessor = httpContextAccessor;
            _functionsHelper = functionsHelper;
            _cloudinaryService = cloudinaryService;
            _shopRepository = shopRepository;
            _shopSessionRepository = shopSessionRepository;
        }
        public async Task<ApiResponse> CreateCategoryAsync(CreatedCategoryDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;
            var validationResult = _createCategoryValidator.Validate(dto);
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
            if (dto.ImageUrl != null)
            {
                photoUrl = await _cloudinaryService.UploadImageAsync(dto.ImageUrl);
            }
            var model = new CategoriModel
            {
                Name = dto.Name,
                ParentId = dto.ParentId,
                ImageUrl = photoUrl
            };
            int createdCategory = await _categoryRepository.CreatedCategoryAsync(model, token);
            if (createdCategory < 0)
            {
                response.Comment = "Ошибка создания категории";
                return response;
            }
            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешно обновлено";
            return response;
        }
        public async Task<List<GetAllCategoryDto>> GetAllCategoryAsync(CancellationToken token = default)
        {
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                throw new Exception("Пользователь не авторизован");
            }

            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;

            if (shopSession != null)
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            else
                shop = await _shopRepository.GetByOwnerId(client.Id, token);

            if (shop == null)
            {
                throw new Exception ("Магазин не найден");
            }

            bool isOwner = shop.UserId == client.Id;
            bool isEmployee = shopSession != null && shopSession.ShopId == shop.Id;

            if (!isOwner && !isEmployee)
            {
                throw new Exception ("Нет доступа");
            }
            var categories = await _categoryRepository.GetAllAsync(token);
            var lookup = categories.ToDictionary(c => c.Id);
            var roots = new List<GetAllCategoryDto>();

            foreach (var cat in categories)
            {
                if (cat.Children == null)
                    cat.Children = new List<GetAllCategoryDto>();

                if (cat.ParentId.HasValue &&
                    cat.ParentId.Value != 0 &&
                    lookup.TryGetValue(cat.ParentId.Value, out var parent))
                {
                    parent.Children.Add(cat);
                }
                else
                {
                    roots.Add(cat);
                }
            }
            return roots;
        }
        public async Task<List<GetParentIdCategoriesDto>> GetParentIdAsync(CancellationToken token = default)
        {

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                throw new Exception("Пользователь не авторизован");
            }

            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;

            if (shopSession != null)
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            else
                shop = await _shopRepository.GetByOwnerId(client.Id, token);

            if (shop == null)
            {
                throw new Exception("Магазин не найден");
            }

            bool isOwner = shop.UserId == client.Id;
            bool isEmployee = shopSession != null && shopSession.ShopId == shop.Id;

            if (!isOwner && !isEmployee)
            {
                throw new Exception("Нет доступа");
            }
            var categori = await _categoryRepository.GetParentIdAsync(token);
            return categori;
        }
        public async Task<List<GetByParentIdDto>> GetByParentId(int parentId, CancellationToken token = default)
        {


            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                throw new Exception("Пользователь не авторизован");
            }

            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;

            if (shopSession != null)
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            else
                shop = await _shopRepository.GetByOwnerId(client.Id, token);

            if (shop == null)
            {
                throw new Exception("Магазин не найден");
            }

            bool isOwner = shop.UserId == client.Id;
            bool isEmployee = shopSession != null && shopSession.ShopId == shop.Id;

            if (!isOwner && !isEmployee)
            {
                throw new Exception("Нет доступа");
            }
            var categori = await _categoryRepository.GetByParentIdAsync(parentId, token);
            return categori;
        }

    }
}
