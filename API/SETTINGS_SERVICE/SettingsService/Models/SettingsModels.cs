namespace SettingsService.Models
{
    public class SettingGroupDto
    {
        public string GroupCode { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class SettingDefinitionDto
    {
        public string SettingKey { get; set; } = string.Empty;
        public string GroupCode { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string DataType { get; set; } = "STRING";
        public string? DefaultValue { get; set; }
        public string? AllowedValuesJson { get; set; }
        public bool IsTenantOverridable { get; set; }
        public bool IsBranchOverridable { get; set; }
        public bool IsUserOverridable { get; set; }
        public bool IsSensitive { get; set; }
        public string? Description { get; set; }
        public int DisplayOrder { get; set; }
    }

    public class SettingDefinitionsResponse
    {
        public List<SettingGroupDto> Groups { get; set; } = new();
        public List<SettingDefinitionDto> Definitions { get; set; } = new();
    }

    public class EffectiveSettingDto
    {
        public string SettingKey { get; set; } = string.Empty;
        public string GroupCode { get; set; } = string.Empty;
        public string GroupName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string DataType { get; set; } = "STRING";
        public string? DefaultValue { get; set; }
        public string? AllowedValuesJson { get; set; }
        public bool IsTenantOverridable { get; set; }
        public bool IsBranchOverridable { get; set; }
        public bool IsUserOverridable { get; set; }
        public string? Description { get; set; }
        public string? SystemValue { get; set; }
        public string? TenantValue { get; set; }
        public string? BranchValue { get; set; }
        public string? UserValue { get; set; }
        public string? EffectiveValue { get; set; }
        public string EffectiveSource { get; set; } = "DEFAULT";
    }

    public class SettingKeyValueInput
    {
        public string SettingKey { get; set; } = string.Empty;
        public string? SettingValue { get; set; }
    }

    public class UpsertSettingsRequest
    {
        public List<SettingKeyValueInput> Items { get; set; } = new();
    }

    public class FeatureFlagDto
    {
        public string FeatureKey { get; set; } = string.Empty;
        public string FeatureName { get; set; } = string.Empty;
        public string ModuleCode { get; set; } = string.Empty;
        public bool DefaultEnabled { get; set; }
        public bool IsEnabled { get; set; }
        public string Source { get; set; } = "DEFAULT";
        public string? Description { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
        public string? UpdatedBy { get; set; }
    }

    public class ToggleFeatureRequest
    {
        public bool IsEnabled { get; set; }
    }

    public class SettingAuditLogDto
    {
        public long AuditId { get; set; }
        public string ScopeLevel { get; set; } = string.Empty;
        public Guid? OrganizationId { get; set; }
        public string? BranchCode { get; set; }
        public Guid? UserId { get; set; }
        public string SettingKey { get; set; } = string.Empty;
        public string? OldValue { get; set; }
        public string? NewValue { get; set; }
        public string? ActorUsername { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class TerminologyItemDto
    {
        public string TermKey { get; set; } = string.Empty;
        public string ModuleCode { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public int DisplayOrder { get; set; }
        public string NeutralDefaultText { get; set; } = string.Empty;
        public string? IndustryDefaultText { get; set; }
        public string? OrgOverrideText { get; set; }
        public string EffectiveText { get; set; } = string.Empty;
        public string ResolvedScope { get; set; } = "NEUTRAL";
        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedAtUtc { get; set; }
    }

    public class TerminologyKeyValueInput
    {
        public string TermKey { get; set; } = string.Empty;
        public string? DisplayText { get; set; }
    }

    public class UpsertTerminologyRequest
    {
        public List<TerminologyKeyValueInput> Items { get; set; } = new();
    }

    public class ResetTerminologyRequest
    {
        public string? ModuleCode { get; set; }
    }
}
