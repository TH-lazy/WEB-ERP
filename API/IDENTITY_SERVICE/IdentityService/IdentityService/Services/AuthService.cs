using System.Net.Http.Json;
using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using IdentityService.Infrastructure.Security;
using IdentityService.Models;
using IdentityService.Repositories;
using Microsoft.Data.SqlClient;

namespace IdentityService.Services
{
    public class AuthService
    {
        private const string GenericLoginError = "Tên đăng nhập hoặc mật khẩu không chính xác, hoặc tài khoản tạm không khả dụng.";

        private readonly AuthRepository _repo;
        private readonly IamAdminRepository _iamRepo;
        private readonly JwtTokenService _jwt;
        private readonly IConfiguration _config;
        private readonly IWebHostEnvironment _env;
        private readonly IAppCacheService _cache;
        private readonly IHttpClientFactory? _httpFactory;
        private readonly AntiAbuseGuardEngine? _antiAbuse;
        private readonly ILogger<AuthService>? _logger;

        public AuthService(
            AuthRepository repo,
            IamAdminRepository iamRepo,
            JwtTokenService jwt,
            IConfiguration config,
            IWebHostEnvironment env,
            IAppCacheService cache,
            IHttpClientFactory? httpFactory = null,
            AntiAbuseGuardEngine? antiAbuse = null,
            ILogger<AuthService>? logger = null)
        {
            _repo = repo;
            _iamRepo = iamRepo;
            _jwt = jwt;
            _config = config;
            _env = env;
            _cache = cache;
            _httpFactory = httpFactory;
            _antiAbuse = antiAbuse;
            _logger = logger;
        }

        public static (string FullName, string Phone, string Username, string? Email) ValidateCustomerRegistrationInput(RegisterCustomerRequest request)
        {
            var fullName = (request.FullName ?? string.Empty).Trim();
            if (fullName.Length < 2)
                throw new BusinessException("Họ và tên phải có ít nhất 2 ký tự.");

            var rawPhone = Regex.Replace(request.Phone ?? string.Empty, @"[\s\-\.\(\)]", "");
            if (!Regex.IsMatch(rawPhone, @"^\d{10,11}$"))
                throw new BusinessException("Số điện thoại không hợp lệ (yêu cầu 10–11 chữ số).");

            var username = string.IsNullOrWhiteSpace(request.Username) ? rawPhone : request.Username.Trim();
            if (!Regex.IsMatch(username, @"^[A-Za-z0-9_.\-]{3,50}$"))
                throw new BusinessException("Tên đăng nhập phải dài 3–50 ký tự và chỉ gồm chữ, số, dấu gạch dưới (_), gạch ngang (-) hoặc dấu chấm (.).");

            string? email = string.IsNullOrWhiteSpace(request.Email) ? null : request.Email.Trim();
            if (email != null && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
                throw new BusinessException("Địa chỉ email không đúng định dạng.");

            var password = request.Password ?? string.Empty;
            if (password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsDigit))
                throw new BusinessException("Mật khẩu phải dài tối thiểu 8 ký tự và bao gồm cả chữ cái lẫn chữ số.");

            return (fullName, rawPhone, username, email);
        }

