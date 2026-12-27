using AccountingService.Data;
using AccountingService.Repositories;
using AccountingService.Services;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Observability;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;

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

builder.Services.AddSingleton<AccountingDbContext>();
builder.Services.AddScoped<AccountingRepository>();
builder.Services.AddScoped<AccountingV17Repository>();
builder.Services.AddScoped<AccountingService.Controllers.AccountingV19Repository>();
builder.Services.AddScoped<FxRevaluationRepository>();
builder.Services.AddScoped<FixedAssetsRepository>();
builder.Services.AddScoped<BudgetControllingRepository>();
builder.Services.AddScoped<BankReconciliationRepository>();
builder.Services.AddScoped<ConsolidationRepository>();
builder.Services.AddScoped<StandardCostPpvRepository>();
builder.Services.AddScoped<AccountingV20EventsRepository>();
builder.Services.AddScoped<AccountingAppService>();
builder.Services.AddScoped<AccountingV17AppService>();
builder.Services.AddScoped<AccountingService.Controllers.AccountingV19AppService>();
builder.Services.AddScoped<FxRevaluationAppService>();
builder.Services.AddScoped<FixedAssetsAppService>();
builder.Services.AddScoped<BudgetControllingAppService>();
builder.Services.AddScoped<BankReconciliationAppService>();
builder.Services.AddScoped<ConsolidationAppService>();
builder.Services.AddHostedService<AccountingService.Workers.AccountingAmqpEventConsumer>();

var app = builder.Build();
app.UseErpMetrics("accounting-service");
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
    service = "ERP-ELITE Accounting General Ledger Service (Double-Entry TT200/TT133)",
    timestampUtc = DateTime.UtcNow
}));
app.MapControllers();
app.Run();
