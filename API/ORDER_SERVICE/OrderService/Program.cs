using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Messaging;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Resilience;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using OrderService.Data;
using OrderService.Repositories;
using OrderService.Services;
using OrderService.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(new UtcDateTimeJsonConverter());
    options.JsonSerializerOptions.Converters.Add(new NullableUtcDateTimeJsonConverter());
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddTransient<CorrelationIdDelegatingHandler>();
builder.Services.AddTransient<InternalSystemAuthDelegatingHandler>();
builder.Services.AddTransient<ResilientHttpDelegatingHandler>();
builder.Services.AddSingleton<IEventBusPublisher, RabbitMqEventPublisher>();

builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:3000", "http://localhost:5000", "http://localhost:5100")
     .AllowAnyHeader()
     .AllowAnyMethod()
     .WithExposedHeaders("X-Correlation-Id")));

builder.Services.AddErpSecurity(builder.Configuration);

var invUrl = builder.Configuration["Services:InventoryBaseUrl"] ?? "http://localhost:5165";
builder.Services.AddHttpClient("InventoryApi", c =>
{
    c.BaseAddress = new Uri(invUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

builder.Services.AddHttpClient("InventoryInternalApi", c =>
{
    c.BaseAddress = new Uri(invUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var productUrl = builder.Configuration["Services:ProductBaseUrl"] ?? "http://localhost:5102";
builder.Services.AddHttpClient("ProductInternalApi", c =>
{
    c.BaseAddress = new Uri(productUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var settingsUrl = builder.Configuration["Services:SettingsBaseUrl"] ?? "http://localhost:5106";
builder.Services.AddHttpClient("SettingsInternalApi", c =>
{
    c.BaseAddress = new Uri(settingsUrl);
    c.Timeout = TimeSpan.FromSeconds(5);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var crmUrl = builder.Configuration["Services:CrmBaseUrl"] ?? "http://localhost:5105";
builder.Services.AddHttpClient("CrmApi", c =>
{
    c.BaseAddress = new Uri(crmUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

builder.Services.AddHttpClient("CrmInternalApi", c =>
{
    c.BaseAddress = new Uri(crmUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var accountingUrl = builder.Configuration["Services:AccountingBaseUrl"] ?? "http://localhost:5108";
builder.Services.AddHttpClient("AccountingApi", c =>
{
    c.BaseAddress = new Uri(accountingUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var platformUrl = builder.Configuration["Services:PlatformBaseUrl"] ?? "http://localhost:5107";
builder.Services.AddHttpClient("PlatformApi", c =>
{
    c.BaseAddress = new Uri(platformUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<CorrelationIdDelegatingHandler>()
  .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

builder.Services.AddHttpClient("MoMoApi", c =>
{
    c.Timeout = TimeSpan.FromSeconds(15);
}).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AllowAutoRedirect = false
});

// Dependency Injection (4-layer architecture)
builder.Services.AddSingleton<OrderDbContext>();
builder.Services.AddScoped<OrderRepository>();
builder.Services.AddScoped<PaymentRepository>();
builder.Services.AddScoped<TradingGridRepository>();
builder.Services.AddScoped<FnbDiningRepository>();
builder.Services.AddScoped<OrderService.Controllers.EInvoiceRepository>();
builder.Services.AddScoped<OrderService.Controllers.ShipmentWebhookRepository>();
builder.Services.AddScoped<ERP.BuildingBlocks.Integrations.IEInvoiceProvider, OrderService.Integrations.VietnamEInvoiceProviderClient>();
builder.Services.AddScoped<OrderService.Controllers.EInvoiceAppService>();
builder.Services.AddScoped<OrderV17Repository>();
builder.Services.AddScoped<OrderAppService>();
builder.Services.AddScoped<PaymentAppService>();
builder.Services.AddScoped<TradingGridAppService>();
builder.Services.AddScoped<FnbDiningAppService>();
builder.Services.AddScoped<OrderV17AppService>();

// Background Workers (Auto-Cancel Expired Orders + Outbox Relay + Outbox Archive)
builder.Services.AddHostedService<OrderExpirationWorker>();
builder.Services.AddHostedService<OutboxRelayWorker>();
builder.Services.AddHostedService<OutboxArchiveWorker>();

var app = builder.Build();
app.UseForwardedHeaders();
app.UseErpMetrics("order-service");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();
app.UseMiddleware<LicenseGuardMiddleware>();
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ERP-ELITE Order Service V2 (Pagination + HMAC Webhook + Workers)",
    timestampUtc = DateTime.UtcNow
}));
app.MapControllers();
app.Run();
