using Asp.Versioning;
using Microsoft.AspNetCore.Localization;
using Microsoft.OpenApi.Models;
using System.Globalization;


namespace MarufMallForShop.Extensions
{
    public static class DependencyInjection
    {
        //public static void AddLocalizationCultures(this IServiceCollection services)
        //{
        //    services.AddLocalization(options => options.ResourcesPath = "Resources");

        //    services.Configure<RequestLocalizationOptions>(options =>
        //    {
        //        var supportedCultures = new[]
        //        {
        //            new CultureInfo("tg"),
        //            new CultureInfo("ru"),
        //            new CultureInfo("en"),
        //        };

        //        options.DefaultRequestCulture = new RequestCulture("ru");
        //        options.SupportedCultures = supportedCultures;
        //        options.SupportedUICultures = supportedCultures;
        //    });
        //}
        public static void AddSwaggerApiVersioning(this IServiceCollection services)
        {
            services.AddApiVersioning(options =>
            {
                options.DefaultApiVersion = new ApiVersion(1, 0);
                options.AssumeDefaultVersionWhenUnspecified = true;
                options.ReportApiVersions = true;
                options.ApiVersionReader = ApiVersionReader.Combine(
                    new UrlSegmentApiVersionReader(),
                    new HeaderApiVersionReader("Version")
                );
            }).AddApiExplorer(options =>
            {
                options.GroupNameFormat = "'v'VVV";
                options.SubstituteApiVersionInUrl = true;
            });
        }
        public static void AddSwaggerGeneration(this IServiceCollection services)
        {
            services.AddSwaggerGen(options =>
            {
                options.SwaggerDoc("v1", new OpenApiInfo { Title = "My API - V1", Version = "v1.0" });
                options.SwaggerDoc("v2", new OpenApiInfo { Title = "My API - V2", Version = "v2.0" });
            });
        }
    }
}
