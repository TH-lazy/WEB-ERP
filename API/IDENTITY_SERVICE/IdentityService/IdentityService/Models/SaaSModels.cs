namespace IdentityService.Models
{
    public class ProvisionOrganizationRequest
    {
        public string OrganizationCode { get; set; } = string.Empty;
        public string OrganizationName { get; set; } = string.Empty;
        public string Slug { get; set; } = string.Empty;
        public string PrimaryIndustryCode { get; set; } = "IND-MOBILE";
        public string? IndustryName { get; set; }
        public string StorefrontMode { get; set; } = "ECOMMERCE"; // DISABLED | ECOMMERCE | QR_ORDER | SHOWCASE_CATALOG
        public string PrimaryColor { get; set; } = "#2563eb";
        public string? Hotline { get; set; }
        public string? Headquarters { get; set; }
        public string? OwnerEmail { get; set; }
        public string? OwnerPhone { get; set; }
        public string? TaxCode { get; set; }
        // License config
        public string PlanCode { get; set; } = "STARTER"; // STARTER | GROWTH | ENTERPRISE
        public string BillingCycle { get; set; } = "YEARLY";
        public int DurationDays { get; set; } = 365;
        public string LicenseStatus { get; set; } = "ACTIVE"; // TRIAL | ACTIVE
        // First Tenant Admin account
        public string AdminUsername { get; set; } = string.Empty;
        public string AdminPassword { get; set; } = string.Empty;
        public string AdminDisplayName { get; set; } = string.Empty;
        public string? DefaultWarehouseCode { get; set; }
    }

    public class UpdateOrganizationStatusRequest
    {
        public string? LifecycleStatus { get; set; } // ACTIVE | SUSPENDED | CLOSED
        public string? StorefrontMode { get; set; }  // DISABLED | ECOMMERCE | QR_ORDER | SHOWCASE_CATALOG
        public string? SuspendedReason { get; set; }
        public string? OrganizationName { get; set; }
        public string? PrimaryColor { get; set; }
    }

    public class UpsertDepartmentRequest
    {
        public Guid? DepartmentId { get; set; }
        public Guid? BranchId { get; set; }
        public string DepartmentCode { get; set; } = string.Empty;
        public string DepartmentName { get; set; } = string.Empty;
        public Guid? DefaultRoleId { get; set; }
        public string DefaultDataScope { get; set; } = "BRANCH";
        public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpsertBranchRequest
    {
        public Guid? BranchId { get; set; }
        public string BranchCode { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string? AddressLine { get; set; }
        public string? PhoneNumber { get; set; }
        public string? DefaultWarehouseRef { get; set; }
        public bool IsHeadquarters { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public class UpsertTenantDomainRequest
    {
        public string DomainType { get; set; } = "CUSTOM_DOMAIN"; // SUBDOMAIN | CUSTOM_DOMAIN
        public string Hostname { get; set; } = string.Empty;
        public bool IsPrimary { get; set; }
    }

    public class AssignUserOrgUnitRequest
    {
        public Guid? DepartmentId { get; set; }
        public Guid? BranchId { get; set; }
    }
}
