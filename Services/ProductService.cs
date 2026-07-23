using FluentValidation;
using MarufMallForShop.Dtos;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Repositories;

namespace MarufMallForShop.Services
{
    public class ProductService
    {
        private ProductRepository _productRepository;
        private ShopRepository _shopRepository;
        private IValidator<CreateProductDto> _createProductValidator;
        private IValidator<UpdateProductDto> _updateProductValidator;
        private IHttpContextAccessor _httpContextAccessor;
        private ShopSessionRepository _shopSessionRepository;
        private readonly CloudinaryService _cloudinaryService;
        private ProductCategoryRepository _productCategoryRepository;
        private CategoryRepository _categoryRepository;
        public ProductService(ProductRepository productRepository, IValidator<CreateProductDto> createProductValidator, 
            IHttpContextAccessor httpContextAccessor, ShopRepository shopRepository,ShopSessionRepository shopSessionRepository,
            CloudinaryService cloudinaryService,IValidator<UpdateProductDto> updateProductValidator,
            ProductCategoryRepository productCategoryRepository, CategoryRepository categoryRepository)
        {
            _productRepository = productRepository;
            _createProductValidator = createProductValidator;
            _httpContextAccessor = httpContextAccessor;
            _shopRepository = shopRepository;
            _shopSessionRepository = shopSessionRepository;
            _cloudinaryService = cloudinaryService;
            _updateProductValidator = updateProductValidator;
            _productCategoryRepository = productCategoryRepository;
            _categoryRepository = categoryRepository;
        }
        public async Task<ApiResponse> CreateProductAsync(CreateProductDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;
            _createProductValidator.ValidateAndThrow(dto);

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;

            if (client == null)
            {
                response.Comment = "Не авторизован";
                return response;
            }

            // Сначала проверяем — владелец ли клиент. Если да, берём shopId прямо из его магазина.
            var ownedShop = await _shopRepository.GetByOwnerId(client.Id, token);

            int shopId;

            if (ownedShop != null)
            {
                shopId = ownedShop.Id;
            }
            else
            {
                // Не владелец — проверяем, есть ли активная сессия работника
                var shopSessionModel = await _shopSessionRepository.CheckShopSessionAsync(client.Id);
                if (shopSessionModel == false)
                {
                    response.Comment = "Сессия магазина не найдена";
                    return response;
                }

                var shopSession = await _shopSessionRepository.GetId(client.Id);
                if (shopSession == null)
                {
                    response.Comment = "Сессия магазина не найдена";
                    return response;
                }

                shopId = shopSession.ShopId;
            }

            var shop = await _shopRepository.GetByIdOnly(shopId, token);
            if (shop == null)
            {
                response.Comment = "Магазин не найден";
                return response;
            }

            var productModel = new ProductModel
            {
                ShopId = shop.Id,
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                IsActive = true,
            };

            var productId = await _productRepository.CreateProductsAsync(productModel);

            foreach (var color in dto.Colors)
            {
                await _productRepository.CreateProductColor(new ProductColorModel
                {
                    ProductId = productId,
                    Color = color
                }, token);
            }

            bool isFirst = true;
            foreach (var photo in dto.Photos)
            {
                string photoUrl = await _cloudinaryService.UploadImageAsync(photo);
                await _productRepository.CreateProductPhotos(new ProductPhotosModel
                {
                    ProductId = productId,
                    PhotoUrl = photoUrl,
                    IsMain = isFirst
                }, token);
                isFirst = false;
            }

            // Размеры
            foreach (var size in dto.Sizes)
            {
                await _productRepository.CreateProductSize(new ProductSizesModel
                {
                    ProductId = productId,
                    Size = size
                }, token);
            }

            foreach (var categoryId in dto.CategoryId)
            {
                await _productCategoryRepository.CreateProductCategoryAsync(new ProductsCategoryModel
                {
                    ProductId = productId,
                    CategoryId = categoryId,
                });
            }

            response.Comment = "Успешно!";
            response.Code = ApiErrorCodes.Success;
            return response;
        }
        public async Task<ProductByIdDto> ProductGetById(int id, CancellationToken token = default)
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

            var product = await _productRepository.ProductGetById(id, shop.Id);
            if (product == null)
                throw new Exception("Такого товара нету");

            var productPhoto = await _productRepository.ProductPhotoGetById(id);
            var productColor = await _productRepository.ProductColorGetById(id);
            var productSize = await _productRepository.ProductSizeGetById(id);
            var productCategori = await _productCategoryRepository.GetByProductId(product.Id);

            int? subcategoryId = null;
            string? subcategoryName = null;
            int? categoryId = null;
            string? categoryName = null;

            if (productCategori != null)
            {
                var category = await _categoryRepository.GetById(productCategori.CategoryId);
                if (category != null)
                {
                    subcategoryId = category.Id;
                    subcategoryName = category.Name;
                    categoryId = category.ParentId;
                    categoryName = await _categoryRepository.GetNameById(category.ParentId);
                }
            }

