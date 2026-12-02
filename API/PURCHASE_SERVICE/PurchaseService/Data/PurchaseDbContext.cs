using Microsoft.Data.SqlClient;
using System.Data;

namespace PurchaseService.Data
{
    public class PurchaseDbContext
    {
        private readonly string _connectionString;

        public PurchaseDbContext(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_PurchaseDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
