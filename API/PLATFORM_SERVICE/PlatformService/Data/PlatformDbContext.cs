using System.Data;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;

namespace PlatformService.Data
{
    public class PlatformDbContext
    {
        private readonly string _connectionString;
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public PlatformDbContext(IConfiguration configuration, IHttpContextAccessor? httpContextAccessor = null)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Chưa cấu hình DefaultConnection cho PlatformService.");
            _httpContextAccessor = httpContextAccessor;
        }

        public IDbConnection CreateConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor);

        public IDbConnection CreateSystemConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor, forceSystemBypass: true);
    }
}
