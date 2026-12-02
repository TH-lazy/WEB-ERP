using Microsoft.Data.SqlClient;
using System.Data;

namespace ProductService.Data
{
    public class CatalogDbContext
    {
        private readonly string _connectionString;

        public CatalogDbContext(IConfiguration config)
        {
            _connectionString = config.GetConnectionString("DefaultConnection")
                ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection cho Shop_CatalogDb.");
        }

        public IDbConnection CreateConnection() => new SqlConnection(_connectionString);
    }
}
