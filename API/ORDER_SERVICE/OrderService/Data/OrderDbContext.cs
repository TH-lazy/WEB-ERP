using Microsoft.Data.SqlClient;
using System.Data;

namespace OrderService.Data
{
    public class OrderDbContext
    {
        private readonly string _connectionString;

        public OrderDbContext(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_OrderDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