        public async Task<AuthResponse> RegisterCustomerAsync(
            RegisterCustomerRequest request,
            string? ipAddress,
            Guid? headerOrganizationId = null,
            string? userAgent = null,
            string? correlationId = null)
        {
            var (fullName, phone, username, email) = ValidateCustomerRegistrationInput(request);

            var targetOrgId = request.OrganizationId ?? headerOrganizationId;
            if (!targetOrgId.HasValue || targetOrgId.Value == Guid.Empty)
                throw new BusinessException("Thiếu thông tin cửa hàng đăng ký (OrganizationId).");

            var targetOrg = await _repo.GetOrganizationByIdAsync(targetOrgId.Value);
            if (targetOrg == null || !targetOrg.IsActive)
                throw new NotFoundException("Cửa hàng đăng ký không tồn tại hoặc đã ngừng hoạt động.");

            // V17.0 Anti-Abuse Layer 1: Chống 1 IP tạo hàng loạt tài khoản khách ảo (Sybil Registration)
            if (_antiAbuse != null)
            {
                var abuseDecision = await _antiAbuse.EvaluateRegistrationAsync(targetOrg.OrganizationId, ipAddress, phone);
                if (!abuseDecision.Allowed)
                {
                    await TryAuditAsync(targetOrg.OrganizationId, null, username, "CUSTOMER_REGISTER_BLOCKED", "USER", phone, username,
                        $"{{\"reason\":\"{abuseDecision.ErrorCode}\",\"riskScore\":{abuseDecision.RiskScore}}}", ipAddress, correlationId, "DENIED");
                    throw new BusinessException(abuseDecision.Reason ?? "Quá nhiều yêu cầu đăng ký từ địa chỉ mạng này.", abuseDecision.ErrorCode ?? "ERR_ABUSE_REGISTRATION_RATE_LIMIT");
                }
            }

            var authMode = string.IsNullOrWhiteSpace(targetOrg.CustomerAuthMode)
                ? "ISOLATED"
                : targetOrg.CustomerAuthMode.Trim().ToUpperInvariant();
            var effectiveEcoId = authMode == "ECOSYSTEM_SSO" ? targetOrg.EcosystemId : null;
            var passwordHash = JwtTokenService.HashPassword(request.Password);
            var userId = Guid.NewGuid();

            try
            {
                await _repo.RegisterCustomerAsync(
                    userId,
                    targetOrg.OrganizationId,
                    effectiveEcoId,
                    authMode,
                    username,
                    passwordHash,
                    fullName,
                    phone,
                    email);
            }
            catch (SqlException ex) when (ex.Number == 50003)
            {
                throw new ConflictException(ex.Message, ex);
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
            catch (SqlException ex) when (ex.Number is >= 50000 and <= 50099)
            {
                throw new BusinessException(ex.Message);
            }

            // H3 (BUG-LIVE-003): Đồng bộ khách hàng Storefront sang CrmService qua S2S internal endpoint có xác thực X-Internal-Service-Key
            if (_httpFactory != null)
            {
                try
                {
                    var crmClient = _httpFactory.CreateClient("CrmInternalApi");
                    if (crmClient.BaseAddress != null)
                    {
                        using var syncReq = new HttpRequestMessage(HttpMethod.Post, "/api/customers/internal/sync-storefront");
                        syncReq.Headers.TryAddWithoutValidation("X-Organization-Id", targetOrg.OrganizationId.ToString());
                        syncReq.Headers.TryAddWithoutValidation(InternalServiceKeyGuard.HeaderName, InternalServiceKeyGuard.ResolveExpectedKey(_config));
                        syncReq.Content = JsonContent.Create(new
                        {
                            organizationId = targetOrg.OrganizationId,
                            fullName,
                            phone,
                            email,
                            username
                        });
                        using var syncRes = await crmClient.SendAsync(syncReq);
                        if (!syncRes.IsSuccessStatusCode)
                        {
                            var body = await syncRes.Content.ReadAsStringAsync();
                            _logger?.LogWarning(
                                "Đồng bộ khách hàng Storefront {Phone} (Org={OrgId}) sang CRM thất bại HTTP {Status}: {Body}",
                                phone, targetOrg.OrganizationId, (int)syncRes.StatusCode, body);
                        }
                    }
                }
                catch (Exception ex)
                {
                    _logger?.LogWarning(ex, "Lỗi kết nối khi đồng bộ khách hàng Storefront {Phone} (Org={OrgId}) sang CrmService.", phone, targetOrg.OrganizationId);
                }
            }

            // Cấp phiên & JWT ngay sau khi đăng ký thành công (AccountType = CUSTOMER, 0 quyền Staff!)
            var roles = new List<string> { "CUSTOMER" };
            var permissions = new List<string>();
            var industries = await _repo.GetOrganizationIndustriesAsync(targetOrg.OrganizationId);

            var rawRefresh = JwtTokenService.GenerateRefreshToken();
            var refreshHash = JwtTokenService.HashSha256(rawRefresh);
            var refreshDays = int.TryParse(_config["Jwt:RefreshTokenDays"], out var d) ? d : 7;

            var sessionId = await _repo.CreateSessionAndRefreshTokenAsync(
                Guid.NewGuid(),
                userId,
                refreshHash,
                DateTime.UtcNow.AddDays(refreshDays),
                ipAddress,
                userAgent ?? request.DeviceInfo);

            var (accessToken, expiresAtUtc) = _jwt.GenerateAccessToken(
                userId, username, email, roles, permissions,
                targetOrg.OrganizationId, targetOrg.OrganizationCode, "CUSTOMER", industries,
                permissionVersion: 1,
                moduleDataScopes: null,
                allowedWarehouses: null,
                allowedBranches: null,
                ecosystemId: effectiveEcoId,
                customerAuthMode: authMode,
                sessionId: sessionId);

            await TryAuditAsync(targetOrg.OrganizationId, userId, username, "CUSTOMER_REGISTER", "USER", userId.ToString(), username,
                $"{{\"orgCode\":\"{targetOrg.OrganizationCode}\",\"authMode\":\"{authMode}\"}}", ipAddress, correlationId, "SUCCESS");

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = rawRefresh,
                ExpiresAtUtc = expiresAtUtc,
                SessionId = sessionId,
                User = new UserSummaryDto
                {
                    UserId = userId,
                    Username = username,
                    DisplayName = fullName,
                    Email = email,
                    PhoneNumber = phone,
                    IsActive = true,
                    AccountType = "CUSTOMER",
                    OrganizationId = targetOrg.OrganizationId,
                    OrganizationCode = targetOrg.OrganizationCode,
                    OrganizationName = targetOrg.OrganizationName,
                    PrimaryIndustryCode = targetOrg.PrimaryIndustryCode,
                    EcosystemId = effectiveEcoId,
                    EcosystemCode = targetOrg.EcosystemCode,
                    EcosystemName = targetOrg.EcosystemName,
                    CustomerAuthMode = authMode,
                    IsCrossStoreEcosystemSso = false,
                    Industries = industries
                },
                Roles = roles,
                Permissions = permissions
            };
        }

