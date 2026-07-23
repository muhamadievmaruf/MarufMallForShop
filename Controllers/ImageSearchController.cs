using Asp.Versioning;
using MarufMallForShop.Dtos.ImageSearch;
using MarufMallForShop.Helpers;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers
{
    [ApiController]
    [Route("api/image-search")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class ImageSearchController : ControllerBase
    {
        private readonly ImageSearchService _imageSearchService;

        public ImageSearchController(ImageSearchService imageSearchService)
        {
            _imageSearchService = imageSearchService;
        }

        [HttpPost("search")]
        [Consumes("multipart/form-data")]
        [RequestSizeLimit(10 * 1024 * 1024)]
        public async Task<ActionResult<List<ImageSearchResultDto>>> Search(
            [FromForm] ImageSearchRequestDto dto,
            CancellationToken token = default)
        {
            try
            {
                var result = await _imageSearchService.SearchAsync(dto, token);
                return Ok(result);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        // Heavy operation: downloads and processes every unindexed product photo.
        // Restrict to admins so it can't be triggered by arbitrary callers.
        [HttpPost("rebuild-index")]
        public async Task<ActionResult<RebuildIndexResultDto>> RebuildIndex(CancellationToken token = default)
        {
            var result = await _imageSearchService.RebuildIndexAsync(token);
            return Ok(result);
        }
    }
}