using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Resilience;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using InventoryService.Data;
using InventoryService.Repositories;
using InventoryService.Services;
using InventoryService.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddTransient<CorrelationIdDelegatingHandler>();
builder.Services.AddTransient<InternalSystemAuthDelegatingHandler>();
builder.Services.AddTransient<ResilientHttpDelegatingHandler>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(
                "http://localhost:5173",
                "http://127.0.0.1:5173",
                "http://localhost:3000",
                "http://localhost:5000",
                "http://localhost:5100"
            )
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

builder.Services.AddErpSecurity(builder.Configuration);

var purchaseUrl = builder.Configuration["Services:PurchaseBaseUrl"] ?? "http://localhost:5104";
builder.Services.AddHttpClient("PurchaseApi", c =>
{
    c.BaseAddress = new Uri(purchaseUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var accountingUrl = builder.Configuration["Services:AccountingBaseUrl"] ?? "http://localhost:5108";
builder.Services.AddHttpClient("AccountingApi", c =>
{
    c.BaseAddress = new Uri(accountingUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

builder.Services.AddHttpClient("AccountingInternalApi", c =>
{
    c.BaseAddress = new Uri(accountingUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var productUrl = builder.Configuration["Services:ProductBaseUrl"] ?? "http://localhost:5102";
builder.Services.AddHttpClient("ProductApi", c =>
{
    c.BaseAddress = new Uri(productUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

// Dependency Injection (4-layer architecture)
builder.Services.AddSingleton<InventoryDbContext>();
builder.Services.AddScoped<InventoryBalanceRepository>();
builder.Services.AddScoped<InventoryV17Repository>();
builder.Services.AddScoped<ManufacturingRepository>();
builder.Services.AddScoped<StandardCostRepository>();
builder.Services.AddScoped<PurchaseIntegrationInventoryRepository>();
builder.Services.AddScoped<InventoryBalanceService>();
builder.Services.AddScoped<InventoryV17AppService>();
builder.Services.AddScoped<ManufacturingAppService>();
builder.Services.AddHostedService<InventoryOutboxRelayWorker>();
builder.Services.AddHostedService<OrphanReservationSweeperWorker>();

var app = builder.Build();

app.UseErpMetrics("inventory-service");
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
    service = "ERP-ELITE Inventory Service",
    timestampUtc = DateTime.UtcNow
}));

app.MapControllers();

app.Run();
