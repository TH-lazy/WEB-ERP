using ERP.BuildingBlocks.Messaging;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Resilience;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using PurchaseService.Data;
using PurchaseService.Repositories;
using PurchaseService.Services;
using PurchaseService.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddTransient<InternalSystemAuthDelegatingHandler>();
builder.Services.AddTransient<ResilientHttpDelegatingHandler>();
builder.Services.AddSingleton<IEventBusPublisher, RabbitMqEventPublisher>();

builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5000", "http://localhost:5100")
     .AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("X-Correlation-Id")));

builder.Services.AddErpSecurity(builder.Configuration);

var accUrl = builder.Configuration["Services:AccountingBaseUrl"] ?? "http://localhost:5108";
builder.Services.AddHttpClient("AccountingApi", c => { c.BaseAddress = new Uri(accUrl); c.Timeout = TimeSpan.FromSeconds(10); });
builder.Services.AddHttpClient("AccountingInternalApi", c => { c.BaseAddress = new Uri(accUrl); c.Timeout = TimeSpan.FromSeconds(10); })
    .AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
    .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

var invUrl = builder.Configuration["Services:InventoryBaseUrl"] ?? "http://localhost:5165";
builder.Services.AddHttpClient("InventoryApi", c => { c.BaseAddress = new Uri(invUrl); c.Timeout = TimeSpan.FromSeconds(10); });
builder.Services.AddHttpClient("InventoryInternalApi", c => { c.BaseAddress = new Uri(invUrl); c.Timeout = TimeSpan.FromSeconds(10); })
    .AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>()
    .AddHttpMessageHandler<ResilientHttpDelegatingHandler>();

builder.Services.AddSingleton<PurchaseDbContext>();
builder.Services.AddScoped<PurchaseRepository>();
builder.Services.AddScoped<PurchaseService.Controllers.PurchaseV17Repository>();
builder.Services.AddScoped<ThreeWayMatchingRepository>();
builder.Services.AddScoped<PurchaseOutboxRepository>();
builder.Services.AddScoped<PurchaseAppService>();
builder.Services.AddScoped<PurchaseV17AppService>();
builder.Services.AddScoped<ThreeWayMatchingAppService>();
builder.Services.AddHostedService<PurchaseOutboxRelayWorker>();

var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();
app.UseMiddleware<ERP.BuildingBlocks.Tenancy.LicenseGuardMiddleware>();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "ERP-ELITE Purchase Service", timestampUtc = DateTime.UtcNow }));
app.MapControllers();
app.Run();
