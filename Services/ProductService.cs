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
        private IHttpContextAccessor _httpContextAccessor;
        private ShopSessionRepository _shopSessionRepository;
        private readonly CloudinaryService _cloudinaryService;
        public ProductService(ProductRepository productRepository, IValidator<CreateProductDto> createProductValidator, 
            IHttpContextAccessor httpContextAccessor, ShopRepository shopRepository,ShopSessionRepository shopSessionRepository,
            CloudinaryService cloudinaryService)
        {
            _productRepository = productRepository;
            _createProductValidator = createProductValidator;
            _httpContextAccessor = httpContextAccessor;
            _shopRepository = shopRepository;
            _shopSessionRepository = shopSessionRepository;
            _cloudinaryService = cloudinaryService;
        }
        public async Task<ApiResponse> CreateProductAsync(CreateProductDto dto, CancellationToken token = default)
        {
            var response = new ApiResponse();
            response.Code = ApiErrorCodes.Failed;


            _createProductValidator.ValidateAndThrow(dto);
            var client = _httpContextAccessor.HttpContext?.Items["client"] as UserModel;
            var shopSession = await _shopSessionRepository.GetId(client.Id);
            var shop = await _shopRepository.GetById(client.Id,shopSession.ShopId);
            if (shop == null)
            {
                response.Comment = "Магазин не найдень";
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

            return new ProductByIdDto
            {
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Discount = product.Discount,
                IsDiscount = product.IsDiscount,
                Photos = productPhoto.Select(x => x.PhotoUrl).ToList(),
                Sizes = productSize.Select(x => x.Size).ToList(),
                Colors = productColor.Select(x => x.Color).ToList()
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
            return products;
        }
    }
}
