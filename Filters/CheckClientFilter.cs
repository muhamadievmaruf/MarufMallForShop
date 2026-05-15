using log4net;
using MarufMallForShop.Dtos;
using MarufMallForShop.Models.Enums;
using MarufMallForShop.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using System.Globalization;

namespace MarufMallForShop.Filters
{
    public class CheckClientFilter : Attribute, IAsyncResourceFilter
    {
        private readonly UserService _userService;
        private readonly ILog _log;

        public CheckClientFilter(UserService userService)
        {
            _userService = userService;
            _log = LogManager.GetLogger(typeof(CheckClientFilter));
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            ApiResponse response = new();

            var headers = context.HttpContext.Request.Headers;


            if (!headers.TryGetValue("HashCode", out var hashCode))
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Ошибка";
                context.Result = new JsonResult(response);
                return;
            }

            if (!headers.TryGetValue("DeviceId", out var deviceId))
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Ошибка";
                context.Result = new JsonResult(response);
                return;
            }

            var client = await _userService.CheckClientAsync(deviceId, hashCode);

            if (client is null)
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Client Not Found";
                context.Result = new JsonResult(new { code = -1, comment = "Client Not Found" });
                return;
            }

            context.HttpContext.Items["client"] = client;

            await next();
        }
    }
}
