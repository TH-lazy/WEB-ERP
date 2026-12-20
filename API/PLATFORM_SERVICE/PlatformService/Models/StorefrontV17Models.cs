using System.ComponentModel.DataAnnotations;

namespace PlatformService.Models
{
    public sealed class TenantFeatureOverrideRequest
    {
        [Required, StringLength(80, MinimumLength = 3)]
        public string FeatureCode { get; set; } = string.Empty;
        public bool IsEnabled { get; set; } = true;
        public DateTime? ExpiresAtUtc { get; set; }
        public string? Notes { get; set; }
    }

    public sealed class UpsertThemeCatalogRequest
    {
        [Required, StringLength(60, MinimumLength = 3)]
        public string ThemeCode { get; set; } = string.Empty;
        [Required, StringLength(150, MinimumLength = 2)]
        public string ThemeName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string Category { get; set; } = "GENERAL";
        public string CompatibleIndustriesJson { get; set; } = "[\"*\"]";
        public string EngineType { get; set; } = "SECTION_JSON";
        public string PricingTier { get; set; } = "FREE";
        public decimal PriceVnd { get; set; }
        public string CurrentVersion { get; set; } = "1.0.0";
        public string? PreviewImageUrl { get; set; }
        public string DefaultTokensJson { get; set; } = "{}";
        public string DefaultSectionsJson { get; set; } = "[]";
        public string? BundleEntryUrl { get; set; }
        public string? SriHash { get; set; }
        public bool IsPrivate { get; set; }
        public Guid? PrivateOrgId { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class UpdateStorefrontSettingsRequest
    {
        public string? ActiveThemeCode { get; set; }
        public string? StorefrontMode { get; set; }
        public string? EngineType { get; set; }
        public bool? ShowPricesOnShowcase { get; set; }
        public string? InquiryContactPhone { get; set; }
        public string? InquiryZaloUrl { get; set; }
        public bool RotateHeadlessApiKey { get; set; }
        public string? AllowedCorsOriginsJson { get; set; }
        public string? SeoMetaJson { get; set; }
    }

    public sealed class SavePageLayoutDraftRequest
    {
        [Required]
        public string PageType { get; set; } = "HOME"; // HOME | PLP | PDP | QR_MENU
        [Required]
        public string ThemeCode { get; set; } = "universal-showcase";
        public string DesignTokensJson { get; set; } = "{}";
        public string SectionsJson { get; set; } = "[]";
        public string? CustomContentJson { get; set; }
    }

    public sealed class CreateStorefrontInquiryRequest
    {
        public Guid? OrganizationId { get; set; }
        public Guid? ProductRef { get; set; }
        public string? ProductName { get; set; }
        [Required, StringLength(150, MinimumLength = 2)]
        public string CustomerName { get; set; } = string.Empty;
        [Required, StringLength(40, MinimumLength = 8)]
        public string CustomerPhone { get; set; } = string.Empty;
        public string? CustomerEmail { get; set; }
        public decimal RequestedQty { get; set; } = 1m;
        public string? Message { get; set; }
    }
}
