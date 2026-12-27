using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Messaging;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using IdentityService.Data;
using IdentityService.Infrastructure.Security;
using IdentityService.Repositories;
using IdentityService.Services;
using IdentityService.Workers;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
        policy.SetIsOriginAllowed(origin =>
            Uri.TryCreate(origin, UriKind.Absolute, out var uri)
            && (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
                || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
              .AllowAnyHeader()
              .AllowAnyMethod()
              .WithExposedHeaders("X-Correlation-Id"));
});

// Unified JWT Bearer + Dynamic Permission Policy + TenantContext + CurrentUserContext
EnvelopeSecretProtector.ValidateConfiguration(builder.Configuration, builder.Environment.IsProduction());
builder.Services.AddErpSecurity(builder.Configuration);
builder.Services.AddTransient<InternalSystemAuthDelegatingHandler>();

var crmUrl = builder.Configuration["Services:CrmBaseUrl"] ?? "http://localhost:5105";
builder.Services.AddHttpClient("CrmInternalApi", c =>
{
    c.BaseAddress = new Uri(crmUrl);
    c.Timeout = TimeSpan.FromSeconds(3);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>();

var accUrl = builder.Configuration["Services:AccountingBaseUrl"] ?? "http://localhost:5108";
builder.Services.AddHttpClient("AccountingInternalApi", c =>
{
    c.BaseAddress = new Uri(accUrl);
    c.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler<InternalSystemAuthDelegatingHandler>();

// Dependency Injection (4-layer architecture)
builder.Services.AddSingleton<IAppCacheService, HybridCacheService>();
builder.Services.AddSingleton<IEventBusPublisher, RabbitMqEventPublisher>();
builder.Services.AddSingleton<IdentityDbContext>();
builder.Services.AddSingleton<JwtTokenService>();
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<IamAdminRepository>();
builder.Services.AddScoped<SaaSRepository>();
builder.Services.AddScoped<PayrollRepository>();
builder.Services.AddScoped<IdentityService.Controllers.HrmShiftRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<IamAdminService>();
builder.Services.AddScoped<SaaSAppService>();
builder.Services.AddScoped<HrmShiftsAppService>();
builder.Services.AddScoped<PayrollAppService>();
builder.Services.AddHostedService<IdentityOutboxWorker>();

var app = builder.Build();
app.UseForwardedHeaders();
app.UseErpMetrics("identity-service");
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>(); // Chạy SAU UseAuthentication để đọc JWT org_id chống spoofing
app.UseAuthorization();
app.UseMiddleware<ERP.BuildingBlocks.Tenancy.LicenseGuardMiddleware>();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ERP-ELITE Identity & Authorization Service (RS256/JWKS · TOTP MFA · Sessions · Outbox)",
    timestampUtc = DateTime.UtcNow
}));
app.MapControllers();

app.Run();
