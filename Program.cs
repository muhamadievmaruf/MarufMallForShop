using DotNetEnv;
using FluentValidation;
using log4net.Config;
using MarufMallForShop.Controlers;
using MarufMallForShop.Extensions;
using MarufMallForShop.Factories;
using MarufMallForShop.Helpers;
using MarufMallForShop.Interface;
using MarufMallForShop.Middleware;
using MarufMallForShop.Repositories;
using MarufMallForShop.Repositories.RepositoriesForClients;
using MarufMallForShop.Services;
using MarufMallForShop.Services.ServicesForClients;
using Microsoft.AspNetCore.Connections;
using System.Globalization;



CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

Env.Load();

var config = builder.Configuration;

builder.Services.AddHttpContextAccessor();

builder.Services.AddSingleton<CloudinaryService>();
builder.Services.AddScoped<FunctionsHelper>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<OtpRepository>();
builder.Services.AddScoped<DeviceRepository>();
builder.Services.AddScoped<ShopRepository>();
builder.Services.AddScoped<ShopsService>();
builder.Services.AddScoped<ShopSessionRepository>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<ProductService>();
builder.Services.AddScoped<ImageSearchRepository>();
builder.Services.AddHttpClient<ImageSearchService>();
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ProductCategoryRepository>();
builder.Services.AddScoped<StatisticService>();
builder.Services.AddScoped<StatisticaRepository>();
builder.Services.AddScoped<SearchHistoryService>();
builder.Services.AddScoped<IOtpService, OtpService>();

//Клиентская часть
builder.Services.AddScoped<BookmarksService>();
builder.Services.AddScoped<CategoriesServise>();
builder.Services.AddScoped<ProductsService>();
builder.Services.AddScoped<ShopService>();
builder.Services.AddScoped<BookmarksRepository>();
builder.Services.AddScoped<CategoriesRepository>();
builder.Services.AddScoped<ProductsRepository>();
builder.Services.AddScoped<ShopsRepository>();
builder.Services.AddScoped<SearchHistoryRepository>();



// Add All FluentValidators
builder.Services.AddValidatorsFromAssembly(typeof(Program).Assembly);


//Настройка локализации
//builder.Services.AddLocalizationCultures();

// ===== Database =====
var connectionString = Environment.GetEnvironmentVariable("CONNECTION_STRING");

if (string.IsNullOrWhiteSpace(connectionString))
    throw new Exception("DB_CONNECTION is not set in .env");

builder.Services.AddSingleton<IDbConnectionFactory>(_ =>
    new SsmsSqlConnectionFactory(connectionString));

builder.Services.AddAuthorization();
builder.Services.AddControllers();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(options =>
{
    options.SuppressModelStateInvalidFilter = true;
});
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddTransient(provider => log4net.LogManager.GetLogger(typeof(Program)));

//adding Option for Swagger
builder.Services.AddSwaggerApiVersioning();

builder.Services.AddSwaggerGeneration();
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

app.UseCors("AllowAll");

XmlConfigurator.Configure(new FileInfo(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "log4net.config")));

app.UseMiddleware<GlobalExceptionMiddleware>();


app.UseSwagger();
app.UseSwaggerUI();

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment())
    app.Run();
else
    app.Run("http://0.0.0.0:8080");
