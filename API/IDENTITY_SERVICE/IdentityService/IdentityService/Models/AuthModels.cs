namespace IdentityService.Models
{
    public class LoginRequest
    {
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string? DeviceInfo { get; set; }
        public Guid? OrganizationId { get; set; }
        public string? TotpCode { get; set; }
        public string? RecoveryCode { get; set; }
    }

    public class RegisterCustomerRequest
    {
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string? Username { get; set; }
        public string? Email { get; set; }
        public string Password { get; set; } = string.Empty;
        public Guid? OrganizationId { get; set; }
        public string? DeviceInfo { get; set; }
    }

    public class RefreshTokenRequest
    {
        public string RefreshToken { get; set; } = string.Empty;
    }

    public class ChangePasswordRequest
    {
        public string CurrentPassword { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class ForgotPasswordRequest
    {
        public string Username { get; set; } = string.Empty;
    }

    public class ResetPasswordRequest
    {
        public string ResetToken { get; set; } = string.Empty;
        public string NewPassword { get; set; } = string.Empty;
    }

    public class MfaVerifyRequest
    {
        public string Code { get; set; } = string.Empty;
    }

    public class UpdateUserStatusRequest
    {
        public bool IsActive { get; set; } = true;
        public bool IsLocked { get; set; } = false;
    }

    public class UserSessionDto
    {
        public Guid SessionId { get; set; }
        public Guid UserId { get; set; }
        public DateTime LoginAtUtc { get; set; }
        public DateTime ExpiredAtUtc { get; set; }
        public DateTime? LogoutAtUtc { get; set; }
        public bool IsRevoked { get; set; }
        public DateTime? RevokedAtUtc { get; set; }
        public string? RevokedReason { get; set; }
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }
    }

    public class MfaRecordDto
    {
        public Guid MfaMethodId { get; set; }
        public Guid UserId { get; set; }
        public string MethodType { get; set; } = "TOTP";
        public string SecretBase32 { get; set; } = string.Empty;
        public bool IsEnabled { get; set; }
        public DateTime? VerifiedAtUtc { get; set; }
    }

    public class AuthResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string RefreshToken { get; set; } = string.Empty;
        public DateTime ExpiresAtUtc { get; set; }
        public Guid? SessionId { get; set; }
        public bool MfaRequired { get; set; }
        public UserSummaryDto User { get; set; } = new();
        public List<string> Roles { get; set; } = new();
        public List<string> Permissions { get; set; } = new();
    }

    public class UserSummaryDto
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public bool IsActive { get; set; }
        public string AccountType { get; set; } = "STAFF"; // STAFF | CUSTOMER
        public Guid? OrganizationId { get; set; }
        public string? OrganizationCode { get; set; }
        public string? OrganizationName { get; set; }
        public string? PrimaryIndustryCode { get; set; }
        public Guid? EcosystemId { get; set; }
        public string? EcosystemCode { get; set; }
        public string? EcosystemName { get; set; }
        public string CustomerAuthMode { get; set; } = "ISOLATED";
        public bool IsCrossStoreEcosystemSso { get; set; }
        public bool IsPlatformAdmin { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? BranchId { get; set; }
        public bool MustChangePassword { get; set; }
        public string StorefrontMode { get; set; } = "ECOMMERCE";
        public List<string> Industries { get; set; } = new();
    }

    public class UserRecord
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? DisplayName { get; set; }
        public string PasswordHash { get; set; } = string.Empty;
        public string? Email { get; set; }
        public bool IsActive { get; set; }
        public bool IsLocked { get; set; }
        public DateTime? LockedUntilUtc { get; set; }
        public Guid? OrganizationId { get; set; }
        public string AccountType { get; set; } = "STAFF";
        public string? OrganizationCode { get; set; }
        public string? OrganizationName { get; set; }
        public string? OrganizationSlug { get; set; }
        public Guid? EcosystemId { get; set; }
        public Guid? OrgEcosystemId { get; set; }
        public string CustomerAuthMode { get; set; } = "ISOLATED";
        public string? PrimaryIndustryCode { get; set; }
        public int? StorefrontPort { get; set; }
        public int? AdminPort { get; set; }
        public string? EcosystemCode { get; set; }
        public string? EcosystemName { get; set; }
        public Guid? SessionId { get; set; }
        public bool IsPlatformAdmin { get; set; }
        public Guid? DepartmentId { get; set; }
        public Guid? BranchId { get; set; }
        public bool MustChangePassword { get; set; }
        public string LifecycleStatus { get; set; } = "ACTIVE";
        public string StorefrontMode { get; set; } = "ECOMMERCE";
    }

    public class OrganizationIndustryDto
    {
        public Guid OrganizationId { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string IndustryName { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
    }

    public class OrganizationDto
    {
        public Guid OrganizationId { get; set; }
        public string OrganizationCode { get; set; } = string.Empty;
        public string OrganizationName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string? Tagline { get; set; }
        public string PrimaryColor { get; set; } = "#6366f1";
        public string? Hotline { get; set; }
        public string? Headquarters { get; set; }
        public bool IsActive { get; set; }
        public string? PrimaryIndustryCode { get; set; }
        public Guid? EcosystemId { get; set; }
        public string? EcosystemCode { get; set; }
        public string? EcosystemName { get; set; }
        public string CustomerAuthMode { get; set; } = "ISOLATED";
        public int? StorefrontPort { get; set; }
        public int? AdminPort { get; set; }
        public List<OrganizationIndustryDto> Industries { get; set; } = new();
    }
}
