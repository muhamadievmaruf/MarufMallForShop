using Asp.Versioning;
using MarufMallForShop.Dtos;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers
{

    [ApiController]
    [Route("api/product")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class ProductController : ControllerBase
    {
        private ProductService _productService;
        public ProductController(ProductService productService)
        {
            _productService = productService;
        }
        [HttpPost("create-product")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> CreateProduct(
             [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromForm]CreateProductDto dto, CancellationToken token = default) =>
            await _productService.CreateProductAsync(dto, token);
        [HttpGet("get-by-id")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ProductByIdDto> ProductGetById(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int id, CancellationToken token = default) =>
            await _productService.ProductGetById(id, token);
        [HttpGet("get-all")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<List<ProductGetAllDto>> GetAll(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken token = default) =>
            await _productService.GetAllProductsAsync(page, pageSize, token);
        [HttpPut("update-product")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> UpdateProductAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            UpdateProductDto dto,
            CancellationToken token = default) =>
            await _productService.UpdateProductAsync(dto, token);
        [HttpPut("update-product-photos")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> UpdateProductPhotosAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            UpdateProductPhotosDto dto,
            CancellationToken token = default) =>
            await _productService.UpdateProductPhotosAsync(dto, token);
        [HttpPut("update-product-sizes")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> UpdateProductSizeAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromBody]UpdateProductSizesDto dto,
            CancellationToken token = default) =>
            await _productService.UpdateProductSizeAsync(dto, token);
        [HttpPut("update-product-colors")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> UpdateProductColorAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromBody]UpdateProductColorsDto dto,
            CancellationToken token = default) =>
            await _productService.UpdateProductColorAsync(dto, token);
        [HttpDelete("delete-product")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> DeleteProductAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int productId,
            CancellationToken token = default) =>
            await _productService.DeleteProductAsync(productId, token);

    }
}
