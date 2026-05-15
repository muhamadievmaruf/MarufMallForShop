using Asp.Versioning;
using MarufMallForShop.Filters;
using MarufMallForShop.Helpers;
using Microsoft.AspNetCore.Mvc;

namespace MarufMallForShop.Controllers
{

    [ApiController]
    [Route("api/check-auth")]
    [ApiVersion(Utils.API_VERSION_1)]
    public class CheckAuth : ControllerBase
    {
        [HttpGet("check-auth")]
        [TypeFilter(typeof(CheckClientFilter))]
        public IActionResult CheckAutha() => Ok(new { code = 1, comment = "OK" });
    }
}
