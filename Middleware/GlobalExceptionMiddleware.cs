using MarufMallForShop.Helpers;
using MarufMallForShop.Dtos;
using MarufMallForShop.Models.Enums;
using log4net;
using Microsoft.AspNetCore.Mvc.Controllers;
using System.Net;
using FluentValidation;

namespace MarufMallForShop.Middleware
{
    public class GlobalExceptionMiddleware
    {
        private readonly ILog _log;
        private readonly RequestDelegate _next;

        public GlobalExceptionMiddleware(RequestDelegate next)
        {
            _next = next;
            _log = LogManager.GetLogger(typeof(GlobalExceptionMiddleware));
        }

        public async Task Invoke(HttpContext context)
        {
            try
            {
                context.Response.ContentType = Utils.JsonContentType;

                await _next(context);
            }
            catch (ValidationException ex)
            {
                await HandleValidationExceptionAsync(context, ex, context.RequestAborted);
            }
            catch (Exception ex)
            {
                await HandleExceptionAsync(context, ex, context.RequestAborted);
            }
        }

        private Task HandleValidationExceptionAsync(HttpContext httpContext, ValidationException ex, CancellationToken token = default)
        {
            ApiResponse response = new()
            {
                Code = ApiErrorCodes.Failed,
                Comment = FluentValidationErrorExtractor.ExtractErrorMessage(ex.Message)
            };

            return httpContext.Response.WriteAsJsonAsync(response, token);
        }

        private Task HandleExceptionAsync(HttpContext httpContext, Exception ex, CancellationToken token = default)
        {
            var endpoint = httpContext.GetEndpoint();
            var controllerName = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>()?.ControllerName;
            var actionName = endpoint?.Metadata.GetMetadata<ControllerActionDescriptor>()?.ActionName;

            _log.Error($"GlobalExceptionHandlingMiddleware.{controllerName}.{actionName}.Error  is : " + ex);

            ApiResponse response = new()
            {
                Code = ApiErrorCodes.Failed,
                Comment = ex.Message,
            };

            httpContext.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            return httpContext.Response.WriteAsJsonAsync(response, token);
        }
    }
}
