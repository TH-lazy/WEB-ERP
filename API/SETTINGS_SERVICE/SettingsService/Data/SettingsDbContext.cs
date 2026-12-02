using System.Data;
using Microsoft.Data.SqlClient;

namespace SettingsService.Data
{
    public class SettingsDbContext
    {
        private readonly string _connectionString;

        public SettingsDbContext(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối Shop_SettingsDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
