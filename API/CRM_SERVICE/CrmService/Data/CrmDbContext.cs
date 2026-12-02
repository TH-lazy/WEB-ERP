using Microsoft.Data.SqlClient;
using System.Data;

namespace CrmService.Data
{
    public class CrmDbContext
    {
        private readonly string _connectionString;

        public CrmDbContext(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_CrmDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
