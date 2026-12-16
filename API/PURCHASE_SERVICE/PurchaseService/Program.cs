using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using PurchaseService.Data;
using PurchaseService.Repositories;
using PurchaseService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5000", "http://localhost:5100")
     .AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("X-Correlation-Id")));

builder.Services.AddErpSecurity(builder.Configuration);

builder.Services.AddHttpClient("AccountingApi", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:AccountingBaseUrl"] ?? "http://localhost:5108");
    c.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddHttpClient("InventoryApi", c =>
{
    c.BaseAddress = new Uri(builder.Configuration["Services:InventoryBaseUrl"] ?? "http://localhost:5165");
    c.Timeout = TimeSpan.FromSeconds(10);
});

builder.Services.AddSingleton<PurchaseDbContext>();
builder.Services.AddScoped<PurchaseRepository>();
builder.Services.AddScoped<PurchaseService.Controllers.PurchaseV17Repository>();
builder.Services.AddScoped<PurchaseAppService>();
builder.Services.AddScoped<PurchaseV17AppService>();
builder.Services.AddScoped<ThreeWayMatchingAppService>();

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