        public async Task<AuthResponse> LoginAsync(
            LoginRequest request,
            string? ipAddress,
            Guid? headerOrganizationId = null,
            string? userAgent = null,
            string? correlationId = null)
        {
            if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password))
                throw new BusinessException("Username và Password không được để trống.");

            var normalized = request.Username.Trim().ToUpperInvariant();
            var user = await _repo.GetUserByNormalizedUsernameAsync(normalized);

            // Chống Account Enumeration: thông báo lỗi chung cho không tồn tại / bị khóa / sai mật khẩu
            if (user == null || !user.IsActive)
            {
                await TryAuditAsync(null, null, request.Username.Trim(), "LOGIN_FAILED", "USER", normalized, request.Username, "{\"reason\":\"inactive_or_not_found\"}", ipAddress, correlationId, "DENIED");
                throw new UnauthorizedException(GenericLoginError);
            }

            if (user.IsLocked && (!user.LockedUntilUtc.HasValue || user.LockedUntilUtc > DateTime.UtcNow))
            {
                await TryAuditAsync(user.OrganizationId, user.UserId, user.Username, "LOGIN_FAILED", "USER", user.UserId.ToString(), user.Username, "{\"reason\":\"locked\"}", ipAddress, correlationId, "DENIED");
                throw new UnauthorizedException(GenericLoginError);
            }

            var allowDevLegacy = _env.IsDevelopment();
            if (!JwtTokenService.VerifyPassword(request.Password, user.PasswordHash, allowDevLegacy))
            {
                await _repo.RecordLoginFailureAsync(user.UserId);
                await TryAuditAsync(user.OrganizationId, user.UserId, user.Username, "LOGIN_FAILED", "USER", user.UserId.ToString(), user.Username, "{\"reason\":\"invalid_password\"}", ipAddress, correlationId, "DENIED");
                throw new UnauthorizedException(GenericLoginError);
            }

