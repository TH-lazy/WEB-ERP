using System.Data;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.Data.SqlClient;

namespace PrintService.Data
{
    public class PrintDbContext
    {
        private readonly string _connectionString;
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public PrintDbContext(IConfiguration configuration, IHttpContextAccessor? httpContextAccessor = null)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Chưa cấu hình DefaultConnection cho PrintService.");
            _httpContextAccessor = httpContextAccessor;
        }

        public IDbConnection CreateConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor);

        public IDbConnection CreateSystemBypassConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor, forceSystemBypass: true);
    }
}
