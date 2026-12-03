namespace ProductService.Models
{
    public class ProductImageDto
    {
        public Guid ProductImageId { get; set; }
        public Guid ProductId { get; set; }
        public string ImageUrl { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
    }

    public class AddProductImageRequest
    {
        public string ImageUrl { get; set; } = string.Empty;
        public int? DisplayOrder { get; set; }
        public bool SetAsPrimary { get; set; }
    }

    public class ReorderProductImagesRequest
    {
        public List<Guid> OrderedImageIds { get; set; } = new();
    }

    public class StorefrontDisplayConfigDto
    {
        public Guid ConfigId { get; set; }
        public Guid OrganizationId { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string LayoutPreset { get; set; } = "STANDARD";
        public string ConfigJson { get; set; } = "{}";
        public bool IsActive { get; set; } = true;
        public string? UpdatedBy { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public class UpsertStorefrontDisplayConfigRequest
    {
        public Guid? OrganizationId { get; set; }
        public string IndustryCode { get; set; } = string.Empty;
        public string ConfigJson { get; set; } = "{}";
    }
}