            // Kiểm tra TOTP MFA nếu tài khoản đã kích hoạt MFA
            var mfa = await _repo.GetMfaByUserAsync(user.UserId);
            if (mfa != null && mfa.IsEnabled)
            {
                bool mfaValid = false;
                if (!string.IsNullOrWhiteSpace(request.TotpCode))
                {
                    var plainSecret = EnvelopeSecretProtector.Unprotect(mfa.SecretBase32, _config);
                    mfaValid = TotpHelper.VerifyTotp(plainSecret, request.TotpCode);
                }
                else if (!string.IsNullOrWhiteSpace(request.RecoveryCode))
                {
                    var codeHash = JwtTokenService.HashSha256(request.RecoveryCode.Trim().ToUpperInvariant());
                    mfaValid = await _repo.ConsumeRecoveryCodeAsync(user.UserId, codeHash);
                }
                else
                {
                    return new AuthResponse
                    {
                        MfaRequired = true,
                        User = new UserSummaryDto { UserId = user.UserId, Username = user.Username, AccountType = user.AccountType }
                    };
                }

                if (!mfaValid)
                {
                    await TryAuditAsync(user.OrganizationId, user.UserId, user.Username, "MFA_FAILED", "USER", user.UserId.ToString(), user.Username, "{\"method\":\"TOTP\"}", ipAddress, correlationId, "DENIED");
                    throw new UnauthorizedException("Mã xác thực 2 lớp (MFA/Recovery Code) không chính xác.");
                }
            }

            // Chặn đăng nhập nếu doanh nghiệp đang bị tạm khóa/đóng (trừ Platform SuperAdmin)
            if (!user.IsPlatformAdmin &&
                (string.Equals(user.LifecycleStatus, "SUSPENDED", StringComparison.OrdinalIgnoreCase)
                 || string.Equals(user.LifecycleStatus, "CLOSED", StringComparison.OrdinalIgnoreCase)))
            {
                await TryAuditAsync(user.OrganizationId, user.UserId, user.Username, "LOGIN_FAILED", "TENANT", (user.OrganizationId ?? Guid.Empty).ToString(), user.OrganizationCode, "{\"reason\":\"tenant_suspended\"}", ipAddress, correlationId, "DENIED");
                throw new UnauthorizedException("Doanh nghiệp của tài khoản này đang tạm ngừng hoạt động. Vui lòng liên hệ quản trị nền tảng.");
            }

            // Kiểm soát phạm vi đăng nhập Multi-Store / Ecosystem SSO vs Isolated (Platform SuperAdmin được phép đăng nhập toàn nền tảng)
            var requestedOrgId = request.OrganizationId ?? headerOrganizationId;
            OrganizationDto? targetOrg = null;
            if (requestedOrgId.HasValue && requestedOrgId.Value != Guid.Empty)
            {
                targetOrg = await _repo.GetOrganizationByIdAsync(requestedOrgId.Value);
                if (targetOrg == null && !user.IsPlatformAdmin)
                    throw new UnauthorizedException("Cửa hàng yêu cầu đăng nhập không tồn tại hoặc đã ngừng hoạt động.");
            }

            var scopeDecision = user.IsPlatformAdmin
                ? new LoginScopeDecision(true, targetOrg?.OrganizationId ?? user.OrganizationId, false, null)
                : TenantAuthPolicy.EvaluateLoginScope(
                    user.AccountType,
                    user.OrganizationId,
                    user.EcosystemId ?? user.OrgEcosystemId,
                    targetOrg?.OrganizationId,
                    targetOrg?.EcosystemId,
                    targetOrg?.CustomerAuthMode,
                    targetOrg?.OrganizationName);

            if (!scopeDecision.IsAllowed)
            {
                await TryAuditAsync(requestedOrgId ?? user.OrganizationId, user.UserId, user.Username, "ACCESS_DENIED", "TENANT", (requestedOrgId ?? Guid.Empty).ToString(), targetOrg?.OrganizationCode, "{\"reason\":\"cross_store_blocked\"}", ipAddress, correlationId, "DENIED");
                throw new UnauthorizedException(scopeDecision.DenialReason ?? "Tài khoản không được phép đăng nhập vào cửa hàng này.");
            }

