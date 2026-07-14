using Asp.Versioning;
using MarufMallForShop.Dtos.DtosForClients.CategoryDtos;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Services.ServicesForClients;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers.ControllersForClients
{
    [ApiController]
    [Route("api/client/category")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class CategoryController : ControllerBase
    {
        private CategoriesServise _categoryServise;
        public CategoryController(CategoriesServise categoryServise)
        {
            _categoryServise = categoryServise;
        }
        [HttpGet("get-all-category")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<List<ClientGetCategoryDto?>> GetAllCategoryAsync(
            [FromHeader(Name = "DeviceId")] string? deviceId,
            [FromHeader(Name = "HashCode")] string? hashId,
            CancellationToken token = default) =>
            await _categoryServise.GetAllCategoryAsync(token);
        [HttpGet("get-by-parent-id")]
        [TypeFilter(typeof(CheckClientFilter), Arguments = new object[] { UserRole.Client })]
        public async Task<ClientGetByParentIdDto?> GetByParentId(
        [FromHeader(Name = "DeviceId")] string? deviceId,
        [FromHeader(Name = "HashCode")] string? hashId,
        int parentId, CancellationToken token = default) =>
        await _categoryServise.GetByParentIdAsync(parentId, token);
    }
}
