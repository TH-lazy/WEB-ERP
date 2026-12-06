using System.Data;
using Dapper;
using IdentityService.Data;
using IdentityService.Models;

namespace IdentityService.Repositories
{
    public class AuthRepository
    {
        private readonly IdentityDbContext _db;

        public AuthRepository(IdentityDbContext db)
        {
            _db = db;
        }

        public async Task<UserRecord?> GetUserByNormalizedUsernameAsync(string normalizedUsername)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<UserRecord>(
                "iam.usp_Auth_GetUserByNormalizedUsername",
                new { NormalizedUsername = normalizedUsername },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> RegisterCustomerAsync(
            Guid userId,
            Guid organizationId,
            Guid? ecosystemId,
            string customerAuthMode,
            string username,
            string passwordHash,
            string fullName,
            string phone,
            string? email)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "iam.usp_Customer_Register",
                new
                {
                    UserId = userId,
                    OrganizationId = organizationId,
                    EcosystemId = ecosystemId,
                    CustomerAuthMode = customerAuthMode,
                    Username = username,
                    PasswordHash = passwordHash,
                    FullName = fullName,
                    Phone = phone,
                    Email = email
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task RecordLoginFailureAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Auth_RecordLoginFailure",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task RecordLoginSuccessAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Auth_RecordLoginSuccess",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<string>> GetUserRolesAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<string>(
                "iam.usp_Auth_GetUserRoles",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<Guid> CreateSessionAndRefreshTokenAsync(
            Guid refreshTokenId,
            Guid userId,
            string tokenHash,
            DateTime expiresAtUtc,
            string? ipAddress,
            string? userAgent = null)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Auth_CreateSessionAndRefreshToken",
                new
                {
                    RefreshTokenId = refreshTokenId,
                    UserId = userId,
                    TokenHash = tokenHash,
                    ExpiresAtUtc = expiresAtUtc,
                    IpAddress = ipAddress ?? "unknown",
                    UserAgent = userAgent
                },
                commandType: CommandType.StoredProcedure);
            return row != null ? (Guid)row.SessionId : Guid.NewGuid();
        }

        public async Task<IEnumerable<dynamic>> GetUserPermissionRowsAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "iam.usp_GetUserPermissions",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetUserMenusAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "iam.usp_GetUserMenus",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<UserRecord?> RotateRefreshTokenAsync(
            string currentTokenHash,
            Guid newRefreshTokenId,
            string newTokenHash,
            DateTime newExpiresAtUtc,
            string? ipAddress)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<UserRecord>(
                "iam.usp_Auth_RotateRefreshToken",
                new
                {
                    CurrentTokenHash = currentTokenHash,
                    NewRefreshTokenId = newRefreshTokenId,
                    NewTokenHash = newTokenHash,
                    NewExpiresAtUtc = newExpiresAtUtc,
                    IpAddress = ipAddress ?? "unknown"
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task LogoutByTokenHashAsync(string tokenHash)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Auth_LogoutByTokenHash",
                new { TokenHash = tokenHash },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<OrganizationDto>> GetOrganizationsAsync()
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "iam.usp_Organization_GetAll",
                commandType: CommandType.StoredProcedure);

            var orgs = (await multi.ReadAsync<OrganizationDto>()).ToList();
            var industries = (await multi.ReadAsync<OrganizationIndustryDto>()).ToList();

            var map = orgs.ToDictionary(o => o.OrganizationId);
            foreach (var ind in industries)
            {
                if (map.TryGetValue(ind.OrganizationId, out var org))
                    org.Industries.Add(ind);
            }
            return orgs;
        }

        public async Task<OrganizationDto?> GetOrganizationByIdAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<OrganizationDto>(
                "iam.usp_Organization_GetById",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<string>> GetOrganizationIndustriesAsync(Guid organizationId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<string>(
                "iam.usp_Organization_GetIndustries",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        // --- V6.1 Session Management ---
        public async Task<List<UserSessionDto>> GetSessionsByUserAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<UserSessionDto>(
                "iam.usp_Session_GetByUser",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task RevokeSessionAsync(Guid sessionId, Guid userId, string reason, Guid? actorId, string? actorName, string? correlationId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Session_RevokeOne",
                new { SessionId = sessionId, UserId = userId, Reason = reason, ActorUserId = actorId, ActorUsername = actorName, CorrelationId = correlationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> RevokeAllSessionsAsync(Guid userId, string reason, Guid? actorId, string? actorName, string? correlationId)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Session_RevokeAll",
                new { UserId = userId, Reason = reason, ActorUserId = actorId, ActorUsername = actorName, CorrelationId = correlationId },
                commandType: CommandType.StoredProcedure);
            return row != null ? (int)row.RevokedCount : 0;
        }

        // --- V6.1 Password & Reset Token ---
        public async Task ChangePasswordAsync(Guid userId, string newHash, string? correlationId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Auth_ChangePassword",
                new { UserId = userId, NewPasswordHash = newHash, CorrelationId = correlationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task CreateResetTokenAsync(Guid userId, string tokenHash, DateTime expiresAtUtc, string? ip)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Auth_CreateResetToken",
                new { UserId = userId, TokenHash = tokenHash, ExpiresAtUtc = expiresAtUtc, RequestedIp = ip },
                commandType: CommandType.StoredProcedure);
        }

        public async Task ConsumeResetTokenAsync(string tokenHash, string newHash, string? correlationId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Auth_ConsumeResetToken",
                new { TokenHash = tokenHash, NewPasswordHash = newHash, CorrelationId = correlationId },
                commandType: CommandType.StoredProcedure);
        }

        // --- V6.1 MFA TOTP & Recovery Codes ---
        public async Task<MfaRecordDto?> GetMfaByUserAsync(Guid userId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<MfaRecordDto>(
                "iam.usp_Mfa_GetByUser",
                new { UserId = userId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpsertMfaTotpAsync(Guid userId, string secretBase32, bool isEnabled)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Mfa_UpsertTotp",
                new { UserId = userId, SecretBase32 = secretBase32, IsEnabled = isEnabled },
                commandType: CommandType.StoredProcedure);
        }

        public async Task DisableMfaAsync(Guid userId, string? correlationId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Mfa_Disable",
                new { UserId = userId, CorrelationId = correlationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task SaveRecoveryCodeAsync(Guid userId, string codeHash, bool clearOld)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Mfa_SaveRecoveryCode",
                new { UserId = userId, CodeHash = codeHash, ClearOld = clearOld },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<bool> ConsumeRecoveryCodeAsync(Guid userId, string codeHash)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstOrDefaultAsync<dynamic>(
                "iam.usp_Mfa_ConsumeRecoveryCode",
                new { UserId = userId, CodeHash = codeHash },
                commandType: CommandType.StoredProcedure) as IDictionary<string, object>;
            return row != null && row.TryGetValue("Consumed", out var c) && c != null && Convert.ToInt32(c) > 0;
        }

        // --- V6.1 Audit & Outbox ---
        public async Task WriteSecurityAuditAsync(
            Guid? organizationId, Guid? actorUserId, string? actorUsername,
            string actionType, string targetType, string targetId, string? targetName,
            string? afterJson, string? ipAddress, string? correlationId, string outcome = "SUCCESS")
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Audit_WriteSecurityEvent",
                new
                {
                    OrganizationId = organizationId,
                    ActorUserId = actorUserId,
                    ActorUsername = actorUsername,
                    ActionType = actionType,
                    TargetType = targetType,
                    TargetId = targetId,
                    TargetName = targetName,
                    AfterJson = afterJson,
                    IpAddress = ipAddress,
                    CorrelationId = correlationId,
                    Outcome = outcome
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<dynamic>> GetPendingOutboxAsync(int batchSize = 50)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "iam.usp_Outbox_GetPending",
                new { BatchSize = batchSize },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task MarkOutboxProcessedAsync(Guid outboxId, bool success)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "iam.usp_Outbox_MarkProcessed",
                new { OutboxId = outboxId, Success = success },
                commandType: CommandType.StoredProcedure);
        }
    }
}