            await _repo.RecordLoginSuccessAsync(user.UserId);

            var effectiveOrgId = scopeDecision.EffectiveOrganizationId ?? user.OrganizationId;
            var effectiveOrgCode = targetOrg?.OrganizationCode ?? user.OrganizationCode;
            var effectiveOrgName = targetOrg?.OrganizationName ?? user.OrganizationName;
            var effectivePrimaryIndustry = targetOrg?.PrimaryIndustryCode ?? user.PrimaryIndustryCode;
            var effectiveEcoId = targetOrg?.EcosystemId ?? user.EcosystemId ?? user.OrgEcosystemId;
            var effectiveEcoCode = targetOrg?.EcosystemCode ?? user.EcosystemCode;
            var effectiveEcoName = targetOrg?.EcosystemName ?? user.EcosystemName;
            var effectiveAuthMode = targetOrg?.CustomerAuthMode ?? user.CustomerAuthMode;

            var roles = await _repo.GetUserRolesAsync(user.UserId);
            var effective = await _iamRepo.GetEffectiveAuthorizationAsync(user.UserId);
            var permissions = effective?.Permissions ?? (await GetUserPermissionsAsync(user.UserId)).ToList();
            var industries = effectiveOrgId.HasValue
                ? await _repo.GetOrganizationIndustriesAsync(effectiveOrgId.Value)
                : new List<string>();

            var rawRefresh = JwtTokenService.GenerateRefreshToken();
            var refreshHash = JwtTokenService.HashSha256(rawRefresh);
            var refreshDays = int.TryParse(_config["Jwt:RefreshTokenDays"], out var d) ? d : 7;

            var sessionId = await _repo.CreateSessionAndRefreshTokenAsync(
                Guid.NewGuid(),
                user.UserId,
                refreshHash,
                DateTime.UtcNow.AddDays(refreshDays),
                ipAddress,
                userAgent ?? request.DeviceInfo);

            var (accessToken, expiresAtUtc) = _jwt.GenerateAccessToken(
                user.UserId, user.Username, user.Email, roles, permissions,
                effectiveOrgId, effectiveOrgCode, user.AccountType, industries,
                effective?.PermissionVersion ?? 1,
                effective?.ModuleDataScopes,
                effective?.AllowedWarehouses,
                effective?.AllowedBranches,
                effectiveEcoId,
                effectiveAuthMode,
                sessionId,
                isPlatformAdmin: user.IsPlatformAdmin,
                departmentId: user.DepartmentId);

