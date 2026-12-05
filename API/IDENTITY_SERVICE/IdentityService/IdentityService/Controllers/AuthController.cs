using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Middleware;
using ERP.BuildingBlocks.Security.Authorization;
using IdentityService.Infrastructure.Security;
using IdentityService.Models;
using IdentityService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace IdentityService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly AuthService _authService;
        private readonly CurrentUserContext _current;
        private readonly JwtTokenService _jwt;

        public AuthController(AuthService authService, CurrentUserContext current, JwtTokenService jwt)
        {
            _authService = authService;
            _current = current;
            _jwt = jwt;
        }

        private string? CorrelationId => HttpContext.Items[CorrelationIdMiddleware.HeaderName]?.ToString();

        [HttpGet("/.well-known/jwks.json")]
        [AllowAnonymous]
        public IActionResult GetJwks() => Ok(_jwt.GetJwksDocument());

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var ua = Request.Headers.UserAgent.FirstOrDefault();
            Guid? headerOrgId = null;
            if (Request.Headers.TryGetValue("X-Organization-Id", out var rawOrg)
                && Guid.TryParse(rawOrg.FirstOrDefault(), out var parsedOrg))
            {
                headerOrgId = parsedOrg;
            }
            var result = await _authService.LoginAsync(request, ip, headerOrgId, ua, CorrelationId);
            return Ok(ApiResponse<AuthResponse>.Ok(result, result.MfaRequired ? "Yêu cầu mã xác thực 2 lớp (MFA)." : "Đăng nhập thành công."));
        }

        [HttpPost("register-customer")]
        [AllowAnonymous]
        public async Task<IActionResult> RegisterCustomer([FromBody] RegisterCustomerRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var ua = Request.Headers.UserAgent.FirstOrDefault();
            Guid? headerOrgId = null;
            if (Request.Headers.TryGetValue("X-Organization-Id", out var rawOrg)
                && Guid.TryParse(rawOrg.FirstOrDefault(), out var parsedOrg))
            {
                headerOrgId = parsedOrg;
            }
            var result = await _authService.RegisterCustomerAsync(request, ip, headerOrgId, ua, CorrelationId);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Đăng ký tài khoản khách hàng thành công."));
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        public async Task<IActionResult> Refresh([FromBody] RefreshTokenRequest request)
        {
            var ip = HttpContext.Connection.RemoteIpAddress?.ToString();
            var result = await _authService.RefreshTokenAsync(request, ip);
            return Ok(ApiResponse<AuthResponse>.Ok(result, "Cấp mới Access/Refresh Token (Rotation) thành công."));
        }

        [HttpPost("logout")]
        [AllowAnonymous]
        public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest request)
        {
            await _authService.LogoutAsync(request, _current.SessionId);
            return Ok(ApiResponse<object?>.Ok(null, "Đăng xuất và thu hồi phiên thành công."));
        }

        [HttpPost("change-password")]
        [Authorize]
        public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req)
        {
            if (!_current.UserId.HasValue || string.IsNullOrWhiteSpace(_current.Username))
                return Unauthorized(ApiResponse<object>.Fail("Chưa xác thực."));
            await _authService.ChangePasswordAsync(_current.UserId.Value, _current.Username, req, CorrelationId);
            return Ok(ApiResponse<object?>.Ok(null, "Đổi mật khẩu thành công. Toàn bộ phiên cũ đã được thu hồi."));
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest req)
        {
            var res = await _authService.RequestPasswordResetAsync(req, HttpContext.Connection.RemoteIpAddress?.ToString());
            return Ok(ApiResponse<object>.Ok(res));
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest req)
        {
            await _authService.ResetPasswordAsync(req, CorrelationId);
            return Ok(ApiResponse<object?>.Ok(null, "Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại."));
        }

        [HttpGet("me")]
        [Authorize]
        public async Task<IActionResult> Me()
        {
            var sub = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
            var username = User.Identity?.Name ?? User.FindFirstValue("unique_name");
            var roles = User.FindAll(ClaimTypes.Role).Select(c => c.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            var jwtPerms = User.FindAll("perm").Select(c => c.Value).ToList();

            var effectivePerms = new HashSet<string>(jwtPerms, StringComparer.OrdinalIgnoreCase);
            if (Guid.TryParse(sub, out var userId))
            {
                var dbPerms = await _authService.GetUserPermissionsAsync(userId);
                foreach (var p in dbPerms)
                {
                    if (!string.IsNullOrWhiteSpace(p))
                        effectivePerms.Add(p);
                }
            }

            return Ok(ApiResponse<object>.Ok(new
            {
                userId = sub,
                username,
                sessionId = _current.SessionId,
                roles,
                permissions = effectivePerms.OrderBy(p => p).ToList()
            }, "Lấy thông tin người dùng thành công."));
        }

        // Vá P0-1: Bắt buộc xác thực và chỉ cho phép xem quyền của chính mình hoặc Admin có identity.users.manage
        [HttpGet("permissions/{userId:guid}")]
        [Authorize]
        public async Task<IActionResult> GetPermissions(Guid userId)
        {
            if (_current.UserId != userId && !_current.HasPermission("identity.users.manage"))
                return Forbid();
            var perms = await _authService.GetUserPermissionsAsync(userId);
            return Ok(ApiResponse<IEnumerable<string>>.Ok(perms, "Lấy danh sách quyền thành công."));
        }

        [HttpGet("menus/{userId:guid}")]
        [Authorize]
        public async Task<IActionResult> GetMenus(Guid userId)
        {
            if (_current.UserId != userId && !_current.HasPermission("identity.users.manage"))
                return Forbid();
            var menus = await _authService.GetUserMenusAsync(userId);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(menus, "Lấy menu theo phân quyền thành công."));
        }

        // --- Session Management ---
        [HttpGet("/api/me/sessions")]
        [Authorize]
        public async Task<IActionResult> GetMySessions()
        {
            if (!_current.UserId.HasValue) return Unauthorized();
            var list = await _authService.GetMySessionsAsync(_current.UserId.Value);
            return Ok(ApiResponse<List<UserSessionDto>>.Ok(list, "Lấy danh sách phiên đăng nhập thành công."));
        }

        [HttpDelete("/api/me/sessions/{sessionId:guid}")]
        [Authorize]
        public async Task<IActionResult> RevokeMySession(Guid sessionId)
        {
            if (!_current.UserId.HasValue) return Unauthorized();
            await _authService.RevokeSessionAsync(sessionId, _current.UserId.Value, _current.UserId, _current.Username, CorrelationId);
            return Ok(ApiResponse<object?>.Ok(null, "Đã thu hồi phiên đăng nhập."));
        }

        [HttpPost("/api/me/sessions/revoke-all")]
        [Authorize]
        public async Task<IActionResult> RevokeAllMySessions()
        {
            if (!_current.UserId.HasValue) return Unauthorized();
            var count = await _authService.RevokeAllSessionsAsync(_current.UserId.Value, _current.UserId, _current.Username, CorrelationId);
            return Ok(ApiResponse<object>.Ok(new { revokedCount = count }, "Đã đăng xuất khỏi toàn bộ thiết bị."));
        }

        // --- MFA TOTP ---
        [HttpGet("/api/me/mfa")]
        [Authorize]
        public async Task<IActionResult> GetMfaStatus()
        {
            if (!_current.UserId.HasValue) return Unauthorized();
            var status = await _authService.GetMfaStatusAsync(_current.UserId.Value);
            return Ok(ApiResponse<object>.Ok(status));
        }

        [HttpPost("/api/me/mfa/enroll")]
        [Authorize]
        public async Task<IActionResult> EnrollMfa()
        {
            if (!_current.UserId.HasValue || string.IsNullOrWhiteSpace(_current.Username)) return Unauthorized();
            var data = await _authService.EnrollMfaTotpAsync(_current.UserId.Value, _current.Username);
            return Ok(ApiResponse<object>.Ok(data, "Đã khởi tạo khóa TOTP. Quét mã QR và xác nhận mã 6 số để kích hoạt."));
        }

        [HttpPost("/api/me/mfa/verify")]
        [Authorize]
        public async Task<IActionResult> VerifyMfa([FromBody] MfaVerifyRequest req)
        {
            if (!_current.UserId.HasValue || string.IsNullOrWhiteSpace(_current.Username)) return Unauthorized();
            var data = await _authService.VerifyAndEnableMfaAsync(_current.UserId.Value, _current.Username, req.Code, CorrelationId);
            return Ok(ApiResponse<object>.Ok(data, "Đã kích hoạt bảo mật 2 lớp (TOTP MFA) thành công."));
        }

        [HttpPost("/api/me/mfa/disable")]
        [Authorize]
        public async Task<IActionResult> DisableMfa()
        {
            if (!_current.UserId.HasValue) return Unauthorized();
            await _authService.DisableMfaAsync(_current.UserId.Value, CorrelationId);
            return Ok(ApiResponse<object?>.Ok(null, "Đã tắt bảo mật 2 lớp (MFA)."));
        }

        [HttpGet("/api/organizations")]
        [AllowAnonymous]
        public async Task<IActionResult> GetOrganizations()
        {
            var orgs = await _authService.GetOrganizationsAsync();
            return Ok(ApiResponse<List<OrganizationDto>>.Ok(orgs, "Lấy danh sách tổ chức & ngành nghề thành công."));
        }
    }
}
