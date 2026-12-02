using Microsoft.Data.SqlClient;
using System.Data;

namespace IdentityService.Data
{
    public class IdentityDbContext
    {
        private readonly string _connectionString;

        public IdentityDbContext(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_IdentityDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
