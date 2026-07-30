using Asp.Versioning;
using MarufMallForShop.Dtos.DtosForClients.ProductsDto;
using MarufMallForShop.Dtos.ProductCategoryDto;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Services;
using MarufMallForShop.Services.ServicesForClients;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForClients.Controllers
{
    [ApiController]
    [Route("api/client/products")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class ProductsController : ControllerBase    
    {
        private ProductsService _productService;
        public ProductsController(ProductsService productService)
        {
            _productService = productService;
        }
        [HttpGet("get-all")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<ProductSearchResultDto> GetAllAsync(
       [FromHeader(Name = "DeviceId")] string? deviceId,
       [FromHeader(Name = "HashCode")] string? hashId,
       [FromQuery] ProductFilterDto filter,
       CancellationToken token)
        {
            return await _productService.GetAllAsync(filter, token);
        }
        [HttpGet("get-by-id{id}")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<ClientGetProductByIdDto?> GetByIdAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int id, CancellationToken token = default) =>
            await _productService.GetByIdAsync(id, token);
        [HttpGet("get-by-category-id")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<List<ClientProductGetAllDto?>> GetByCategoryIdAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId, 
            int categoryId, int page = 1, int pageSize = 20, CancellationToken token = default) =>
            await _productService.GetByCategoryIdAsync(categoryId, page, pageSize, token);
        [HttpGet("get-all-products-by-shop-id")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<List<ClientProductGetAllDto?>> GetAllProductsByShopIdAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int shopId, int page, int pageSize, string? search = null, CancellationToken token = default) =>
            await _productService.GetAllProductByShopIdAsync(shopId, page = 1, pageSize = 20, search, token);
        [HttpGet("suggestions")]
        public async Task<List<string>> GetSuggestions(string query, CancellationToken token = default)
              => await _productService.GetSuggestionsAsync(query, token);
    }
}
