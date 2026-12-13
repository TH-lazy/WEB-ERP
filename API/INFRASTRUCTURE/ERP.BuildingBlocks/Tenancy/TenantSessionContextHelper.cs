using System.Data;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Tenancy
{
    /// <summary>
    /// Helper chuẩn V12.0 áp đặt SQL Server SESSION_CONTEXT('OrganizationId' / 'IsSystemBypass')
    /// bằng Stored Procedure hệ thống sys.sp_set_session_context (Zero Inline T-SQL)
    /// để kích hoạt Row-Level Security (RLS) Fail-Closed trên toàn bộ các Database lõi.
    /// </summary>
    public static class TenantSessionContextHelper
    {
        public static IDbConnection ApplyFromHttpContext(
            IDbConnection connection,
            IHttpContextAccessor? httpContextAccessor,
            bool forceSystemBypass = false)
        {
            Guid? orgId = null;
            bool isSystemBypass = forceSystemBypass;

            var httpContext = httpContextAccessor?.HttpContext;
            if (httpContext == null)
            {
                // Background Worker / Hosted Service chạy ngoài HTTP request -> system bypass
                isSystemBypass = true;
            }
            else if (!forceSystemBypass)
            {
                var tenant = httpContext.RequestServices.GetService<TenantContext>();
                if (tenant != null)
                {
                    orgId = tenant.OrganizationId;
                    isSystemBypass = tenant.IsPlatformAdmin || tenant.IsSystemBypass;
                }
            }

            ApplySessionContext(connection, orgId, isSystemBypass);
            return connection;
        }

        public static void ApplySessionContext(IDbConnection connection, Guid? organizationId, bool isSystemBypass)
        {
            if (connection.State != ConnectionState.Open)
                connection.Open();

            // Luôn thiết lập tường minh cả 2 key để tránh bất kỳ dư lượng nào khi tái sử dụng connection pool
            ExecSetSessionContext(
                connection,
                "OrganizationId",
                organizationId.HasValue && organizationId.Value != Guid.Empty ? organizationId.Value : DBNull.Value);

            ExecSetSessionContext(connection, "IsSystemBypass", isSystemBypass);
        }

        private static void ExecSetSessionContext(IDbConnection connection, string key, object value)
        {
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "sys.sp_set_session_context";
            cmd.CommandType = CommandType.StoredProcedure;

            var pKey = cmd.CreateParameter();
            pKey.ParameterName = "@key";
            pKey.DbType = DbType.String;
            pKey.Value = key;
            cmd.Parameters.Add(pKey);

            var pVal = cmd.CreateParameter();
            pVal.ParameterName = "@value";
            pVal.Value = value ?? DBNull.Value;
            cmd.Parameters.Add(pVal);

            var pRo = cmd.CreateParameter();
            pRo.ParameterName = "@read_only";
            pRo.DbType = DbType.Boolean;
            pRo.Value = false;
            cmd.Parameters.Add(pRo);

            cmd.ExecuteNonQuery();
        }
    }
}
