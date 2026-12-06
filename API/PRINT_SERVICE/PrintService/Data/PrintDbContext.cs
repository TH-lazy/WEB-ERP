using System.Data;
using Microsoft.Data.SqlClient;

namespace PrintService.Data
{
    public class PrintDbContext
    {
        private readonly string _connectionString;

        public PrintDbContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Chưa cấu hình DefaultConnection cho PrintService.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
