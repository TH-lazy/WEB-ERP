using Microsoft.Data.SqlClient;
using System.Data;

namespace InventoryService.Data
{
    public class InventoryDbContext
    {
        private readonly string _connectionString;

        public InventoryDbContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_InventoryDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
