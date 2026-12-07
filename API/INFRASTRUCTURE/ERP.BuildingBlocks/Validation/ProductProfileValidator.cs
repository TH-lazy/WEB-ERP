using System.Text.Json;
using ERP.BuildingBlocks.Exceptions;

namespace ERP.BuildingBlocks.Validation
{
    /// <summary>
    /// Bộ kiểm tra & chuẩn hóa dữ liệu cho mô-đun Hàng hóa nâng cao (Rich Product Profile v2,
    /// Multi-Image Gallery, Storefront Display Config và Vị trí lưu kho StorageLocation).
    /// Thiết kế thuần túy (pure static) để dùng chung cho ProductService, InventoryService và Unit Tests.
    /// </summary>
    public static class ProductProfileValidator
    {
        public const int MaxImageUrlLength = 500;
        public const int MaxSpecificationsJsonLength = 200_000;
        public const int MaxRichBlocks = 40;
        public const int MaxGalleryImages = 20;

        public static readonly HashSet<string> AllowedStorefrontPresets = new(StringComparer.OrdinalIgnoreCase)
        {
            "TECH_SHOWCASE",
            "MARKETPLACE_FULL",
            "LUXURY_ATELIER",
            "STANDARD"
        };

        public static readonly HashSet<string> AllowedRichBlockTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "heading",
            "text",
            "image",
            "image_text",
            "gallery_grid",
            "callout"
        };

