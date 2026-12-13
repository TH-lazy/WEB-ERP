using System.Data;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Http;
using Microsoft.Data.SqlClient;

namespace InventoryService.Data
{
    public class InventoryDbContext
    {
        private readonly string _connectionString;
        private readonly IHttpContextAccessor? _httpContextAccessor;

        public InventoryDbContext(IConfiguration configuration, IHttpContextAccessor? httpContextAccessor = null)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_InventoryDb.");
            _httpContextAccessor = httpContextAccessor;
        }

        public IDbConnection CreateConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor);

        public IDbConnection CreateSystemConnection()
            => TenantSessionContextHelper.ApplyFromHttpContext(new SqlConnection(_connectionString), _httpContextAccessor, forceSystemBypass: true);
    }
}
