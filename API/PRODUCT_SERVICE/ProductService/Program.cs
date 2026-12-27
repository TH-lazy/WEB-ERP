using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Messaging;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using ProductService.Data;
using ProductService.Repositories;
using ProductService.Services;
using ProductService.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<IAppCacheService, HybridCacheService>();
builder.Services.AddSingleton<MeilisearchSyncService>();
builder.Services.AddSingleton<IEventBusPublisher, RabbitMqEventPublisher>();
builder.Services.AddHttpClient("InventoryApi", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:InventoryUrl"] ?? "http://localhost:5165");
    c.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHostedService<ProductOutboxRelayWorker>();
builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5000", "http://localhost:5100")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .WithExposedHeaders("X-Total-Count", "X-Page", "X-Page-Size", "X-Total-Pages", "X-Correlation-Id")));

builder.Services.AddErpSecurity(builder.Configuration);

// Dependency Injection (4-layer architecture)
builder.Services.AddSingleton<CatalogDbContext>();
builder.Services.AddScoped<ProductRepository>();
builder.Services.AddScoped<MasterDataRepository>();
builder.Services.AddScoped<ProductCatalogService>();
builder.Services.AddScoped<MasterDataService>();

var app = builder.Build();

app.UseErpMetrics("product-service");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();
app.UseMiddleware<ERP.BuildingBlocks.Tenancy.LicenseGuardMiddleware>();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ERP-ELITE Product Catalog Service V2",
    timestampUtc = DateTime.UtcNow
}));
app.MapControllers();

app.Run();
