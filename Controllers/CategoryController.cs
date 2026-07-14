using Asp.Versioning;
using MarufMallForShop.Dtos;
using MarufMallForShop.Dtos.Catedory;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers
{

    [ApiController]
    [Route("api/shop/category")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class CategoryController : ControllerBase
    {
        private CategoryService _categoryService;
        public CategoryController(CategoryService categoryService)
        {
            _categoryService = categoryService;
        }
        [HttpPost("create-category")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<ApiResponse> CreateCategoryAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            [FromForm]CreatedCategoryDto dto,
            CancellationToken token = default) =>
            await _categoryService.CreateCategoryAsync(dto , token);
        [HttpGet("get-all")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<List<GetAllCategoryDto>> GetAllAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            CancellationToken token = default) =>
            await _categoryService.GetAllCategoryAsync(token);
        [HttpGet("get-parent-id")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<List<GetParentIdCategoriesDto>> GetParentIdAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            CancellationToken token = default) =>
            await _categoryService.GetParentIdAsync(token);
        [HttpGet("get-by-parent-id")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Shop })]
        public async Task<List<GetByParentIdDto>> GetByParentId(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            int parentId,
            CancellationToken token = default) =>
            await _categoryService.GetByParentId(parentId, token);
    }
}