        public static readonly HashSet<string> AllowedLocationTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "ZONE",
            "AISLE",
            "RACK",
            "SHELF",
            "BIN",
            "VAULT",
            "COLD_ROOM",
            "SHOWCASE"
        };

        /// <summary>
        /// Danh sách khóa nội bộ tuyệt đối KHÔNG được phép công khai trên Storefront
        /// (chống rò rỉ giá vốn và vị trí kệ/két sắt nội bộ kho).
        /// </summary>
        public static readonly HashSet<string> ForbiddenPublicSpecKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "costPrice",
            "avgCost",
            "unitCost",
            "warehouseLocation",
            "locationCode",
            "locationId",
            "binCode",
            "vaultCode",
            "supplierCost"
        };

        public static string ValidateSafeMediaUrl(string? rawUrl, string fieldLabel = "URL hình ảnh")
        {
            if (string.IsNullOrWhiteSpace(rawUrl))
                throw new BusinessException($"{fieldLabel} không được để trống.");

            var trimmed = rawUrl.Trim();
            if (trimmed.Length > MaxImageUrlLength)
                throw new BusinessException($"{fieldLabel} vượt quá giới hạn {MaxImageUrlLength} ký tự.");

            if (trimmed.Any(char.IsControl))
                throw new BusinessException($"{fieldLabel} chứa ký tự điều khiển không hợp lệ.");

            if (trimmed.StartsWith("/", StringComparison.Ordinal) && !trimmed.StartsWith("//", StringComparison.Ordinal))
                return trimmed;

            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
                (uri.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) ||
                 uri.Scheme.Equals(Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)))
            {
                return trimmed;
            }

            throw new BusinessException($"{fieldLabel} không hợp lệ: chỉ chấp nhận đường dẫn http://, https:// hoặc đường dẫn nội bộ bắt đầu bằng '/'.");
        }

        public static string? ValidateAndNormalizeSpecificationsJson(string? rawJson)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
                return null;

            var trimmed = rawJson.Trim();
            if (trimmed.Length > MaxSpecificationsJsonLength)
                throw new BusinessException($"SpecificationsJson vượt quá giới hạn dung lượng ({MaxSpecificationsJsonLength} ký tự).");

            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(trimmed);
            }
            catch (JsonException ex)
            {
                throw new BusinessException($"SpecificationsJson không đúng định dạng JSON hợp lệ: {ex.Message}");
            }

            using (doc)
            {
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    throw new BusinessException("SpecificationsJson phải là một JSON Object.");

                if (doc.RootElement.TryGetProperty("_richProfile", out var richProfile))
                {
                    if (richProfile.ValueKind != JsonValueKind.Object)
                        throw new BusinessException("Khối '_richProfile' trong SpecificationsJson phải là JSON Object.");

                    ValidateRichProfileObject(richProfile);
                }
            }

            return trimmed;
        }

        private static void ValidateRichProfileObject(JsonElement richProfile)
        {
            if (richProfile.TryGetProperty("galleryImages", out var galleryEl) && galleryEl.ValueKind == JsonValueKind.Array)
            {
                var count = galleryEl.GetArrayLength();
                if (count > MaxGalleryImages)
                    throw new BusinessException($"Thư viện ảnh sản phẩm tối đa {MaxGalleryImages} ảnh.");

                foreach (var item in galleryEl.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        ValidateSafeMediaUrl(item.GetString(), "Ảnh sản phẩm");
                    }
                    else if (item.ValueKind == JsonValueKind.Object && item.TryGetProperty("url", out var urlEl))
                    {
                        if (urlEl.ValueKind != JsonValueKind.String)
                            throw new BusinessException("URL ảnh thư viện phải là chuỗi ký tự.");
                        ValidateSafeMediaUrl(urlEl.GetString(), "URL ảnh thư viện");
                    }
                }
            }

            if (richProfile.TryGetProperty("richBlocks", out var blocksEl) && blocksEl.ValueKind == JsonValueKind.Array)
            {
                var count = blocksEl.GetArrayLength();
                if (count > MaxRichBlocks)
                    throw new BusinessException($"Bài mô tả sản phẩm tối đa {MaxRichBlocks} khối nội dung.");

                foreach (var block in blocksEl.EnumerateArray())
                {
                    if (block.ValueKind != JsonValueKind.Object)
                        throw new BusinessException("Mỗi khối nội dung trong richBlocks phải là JSON Object.");

                    var type = block.TryGetProperty("type", out var tEl) && tEl.ValueKind == JsonValueKind.String
                        ? tEl.GetString()
                        : null;
                    if (string.IsNullOrWhiteSpace(type) || !AllowedRichBlockTypes.Contains(type))
                        throw new BusinessException($"Loại khối mô tả '{type ?? "(trống)"}' không được hỗ trợ.");

                    if (block.TryGetProperty("imageUrl", out var imgEl) && imgEl.ValueKind == JsonValueKind.String)
                    {
                        var imgStr = imgEl.GetString();
                        if (!string.IsNullOrWhiteSpace(imgStr))
                            ValidateSafeMediaUrl(imgStr, "URL ảnh trong khối mô tả");
                    }

                    if (block.TryGetProperty("images", out var imgsEl) && imgsEl.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var subImg in imgsEl.EnumerateArray())
                        {
                            if (subImg.ValueKind == JsonValueKind.String)
                            {
                                var s = subImg.GetString();
                                if (!string.IsNullOrWhiteSpace(s))
                                    ValidateSafeMediaUrl(s, "URL ảnh trong lưới mô tả");
                            }
                            else if (subImg.ValueKind == JsonValueKind.Object && subImg.TryGetProperty("url", out var subUrl))
                            {
                                if (subUrl.ValueKind != JsonValueKind.String)
                                    throw new BusinessException("URL ảnh trong lưới mô tả phải là chuỗi ký tự.");
                                var s = subUrl.GetString();
                                if (!string.IsNullOrWhiteSpace(s))
                                    ValidateSafeMediaUrl(s, "URL ảnh trong lưới mô tả");
                            }
                        }
                    }
                }
            }
        }

        public static string ValidateStorefrontConfigJson(string? rawConfigJson, out string presetCode)
        {
            if (string.IsNullOrWhiteSpace(rawConfigJson))
                throw new BusinessException("Cấu hình hiển thị Storefront (ConfigJson) không được để trống.");

            var trimmed = rawConfigJson.Trim();
            if (trimmed.Length > 100_000)
                throw new BusinessException("Cấu hình hiển thị Storefront vượt quá 100KB.");

            JsonDocument doc;
            try
            {
                doc = JsonDocument.Parse(trimmed);
            }
            catch (JsonException ex)
            {
                throw new BusinessException($"ConfigJson không hợp lệ: {ex.Message}");
            }

            using (doc)
            {
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                    throw new BusinessException("ConfigJson phải là JSON Object.");

                presetCode = doc.RootElement.TryGetProperty("layoutPreset", out var presetEl) && presetEl.ValueKind == JsonValueKind.String
                    ? (presetEl.GetString() ?? "STANDARD").Trim().ToUpperInvariant()
                    : "STANDARD";

                if (!AllowedStorefrontPresets.Contains(presetCode))
                    throw new BusinessException($"Mẫu bố cục Storefront '{presetCode}' không hợp lệ.");

                if (doc.RootElement.TryGetProperty("publicSpecKeys", out var pubKeysEl) && pubKeysEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (var keyEl in pubKeysEl.EnumerateArray())
                    {
                        if (keyEl.ValueKind != JsonValueKind.String)
                            throw new BusinessException("Danh sách publicSpecKeys chỉ được chứa chuỗi ký tự.");
                        var key = keyEl.GetString()?.Trim();
                        if (!string.IsNullOrWhiteSpace(key) && ForbiddenPublicSpecKeys.Contains(key))
                        {
                            throw new BusinessException($"Trường nội bộ '{key}' bị cấm công khai lên Storefront vì lý do bảo mật kho và giá vốn.");
                        }
                    }
                }
            }

            return trimmed;
        }

        public static (string Code, string Type) ValidateStorageLocation(string? rawCode, string? locationName, string? rawType)
        {
            var code = MasterDataValidator.ValidateCode(rawCode, "Mã vị trí kệ (LocationCode)");
            if (string.IsNullOrWhiteSpace(locationName))
                throw new BusinessException("Tên vị trí lưu trữ (LocationName) không được để trống.");

            var type = string.IsNullOrWhiteSpace(rawType) ? "SHELF" : rawType.Trim().ToUpperInvariant();
            if (!AllowedLocationTypes.Contains(type))
                throw new BusinessException($"Loại vị trí kho '{type}' không hợp lệ. Các giá trị hợp lệ: {string.Join(", ", AllowedLocationTypes)}.");

            return (code, type);
        }
    }
}
