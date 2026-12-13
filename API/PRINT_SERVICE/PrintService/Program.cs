using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using PrintService.Data;
using PrintService.Repositories;
using PrintService.Services;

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

builder.Services.AddSingleton<PrintDbContext>();
builder.Services.AddSingleton<PrintDocumentRenderer>();
builder.Services.AddScoped<PrintRepository>();
builder.Services.AddScoped<PrintAppService>();

var app = builder.Build();
app.UseErpMetrics("print-service");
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
    service = "ERP-ELITE Enterprise Print Management Service (Report IR + BarTender 2021 Enterprise Hub)",
    timestampUtc = DateTime.UtcNow
}));
app.MapControllers();
app.Run();