            return new ProductByIdDto
            {
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Discount = product.Discount,
                IsDiscount = product.IsDiscount,
                SubcategoryId = subcategoryId,
                SubcategoryName = subcategoryName,
                CategoryId = categoryId,
                CategoryName = categoryName,
                Photos = productPhoto.Select(x => new ProductPhotoDto
                {
                    Id = x.Id,
                    PhotoUrl = x.PhotoUrl,
                    IsMain = x.IsMain
                }).ToList(),
                Sizes = productSize.Select(x => new ProductSizeDto
                {
                    Id = x.Id,
                    Size = x.Size
                }).ToList(),
                Colors = productColor.Select(x => new ProductColorDto
                {
                    Id = x.Id,
                    Color = x.Color
                }).ToList()
            };
        }
        public async Task<List<ProductGetAllDto>> GetAllProductsAsync(int page, int pageSize, CancellationToken token = default)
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
                throw new KeyNotFoundException("Магазин не найден");

            var products = await _productRepository.ProductGetAll(shop.Id, page, pageSize, token);

            foreach (var product in products)
            {
                var productCategory = await _productCategoryRepository.GetByProductId(product.Id);
                if (productCategory != null)
                {
                    var subcategory = await _categoryRepository.GetById(productCategory.CategoryId);
                    if (subcategory != null)
                    {
                        product.CategoryId = subcategory.ParentId;
                        product.CategoryName = await _categoryRepository.GetNameById(subcategory.ParentId);
                        product.SubcategoryId = subcategory.Id;
                        product.SubcategoryName = subcategory.Name;
                    }
                }
            }
            return products;
        }
        public async Task<ApiResponse> UpdateProductAsync(UpdateProductDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;
            await _updateProductValidator.ValidateAndThrowAsync(dto, token);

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

            var model = new ProductModel
            {
                Id = dto.Id,
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                Discount = dto.Discount,
            };

            bool updated = await _productRepository.UpdateProductAsync(model, token);
            if (!updated)
            {
                response.Comment = "Ошибка обновления";
                return response;
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Успешно обновлено";
            return response;
        }
        public async Task<ApiResponse> UpdateProductPhotosAsync(UpdateProductPhotosDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }
            
            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;
            if (shopSession != null)
            {
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            }
            else
            {
                shop = await _shopRepository.GetByOwnerId(client.Id, token);
            }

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

            var allPhotos = await _productRepository.ProductPhotoGetById(dto.ProductId);
            var existingIds = dto.ExistingPhotoIds ?? new List<int>();
            bool hasMain = allPhotos.Any(x => x.IsMain && existingIds.Contains(x.Id));

            // Удалить фото которых нет в ExistingPhotoIds
            await _productRepository.DeletePhotosExceptAsync(dto.ProductId, dto.ExistingPhotoIds, token);

            // Добавить новые фото
            if (dto.NewPhotos != null && dto.NewPhotos.Any())
            {
                bool isFirst = !hasMain;
                foreach (var photo in dto.NewPhotos)
                {
                    string photoUrl = await _cloudinaryService.UploadImageAsync(photo);
                    await _productRepository.CreateProductPhotos(new ProductPhotosModel
                    {
                        ProductId = dto.ProductId,
                        PhotoUrl = photoUrl,
                        IsMain = isFirst
                    }, token);
                    isFirst = false;
                }
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Фото обновлены";
            return response;
        }
        public async Task<ApiResponse> UpdateProductSizeAsync(UpdateProductSizesDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }
            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;
            if (shopSession != null)
            {
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            }
            else
            {
                shop = await _shopRepository.GetByOwnerId(client.Id, token);
            }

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
            await _productRepository.DeleteSizesExceptAsync(dto.ProductId, dto.ExistingSizeIds, token);
            // Добавить новые фото
            if (dto.Sizes != null && dto.Sizes.Any())
            {
                foreach (var size in dto.Sizes)
                {
                    await _productRepository.CreateProductSize(new ProductSizesModel
                    {
                        ProductId = dto.ProductId,
                        Size = size
                    }, token);
                }
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Размеры обновлены";
            return response;
        }
        public async Task<ApiResponse> UpdateProductColorAsync(UpdateProductColorsDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }
            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;
            if (shopSession != null)
            {
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            }
            else
            {
                shop = await _shopRepository.GetByOwnerId(client.Id, token);
            }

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
            await _productRepository.DeleteColorsExceptAsync(
                    dto.ProductId,
                    dto.ExistingColorsIds ?? new List<int>(),
                    token);
            // Добавить новые фото
            if (dto.Colors != null && dto.Colors.Any())
            {
                foreach (var color in dto.Colors)
                {
                    await _productRepository.CreateProductColor(new ProductColorModel
                    {
                        ProductId = dto.ProductId,
                        Color = color
                    }, token);
                }
            }

            response.Code = ApiErrorCodes.Success;
            response.Comment = "Цвета обновлены";
            return response;
        }
        public async Task<ApiResponse> DeleteProductAsync(int productId, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;

            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            if (client == null)
            {
                response.Comment = "Пользователь не авторизован";
                return response;
            }
            var shopSession = await _shopSessionRepository.GetId(client.Id);
            ShopsModel? shop;
            if (shopSession != null)
            {
                shop = await _shopRepository.GetByIdOnly(shopSession.ShopId, token);
            }
            else
            {
                shop = await _shopRepository.GetByOwnerId(client.Id, token);
            }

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
            await _productRepository.DeleteProductAsync(productId, token);
            await _productRepository.DeleteProductColor(productId, token);
            await _productRepository.DeleteProductPhoto(productId, token);
            await _productRepository.DeleteProductSize(productId, token);
            response.Code = ApiErrorCodes.Success;
            response.Comment = "Продукт удален!";
            return response;

        }
    }
}
