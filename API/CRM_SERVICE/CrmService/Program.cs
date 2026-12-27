using CrmService.Data;
using CrmService.Repositories;
using CrmService.Services;
using CrmService.Workers;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddPolicy("AllowFrontend", p =>
    p.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173", "http://localhost:5000", "http://localhost:5100")
     .AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("X-Correlation-Id")));

builder.Services.AddErpSecurity(builder.Configuration);
builder.Services.AddErpDistributedCache(builder.Configuration);

builder.Services.AddSingleton<CrmDbContext>();
builder.Services.AddScoped<CrmRepository>();
builder.Services.AddScoped<CreditAndDunningRepository>();
builder.Services.AddScoped<PiiComplianceRepository>();
builder.Services.AddScoped<CrmAppService>();
builder.Services.AddScoped<CreditAndDunningAppService>();
builder.Services.AddScoped<PiiComplianceAppService>();
builder.Services.AddHostedService<DunningSchedulerWorker>();

var app = builder.Build();
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();
if (app.Environment.IsDevelopment()) { app.UseSwagger(); app.UseSwaggerUI(); }
app.UseCors("AllowFrontend");
app.UseAuthentication();
app.UseMiddleware<TenantContextMiddleware>();
app.UseAuthorization();
app.UseMiddleware<ERP.BuildingBlocks.Tenancy.LicenseGuardMiddleware>();
app.MapGet("/health", () => Results.Ok(new { status = "healthy", service = "ERP-ELITE CRM Service", timestampUtc = DateTime.UtcNow }));
app.MapControllers();
app.Run();