            await TryAuditAsync(effectiveOrgId, user.UserId, user.Username, "LOGIN_SUCCESS", "SESSION", sessionId.ToString(), user.Username,
                $"{{\"accountType\":\"{user.AccountType}\",\"orgCode\":\"{effectiveOrgCode}\",\"isPlatformAdmin\":{(user.IsPlatformAdmin ? "true" : "false")}}}", ipAddress, correlationId, "SUCCESS");

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = rawRefresh,
                ExpiresAtUtc = expiresAtUtc,
                SessionId = sessionId,
                User = new UserSummaryDto
                {
                    UserId = user.UserId,
                    Username = user.Username,
                    DisplayName = user.DisplayName,
                    Email = user.Email,
                    IsActive = user.IsActive,
                    AccountType = user.AccountType,
                    OrganizationId = effectiveOrgId,
                    OrganizationCode = effectiveOrgCode,
                    OrganizationName = effectiveOrgName,
                    PrimaryIndustryCode = effectivePrimaryIndustry,
                    EcosystemId = effectiveEcoId,
                    EcosystemCode = effectiveEcoCode,
                    EcosystemName = effectiveEcoName,
                    CustomerAuthMode = effectiveAuthMode,
                    IsCrossStoreEcosystemSso = scopeDecision.IsCrossStoreEcosystemSso,
                    IsPlatformAdmin = user.IsPlatformAdmin,
                    DepartmentId = user.DepartmentId,
                    BranchId = user.BranchId,
                    MustChangePassword = user.MustChangePassword,
                    StorefrontMode = user.StorefrontMode,
                    Industries = industries
                },
                Roles = roles,
                Permissions = permissions
            };
        }

        public async Task<IEnumerable<string>> GetUserPermissionsAsync(Guid userId)
        {
            var rows = await _repo.GetUserPermissionRowsAsync(userId);
            var list = new List<string>();
            foreach (var r in rows)
            {
                var dict = (IDictionary<string, object>)r;
                if (dict.TryGetValue("PermissionCode", out var code) && code != null)
                    list.Add(code.ToString()!);
            }
            return list;
        }

        public Task<IEnumerable<dynamic>> GetUserMenusAsync(Guid userId) =>
            _repo.GetUserMenusAsync(userId);

        /// <summary>
        /// Vá P0-3: Tái nạp toàn bộ OrganizationId, AccountType, Ecosystem, PermissionVersion, DataScopes & SessionId khi xoay Refresh Token.
        /// Tuyệt đối không để CUSTOMER biến thành STAFF hay mất phạm vi kho!
        /// </summary>
        public async Task<AuthResponse> RefreshTokenAsync(RefreshTokenRequest request, string? ipAddress)
        {
            if (string.IsNullOrWhiteSpace(request.RefreshToken))
                throw new BusinessException("RefreshToken không được để trống.");

            var currentHash = JwtTokenService.HashSha256(request.RefreshToken.Trim());
            var newRawRefresh = JwtTokenService.GenerateRefreshToken();
            var newHash = JwtTokenService.HashSha256(newRawRefresh);
            var refreshDays = int.TryParse(_config["Jwt:RefreshTokenDays"], out var d) ? d : 7;

            UserRecord? user;
            try
            {
                user = await _repo.RotateRefreshTokenAsync(
                    currentHash,
                    Guid.NewGuid(),
                    newHash,
                    DateTime.UtcNow.AddDays(refreshDays),
                    ipAddress);
            }
            catch (SqlException ex) when (ex.Number is 50001 or 50002 or 50008)
            {
                throw new UnauthorizedException(ex.Message);
            }

            if (user == null || !user.IsActive || (user.IsLocked && (!user.LockedUntilUtc.HasValue || user.LockedUntilUtc > DateTime.UtcNow)))
                throw new UnauthorizedException("Tài khoản không còn hoạt động hoặc đã bị khóa.");

            var roles = await _repo.GetUserRolesAsync(user.UserId);
            var effective = await _iamRepo.GetEffectiveAuthorizationAsync(user.UserId);
            var permissions = effective?.Permissions ?? (await GetUserPermissionsAsync(user.UserId)).ToList();
            var industries = user.OrganizationId.HasValue
                ? await _repo.GetOrganizationIndustriesAsync(user.OrganizationId.Value)
                : new List<string>();

            var effectiveEcoId = user.EcosystemId ?? user.OrgEcosystemId;
            var (accessToken, expiresAtUtc) = _jwt.GenerateAccessToken(
                user.UserId,
                user.Username,
                user.Email,
                roles,
                permissions,
                user.OrganizationId,
                user.OrganizationCode,
                user.AccountType,
                industries,
                effective?.PermissionVersion ?? 1,
                effective?.ModuleDataScopes,
                effective?.AllowedWarehouses,
                effective?.AllowedBranches,
                effectiveEcoId,
                user.CustomerAuthMode,
                user.SessionId,
                isPlatformAdmin: user.IsPlatformAdmin,
                departmentId: user.DepartmentId);

            return new AuthResponse
            {
                AccessToken = accessToken,
                RefreshToken = newRawRefresh,
                ExpiresAtUtc = expiresAtUtc,
                SessionId = user.SessionId,
                User = new UserSummaryDto
                {
                    UserId = user.UserId,
                    Username = user.Username,
                    DisplayName = user.DisplayName,
                    Email = user.Email,
                    IsActive = user.IsActive,
                    AccountType = user.AccountType,
                    OrganizationId = user.OrganizationId,
                    OrganizationCode = user.OrganizationCode,
                    OrganizationName = user.OrganizationName,
                    PrimaryIndustryCode = user.PrimaryIndustryCode,
                    EcosystemId = effectiveEcoId,
                    EcosystemCode = user.EcosystemCode,
                    EcosystemName = user.EcosystemName,
                    CustomerAuthMode = user.CustomerAuthMode,
                    Industries = industries
                },
                Roles = roles,
                Permissions = permissions
            };
        }

        public async Task LogoutAsync(RefreshTokenRequest request, string? currentSid = null)
        {
            if (!string.IsNullOrWhiteSpace(request.RefreshToken))
            {
                var hash = JwtTokenService.HashSha256(request.RefreshToken.Trim());
                await _repo.LogoutByTokenHashAsync(hash);
            }
            if (!string.IsNullOrWhiteSpace(currentSid))
            {
                await _cache.SetAsync($"iam:revoked_sid:{currentSid}", true, TimeSpan.FromMinutes(30));
            }
        }

        public Task<List<UserSessionDto>> GetMySessionsAsync(Guid userId) =>
            _repo.GetSessionsByUserAsync(userId);

        public async Task RevokeSessionAsync(Guid sessionId, Guid targetUserId, Guid? actorId, string? actorName, string? correlationId)
        {
            try
            {
                await _repo.RevokeSessionAsync(sessionId, targetUserId, "Thu hồi phiên theo yêu cầu", actorId, actorName, correlationId);
                await _cache.SetAsync($"iam:revoked_sid:{sessionId}", true, TimeSpan.FromMinutes(30));
            }
            catch (SqlException ex) when (ex.Number == 50001)
            {
                throw new NotFoundException(ex.Message);
            }
        }

        public async Task<int> RevokeAllSessionsAsync(Guid targetUserId, Guid? actorId, string? actorName, string? correlationId)
        {
            var sessions = await _repo.GetSessionsByUserAsync(targetUserId);
            var count = await _repo.RevokeAllSessionsAsync(targetUserId, "Đăng xuất tất cả thiết bị", actorId, actorName, correlationId);
            foreach (var s in sessions.Where(x => !x.IsRevoked))
                await _cache.SetAsync($"iam:revoked_sid:{s.SessionId}", true, TimeSpan.FromMinutes(30));
            await _cache.RemoveAsync($"iam:perm:{targetUserId:N}");
            return count;
        }

        public async Task ChangePasswordAsync(Guid userId, string username, ChangePasswordRequest req, string? correlationId)
        {
            if (string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 8)
                throw new BusinessException("Mật khẩu mới phải có tối thiểu 8 ký tự.");

            var user = await _repo.GetUserByNormalizedUsernameAsync(username.Trim().ToUpperInvariant())
                ?? throw new NotFoundException("Không tìm thấy tài khoản.");

            if (!JwtTokenService.VerifyPassword(req.CurrentPassword, user.PasswordHash, _env.IsDevelopment()))
                throw new BusinessException("Mật khẩu hiện tại không chính xác.");

            var newHash = JwtTokenService.HashPassword(req.NewPassword);
            try
            {
                await _repo.ChangePasswordAsync(userId, newHash, correlationId);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
            await _cache.RemoveAsync($"iam:perm:{userId:N}");
        }

        public async Task<object> RequestPasswordResetAsync(ForgotPasswordRequest req, string? ipAddress)
        {
            if (string.IsNullOrWhiteSpace(req.Username))
                throw new BusinessException("Vui lòng nhập tên đăng nhập.");

            var user = await _repo.GetUserByNormalizedUsernameAsync(req.Username.Trim().ToUpperInvariant());
            string? devPreviewToken = null;
            if (user != null && user.IsActive)
            {
                var rawToken = JwtTokenService.GenerateRefreshToken();
                var hash = JwtTokenService.HashSha256(rawToken);
                await _repo.CreateResetTokenAsync(user.UserId, hash, DateTime.UtcNow.AddMinutes(15), ipAddress);
                if (_env.IsDevelopment()) devPreviewToken = rawToken;
            }

            // Phản hồi chung chống lộ tài khoản tồn tại hay không
            return new
            {
                message = "Nếu tài khoản tồn tại, hướng dẫn đặt lại mật khẩu (hiệu lực 15 phút, dùng 1 lần) đã được phát hành.",
                devResetToken = devPreviewToken
            };
        }

        public async Task ResetPasswordAsync(ResetPasswordRequest req, string? correlationId)
        {
            if (string.IsNullOrWhiteSpace(req.ResetToken) || string.IsNullOrWhiteSpace(req.NewPassword) || req.NewPassword.Length < 8)
                throw new BusinessException("Token đặt lại mật khẩu và mật khẩu mới (>= 8 ký tự) là bắt buộc.");

            var hash = JwtTokenService.HashSha256(req.ResetToken.Trim());
            var newPwdHash = JwtTokenService.HashPassword(req.NewPassword);
            try
            {
                await _repo.ConsumeResetTokenAsync(hash, newPwdHash, correlationId);
            }
            catch (SqlException ex) when (ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public async Task<object> EnrollMfaTotpAsync(Guid userId, string username)
        {
            var secret = TotpHelper.GenerateBase32Secret();
            var encryptedSecret = EnvelopeSecretProtector.Protect(secret, _config);
            await _repo.UpsertMfaTotpAsync(userId, encryptedSecret, isEnabled: false);
            var uri = TotpHelper.BuildOtpAuthUri("ERP ELITE", username, secret);
            return new { secretBase32 = secret, otpAuthUri = uri, isEnabled = false };
        }

        public async Task<object> VerifyAndEnableMfaAsync(Guid userId, string username, string code, string? correlationId)
        {
            var rec = await _repo.GetMfaByUserAsync(userId)
                ?? throw new BusinessException("Chưa khởi tạo khóa MFA. Vui lòng gọi enroll trước.");

            var plainSecret = EnvelopeSecretProtector.Unprotect(rec.SecretBase32, _config);
            if (!TotpHelper.VerifyTotp(plainSecret, code))
                throw new BusinessException("Mã xác thực 6 số TOTP không hợp lệ.");

            var recoveryCodes = TotpHelper.GenerateRecoveryCodes(8);
            try
            {
                for (int i = 0; i < recoveryCodes.Count; i++)
                {
                    var h = JwtTokenService.HashSha256(recoveryCodes[i]);
                    await _repo.SaveRecoveryCodeAsync(userId, h, clearOld: i == 0);
                }
                var encryptedSecret = EnvelopeSecretProtector.Protect(plainSecret, _config);
                await _repo.UpsertMfaTotpAsync(userId, encryptedSecret, isEnabled: true);
            }
            catch (SqlException ex)
            {
                _logger?.LogError(ex, "Lỗi kích hoạt MFA TOTP / lưu recovery codes cho UserId={UserId}", userId);
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }

            await TryAuditAsync(null, userId, username, "MFA_ENABLED", "USER", userId.ToString(), username, "{\"method\":\"TOTP\"}", null, correlationId, "SUCCESS");
            return new { isEnabled = true, recoveryCodes };
        }

        public async Task DisableMfaAsync(Guid userId, string? correlationId) =>
            await _repo.DisableMfaAsync(userId, correlationId);

        public async Task<object> GetMfaStatusAsync(Guid userId)
        {
            var rec = await _repo.GetMfaByUserAsync(userId);
            return new { isEnabled = rec?.IsEnabled == true, verifiedAtUtc = rec?.VerifiedAtUtc };
        }

        public Task<List<OrganizationDto>> GetOrganizationsAsync() =>
            _repo.GetOrganizationsAsync();

        private async Task TryAuditAsync(
            Guid? orgId, Guid? actorId, string? actorName, string action, string targetType,
            string targetId, string? targetName, string? json, string? ip, string? cid, string outcome)
        {
            try
            {
                await _repo.WriteSecurityAuditAsync(orgId, actorId, actorName, action, targetType, targetId, targetName, json, ip, cid, outcome);
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Không thể ghi security audit event {ActionType} cho {TargetId}", action, targetId);
            }
        }
    }
}
