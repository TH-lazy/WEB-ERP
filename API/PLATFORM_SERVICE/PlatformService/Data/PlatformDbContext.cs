using System.Data;
using Microsoft.Data.SqlClient;

namespace PlatformService.Data
{
    public class PlatformDbContext
    {
        private readonly string _connectionString;

        public PlatformDbContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Chưa cấu hình DefaultConnection cho PlatformService.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
