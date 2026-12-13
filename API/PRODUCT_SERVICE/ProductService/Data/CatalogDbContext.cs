using System.Data;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;

namespace ProductService.Data
{
    public class CatalogDbContext
    {
        private readonly string _connectionString;
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public CatalogDbContext(IConfiguration config, IHttpContextAccessor? httpContextAccessor = null)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_CatalogDb.");
            _httpContextAccessor = httpContextAccessor;
        }

        public IDbConnection CreateConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor);

        public IDbConnection CreateSystemConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor, forceSystemBypass: true);
    }
}
