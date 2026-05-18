using Asp.Versioning;
using MarufMallForShop.Helpers;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;
using MarufMallForShop.Filters;
using MarufMallForShop.Dtos;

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
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<ApiResponse> CreateProduct(
             [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromForm]CreateProductDto dto, CancellationToken token = default) =>
            await _productService.CreateProductAsync(dto, token);
        [HttpGet("get-by-id")]
        [TypeFilter(typeof (CheckClientFilter))]
        public async Task<ProductByIdDto> ProductGetById(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int id, CancellationToken token = default) =>
            await _productService.ProductGetById(id, token);
        [HttpGet("get-all")]
        [TypeFilter(typeof(CheckClientFilter))]
        public async Task<List<ProductGetAllDto>> GetAll(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            CancellationToken token = default) =>
            await _productService.GetAllProductsAsync(page, pageSize, token);
    }
}
