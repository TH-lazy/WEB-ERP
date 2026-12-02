using System.Data;
using Microsoft.Data.SqlClient;

namespace AccountingService.Data
{
    public class AccountingDbContext
    {
        private readonly string _connectionString;

        public AccountingDbContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Chưa cấu hình DefaultConnection cho AccountingService.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
