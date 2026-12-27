using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using PlatformService.Data;
using PlatformService.Repositories;
using PlatformService.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddMemoryCache();

builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.SetIsOriginAllowed(origin =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri)
        && (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase)
            || uri.Host.Equals("127.0.0.1", StringComparison.OrdinalIgnoreCase)))
     .AllowAnyHeader()
     .AllowAnyMethod()
     .WithExposedHeaders("X-Correlation-Id")));

builder.Services.AddErpSecurity(builder.Configuration);

builder.Services.AddSingleton<PlatformDbContext>();
builder.Services.AddScoped<PlatformRepository>();
builder.Services.AddScoped<StorefrontV17Repository>();
builder.Services.AddScoped<PlatformAppService>();
builder.Services.AddScoped<StorefrontV17AppService>();
builder.Services.AddScoped<IHeadlessStorefrontKeyVerifier>(sp => sp.GetRequiredService<StorefrontV17AppService>());
builder.Services.AddHostedService<LicenseLifecycleHostedService>();

var app = builder.Build();
app.UseForwardedHeaders();
app.UseErpMetrics("platform-service");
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
app.UseMiddleware<HeadlessStorefrontApiKeyMiddleware>();
app.UseAuthorization();
app.UseMiddleware<ERP.BuildingBlocks.Tenancy.LicenseGuardMiddleware>();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "ERP-ELITE Platform Hub (Notifications, Files, SaaS Subscriptions, Workflows)",
    timestampUtc = DateTime.UtcNow
}));
app.MapControllers();
app.Run();
