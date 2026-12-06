namespace ProductService.Services
{
    /// <summary>
    /// Fail-Closed Storefront Visibility Guard (ERP-SPEC-003 · IMP-ARCH-004 · DEF-V9-001).
    /// - Người gọi ẩn danh hoặc không có quyền 'product.products.view' luôn bị ép ForStorefront = true.
    /// - Trên Storefront chỉ cho phép sản phẩm IsActive = true, LifecycleStatus IN (ACTIVE, INCOMING_HOLD)
    ///   và StorefrontVisibility IN (PUBLISHED, COMING_SOON).
    /// </summary>
    public static class StorefrontVisibilityGuard
    {
        public static bool ShouldEnforceStorefrontFilter(
            bool isAuthenticated,
            bool hasProductViewPermission,
            bool requestedForStorefront)
        {
            if (!isAuthenticated || !hasProductViewPermission)
                return true;

            return requestedForStorefront;
        }

        public static bool IsProductVisibleOnStorefront(
            string? lifecycleStatus,
            string? storefrontVisibility,
            bool isActive = true)
        {
            if (!isActive)
                return false;

            var life = (lifecycleStatus ?? string.Empty).Trim().ToUpperInvariant();
            var vis = (storefrontVisibility ?? string.Empty).Trim().ToUpperInvariant();

            var allowedLife = life is "ACTIVE" or "INCOMING_HOLD";
            var allowedVis = vis is "PUBLISHED" or "COMING_SOON";
            return allowedLife && allowedVis;
        }

        public static bool IsDynamicProductVisibleOnStorefront(object? productObj)
        {
            if (productObj is not IDictionary<string, object> dict)
                return false;

            var life = ReadCaseInsensitiveString(dict, "LifecycleStatus");
            var vis = ReadCaseInsensitiveString(dict, "StorefrontVisibility");
            var isActive = ReadCaseInsensitiveBool(dict, "IsActive", defaultValue: false);

            return IsProductVisibleOnStorefront(life, vis, isActive);
        }

        private static string? ReadCaseInsensitiveString(IDictionary<string, object> dict, string key)
        {
            foreach (var kv in dict)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                    return kv.Value?.ToString();
            }
            return null;
        }

        private static bool ReadCaseInsensitiveBool(IDictionary<string, object> dict, string key, bool defaultValue)
        {
            foreach (var kv in dict)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase) && kv.Value != null)
                {
                    if (kv.Value is bool b) return b;
                    if (bool.TryParse(kv.Value.ToString(), out var parsed)) return parsed;
                    if (int.TryParse(kv.Value.ToString(), out var i)) return i != 0;
                }
            }
            return defaultValue;
        }
    }
}
