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
        private readonly UserRole? _requiredRole; // 1 = Shop, 2 = Client

        public CheckClientFilter(UserService userService, UserRole? requiredRole)
        {
            _userService = userService;
            _requiredRole = requiredRole;
            _log = LogManager.GetLogger(typeof(CheckClientFilter));
        }

        public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
        {
            ApiResponse response = new();
            var headers = context.HttpContext.Request.Headers;

            if (!headers.TryGetValue("HashCode", out var hashCode) ||
                !headers.TryGetValue("DeviceId", out var deviceId))
            {
                response.Code = ApiErrorCodes.Failed;
                response.Comment = "Ошибка";
                context.Result = new JsonResult(response);
                return;
            }

            var client = await _userService.CheckClientAsync(deviceId, hashCode);
            if (client is null)
            {
                context.Result = new JsonResult(new { code = -1, comment = "Client Not Found" });
                return;
            }

            // вот тут ключевая проверка роли
            if (_requiredRole.HasValue && client.Role != _requiredRole.Value)
            {
                context.Result = new JsonResult(new { code = -1, comment = "Access Denied" });
                return;
            }

            context.HttpContext.Items["client"] = client;
            await next();
        }
    }
}
