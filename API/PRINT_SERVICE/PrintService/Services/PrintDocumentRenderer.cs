using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Exceptions;

namespace PrintService.Services
{
    public sealed class PrintRenderContext
    {
        public string PrintJobNo { get; set; } = "PREVIEW";
        public int PrintSequenceNo { get; set; } = 1;
        public string? WatermarkText { get; set; }
        public string? VerificationCode { get; set; }
        public string? PayloadHashSha256 { get; set; }
        public string ActorUsername { get; set; } = "system";
        public bool IsPreview { get; set; }
        public bool CanViewCost { get; set; }
    }

    public sealed class PrintDocumentRenderer
    {
        private const int MaxBase64ImageBytes = 200 * 1024; // 200 KB

        private static readonly HashSet<string> SensitiveCostFields = new(StringComparer.OrdinalIgnoreCase)
        {
            "costPrice", "unitCost", "exactCogs", "netCogs", "grossProfit", "grossMargin", "grossMarginPct"
        };

        private static readonly string[] ForbiddenTokens =
        {
            "<script", "</script", "javascript:", "onerror=", "onload=", "onclick=",
            "onfocus=", "ontoggle=", "onpageshow=", "onmouseover=", "onanimationstart=",
            "<iframe", "<object", "<embed", "<svg", "data:text/html", "file://"
        };

        private static readonly Regex PlaceholderRegex = new(@"\{\{\s*([A-Za-z0-9_.]+)\s*\}\}", RegexOptions.Compiled);
        private static readonly Regex HexColorRegex = new(@"^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);
        private static readonly Regex DataImagePrefixRegex = new(@"^data:image/(png|jpeg|jpg|webp);base64,(.+)$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        public static void ValidateLayoutSafety(string layoutJson, string? paperConfigJson = null)
        {
            if (string.IsNullOrWhiteSpace(layoutJson))
                throw new BusinessException("LayoutJson không được để trống.");

            JsonDocument layoutDoc;
            try
            {
                layoutDoc = JsonDocument.Parse(layoutJson);
            }
            catch (JsonException ex)
            {
                throw new BusinessException($"LayoutJson không đúng cú pháp JSON: {ex.Message}");
            }

            using (layoutDoc)
            {
                if (layoutDoc.RootElement.ValueKind != JsonValueKind.Object)
                    throw new BusinessException("LayoutJson phải là một JSON Object hợp lệ.");

                if (!string.IsNullOrWhiteSpace(paperConfigJson))
                {
                    try
                    {
                        using var paperDoc = JsonDocument.Parse(paperConfigJson);
                        if (paperDoc.RootElement.ValueKind != JsonValueKind.Object)
                            throw new BusinessException("PaperConfigJson phải là một JSON Object hợp lệ.");
                    }
                    catch (JsonException ex)
                    {
                        throw new BusinessException($"PaperConfigJson không đúng cú pháp JSON: {ex.Message}");
                    }
                }

                foreach (var token in ForbiddenTokens)
                {
                    if (layoutJson.Contains(token, StringComparison.OrdinalIgnoreCase))
                        throw new BusinessException($"Phát hiện chuỗi không an toàn '{token}' trong LayoutJson (chặn XSS/SSTI/SSRF).");
                }

                // Kiem tra chat URL / Base64 anh cho block IMAGE (chong SSRF + phinh DB)
                if (layoutDoc.RootElement.TryGetProperty("blocks", out var blocks) && blocks.ValueKind == JsonValueKind.Array)
                {
                    foreach (var blk in blocks.EnumerateArray())
                    {
                        if (blk.ValueKind != JsonValueKind.Object) continue;
                        var blkType = GetStr(blk, "type", "");
                        if (string.Equals(blkType, "IMAGE", StringComparison.OrdinalIgnoreCase)
                            && blk.TryGetProperty("props", out var props)
                            && props.ValueKind == JsonValueKind.Object)
                        {
                            var src = GetStr(props, "src", "").Trim();
                            if (!string.IsNullOrEmpty(src))
                            {
                                ValidateImageSource(src);
                            }
                        }
                    }
                }
            }
        }

        public static void ValidateImageSource(string src)
        {
            if (string.IsNullOrWhiteSpace(src)) return;

            if (src.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
            {
                var match = DataImagePrefixRegex.Match(src);
                if (!match.Success)
                    throw new BusinessException("Ảnh nhúng chỉ chấp nhận định dạng data:image/(png|jpeg|webp);base64.");

                var b64 = match.Groups[2].Value;
                byte[] decoded;
                try
                {
                    decoded = Convert.FromBase64String(b64);
                }
                catch (FormatException)
                {
                    throw new BusinessException("Dữ liệu ảnh Base64 không hợp lệ.");
                }

                if (decoded.Length > MaxBase64ImageBytes)
                    throw new BusinessException($"Dung lượng ảnh Base64 vượt quá giới hạn {MaxBase64ImageBytes / 1024} KB.");
                return;
            }

            if (!Uri.TryCreate(src, UriKind.Absolute, out var uri) || !string.Equals(uri.Scheme, "https", StringComparison.OrdinalIgnoreCase))
                throw new BusinessException("URL hình ảnh bắt buộc dùng giao thức https:// công khai hoặc ảnh Base64 (≤ 200 KB).");

            var host = uri.Host.ToLowerInvariant();
            if (host == "localhost" || host.EndsWith(".local") || host == "::1")
                throw new BusinessException("Chặn URL nội bộ (SSRF protection) trong khối hình ảnh.");

            if (IPAddress.TryParse(host, out var ip))
            {
                var bytes = ip.GetAddressBytes();
                if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork && bytes.Length == 4)
                {
                    bool isPrivate =
                        bytes[0] == 10
                        || bytes[0] == 127
                        || (bytes[0] == 169 && bytes[1] == 254)
                        || (bytes[0] == 192 && bytes[1] == 168)
                        || (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                        || bytes[0] == 0;
                    if (isPrivate)
                        throw new BusinessException("Chặn địa chỉ IP nội bộ/metadata (SSRF protection) trong khối hình ảnh.");
                }
                else
                {
                    throw new BusinessException("Chặn địa chỉ IP không hợp lệ trong khối hình ảnh.");
                }
            }
        }

        public static JsonNode SanitizePayloadForPermissions(JsonElement? payload, bool canViewCost)
        {
            if (!payload.HasValue || payload.Value.ValueKind == JsonValueKind.Null || payload.Value.ValueKind == JsonValueKind.Undefined)
                return new JsonObject();

            var node = JsonNode.Parse(payload.Value.GetRawText()) ?? new JsonObject();
            if (!canViewCost)
            {
                StripSensitiveKeysRecursive(node);
            }
            return node;
        }

        public static JsonNode SanitizeJsonStringForPermissions(string? rawJson, bool canViewCost)
        {
            if (string.IsNullOrWhiteSpace(rawJson))
                return new JsonObject();
            try
            {
                var node = JsonNode.Parse(rawJson)
                    ?? throw new BusinessException("PayloadSnapshotJson của chứng từ in rỗng hoặc không hợp lệ.");
                if (!canViewCost)
                    StripSensitiveKeysRecursive(node);
                return node;
            }
            catch (JsonException ex)
            {
                throw new BusinessException($"PayloadSnapshotJson của chứng từ in bị hỏng cấu trúc JSON: {ex.Message}", "ERR_PRINT_CORRUPT_PAYLOAD", ex);
            }
        }

        private static void StripSensitiveKeysRecursive(JsonNode? node)
        {
            if (node is JsonObject obj)
            {
                var keysToRemove = obj
                    .Select(kv => kv.Key)
                    .Where(k => SensitiveCostFields.Contains(k))
                    .ToList();

                foreach (var key in keysToRemove)
                    obj.Remove(key);

                foreach (var kv in obj)
                    StripSensitiveKeysRecursive(kv.Value);
            }
            else if (node is JsonArray arr)
            {
                foreach (var item in arr)
                    StripSensitiveKeysRecursive(item);
            }
        }

        public static string ComputePayloadHashSha256(string canonicalJson)
        {
            var bytes = Encoding.UTF8.GetBytes(canonicalJson ?? string.Empty);
            var hash = SHA256.HashData(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        public static string GenerateVerificationCode(Guid printJobId, string payloadHashSha256)
        {
            var raw = $"{printJobId:N}:{payloadHashSha256}";
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            var hex = Convert.ToHexString(hash);
            return $"VRF-{hex[..4]}-{hex.Substring(4, 4)}-{hex.Substring(8, 4)}";
        }

        public static string ToVietnameseWords(decimal amount)
        {
            var absRounded = Math.Round(Math.Abs(amount), 0, MidpointRounding.AwayFromZero);
            if (absRounded > 999_999_999_999_999_999m)
                throw new BusinessException("Số tiền chứng từ vượt quá giới hạn đọc bằng chữ (10^18).");
            var rounded = (long)absRounded;
            if (rounded == 0) return "Không đồng.";

            string[] digits = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
            string[] units = { "", " nghìn", " triệu", " tỷ", " nghìn tỷ", " triệu tỷ" };

            var groups = new List<int>();
            var n = rounded;
            while (n > 0)
            {
                groups.Add((int)(n % 1000));
                n /= 1000;
            }

            var sb = new StringBuilder();
            for (var i = groups.Count - 1; i >= 0; i--)
            {
                var g = groups[i];
                if (g == 0) continue;

                var full = i < groups.Count - 1;
                var hundreds = g / 100;
                var tens = (g % 100) / 10;
                var ones = g % 10;

                if (sb.Length > 0) sb.Append(' ');

                if (full || hundreds > 0)
                {
                    sb.Append(digits[hundreds]).Append(" trăm");
                    if (tens == 0 && ones > 0) sb.Append(" lẻ");
                }

                if (tens > 1)
                {
                    if (full || hundreds > 0) sb.Append(' ');
                    sb.Append(digits[tens]).Append(" mươi");
                    if (ones == 1) sb.Append(" mốt");
                    else if (ones == 5) sb.Append(" lăm");
                    else if (ones > 0) sb.Append(' ').Append(digits[ones]);
                }
                else if (tens == 1)
                {
                    if (full || hundreds > 0) sb.Append(' ');
                    sb.Append("mười");
                    if (ones == 5) sb.Append(" lăm");
                    else if (ones > 0) sb.Append(' ').Append(digits[ones]);
                }
                else if (ones > 0)
                {
                    if (full || hundreds > 0) sb.Append(' ');
                    sb.Append(digits[ones]);
                }

                sb.Append(units[Math.Min(i, units.Length - 1)]);
            }

            var text = sb.ToString().Trim();
            if (text.Length > 0)
                text = char.ToUpper(text[0], CultureInfo.GetCultureInfo("vi-VN")) + text[1..];

            var prefix = amount < 0 ? "Âm " : "";
            return $"{prefix}{text} đồng chẵn.";
        }

        public static string InterpolateText(string template, JsonObject rootObj, PrintRenderContext ctx)
        {
            if (string.IsNullOrEmpty(template)) return string.Empty;

            return PlaceholderRegex.Replace(template, match =>
            {
                var path = match.Groups[1].Value;
                var val = ResolveFieldPathForDisplay(path, rootObj, ctx);
                return val;
            });
        }

        public string RenderDocumentHtml(string layoutJson, string paperConfigJson, JsonNode sanitizedPayload, PrintRenderContext ctx)
        {
            ValidateLayoutSafety(layoutJson, paperConfigJson);

            using var layoutDoc = JsonDocument.Parse(layoutJson);
            using var paperDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(paperConfigJson) ? "{}" : paperConfigJson);
            var layout = layoutDoc.RootElement;
            var paper = paperDoc.RootElement;
            var rootObj = sanitizedPayload as JsonObject ?? new JsonObject();

            if (layout.TryGetProperty("blocks", out var blocksEl) && blocksEl.ValueKind == JsonValueKind.Array)
            {
                return RenderBlocksV2(layout, blocksEl, paper, rootObj, ctx);
            }

            return RenderLegacyV1(layout, paper, rootObj, ctx);
        }

        private string RenderBlocksV2(
            JsonElement layout, JsonElement blocksEl, JsonElement paper, JsonObject rootObj, PrintRenderContext ctx)
        {
            var paperSize = GetStr(paper, "size", "A5");
            var widthMm = GetInt(paper, "widthMm", paperSize.StartsWith("K80", StringComparison.OrdinalIgnoreCase) ? 80 : (paperSize == "A4" ? 210 : 148));
            var marginTop = GetNestedInt(paper, "marginsMm", "top", widthMm <= 85 ? 4 : 10);
            var marginRight = GetNestedInt(paper, "marginsMm", "right", widthMm <= 85 ? 4 : 10);
            var marginBottom = GetNestedInt(paper, "marginsMm", "bottom", widthMm <= 85 ? 4 : 10);
            var marginLeft = GetNestedInt(paper, "marginsMm", "left", widthMm <= 85 ? 4 : 10);
            var isThermal = widthMm <= 85;

            var fontMode = "sans";
            var baseFontPx = isThermal ? 11 : 12;
            var primaryColor = "#0f172a";
            var accentColor = "#1e3a8a";
            if (layout.TryGetProperty("theme", out var themeEl) && themeEl.ValueKind == JsonValueKind.Object)
            {
                fontMode = GetStr(themeEl, "fontFamily", "sans");
                baseFontPx = Math.Clamp(GetInt(themeEl, "baseFontSizePx", baseFontPx), 8, 22);
                var pc = GetStr(themeEl, "primaryColor", primaryColor);
                var ac = GetStr(themeEl, "accentColor", accentColor);
                if (HexColorRegex.IsMatch(pc)) primaryColor = pc;
                if (HexColorRegex.IsMatch(ac)) accentColor = ac;
            }

            var fontStack = fontMode.ToLowerInvariant() switch
            {
                "mono" => "'Consolas','Courier New',monospace",
                "serif" => "'Times New Roman',Georgia,serif",
                _ => isThermal ? "'Consolas','Courier New',monospace" : "'Segoe UI',Inter,Arial,sans-serif"
            };

            var docNo = ReadPathStr(rootObj, "Order.OrderNo", "orderNo",
                ReadPathStr(rootObj, "Invoice.InvoiceNo", "invoiceNo",
                    ReadPathStr(rootObj, "Receipt.ReceiptNo", "receiptNo", "N/A")));
            var watermark = ctx.IsPreview
                ? "BẢN XEM TRƯỚC — KHÔNG CÓ GIÁ TRỊ CHỨNG TỪ"
                : ctx.WatermarkText;

            var sb = new StringBuilder(6144);
            sb.Append("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"/>");
            sb.Append($"<title>Chứng từ {Enc(docNo)}</title>");
            sb.Append("<style>");
            sb.Append($"@page {{ size: {widthMm}mm auto; margin: {marginTop}mm {marginRight}mm {marginBottom}mm {marginLeft}mm; }}");
            sb.Append("*{box-sizing:border-box;}");
            sb.Append($"body{{margin:0;padding:{(isThermal ? "4mm" : "8mm")};font-family:{fontStack};color:{primaryColor};background:#fff;font-size:{baseFontPx}px;line-height:1.45;position:relative;}}");
            sb.Append($".doc-sheet{{width:100%;max-width:{(isThermal ? "76mm" : $"{Math.Max(50, widthMm - marginLeft - marginRight)}mm")};margin:0 auto;position:relative;}}");
            sb.Append(".wm-overlay{position:fixed;inset:0;display:flex;align-items:center;justify-content:center;pointer-events:none;z-index:99;overflow:hidden;}");
            sb.Append(".wm-text{transform:rotate(-28deg);font-size:26px;font-weight:800;letter-spacing:2px;color:rgba(220,38,38,0.16);border:3px solid rgba(220,38,38,0.18);padding:10px 22px;text-align:center;text-transform:uppercase;white-space:nowrap;}");
            sb.Append(".blk{margin-bottom:9px;}");
            sb.Append($".doc-header{{border-bottom:1.5px dashed #64748b;padding-bottom:8px;}}");
            sb.Append($".org-name{{font-size:1.15em;font-weight:800;text-transform:uppercase;color:{accentColor};}}");
            sb.Append($".doc-title{{font-size:1.2em;font-weight:800;margin-top:6px;text-transform:uppercase;color:{primaryColor};}}");
            sb.Append(".doc-sub{font-size:0.86em;color:#475569;margin-top:2px;}");
            sb.Append(".field-grid{display:grid;gap:4px 12px;font-size:0.93em;}");
            sb.Append(".fg-item{word-break:break-word;}");
            sb.Append(".text-blk{white-space:pre-line;word-break:break-word;}");
            sb.Append(".text-boxed{border:1px solid #cbd5e1;border-radius:6px;padding:7px 9px;background:#f8fafc;}");
            sb.Append("table.items{width:100%;border-collapse:collapse;font-size:0.92em;}");
            sb.Append("table.items thead{display:table-header-group;}");
            sb.Append("table.items tr{break-inside:avoid;page-break-inside:avoid;}");
            sb.Append($"table.items th{{border-top:1.5px solid {accentColor};border-bottom:1.5px solid {accentColor};padding:5px 4px;font-weight:700;background:#f8fafc;}}");
            sb.Append("table.items td{border-bottom:1px dashed #cbd5e1;padding:5px 4px;vertical-align:top;}");
            sb.Append($".summary{{border-top:1.5px solid {accentColor};padding-top:6px;}}");
            sb.Append(".sum-row{display:flex;justify-content:space-between;margin-bottom:3px;}");
            sb.Append($".sum-grand{{font-size:1.12em;font-weight:800;margin-top:5px;padding-top:4px;border-top:1px dashed #94a3b8;color:{accentColor};}}");
            sb.Append(".words{font-style:italic;font-size:0.88em;color:#334155;margin-top:5px;}");
            sb.Append(".sigs{display:grid;gap:14px;margin-top:16px;text-align:center;font-size:0.9em;break-inside:avoid;}");
            sb.Append(".sig-space{height:48px;}");
            sb.Append(".verify-box{padding:6px 8px;border:1px solid #cbd5e1;border-radius:6px;background:#f8fafc;font-size:0.8em;color:#334155;display:flex;justify-content:space-between;align-items:center;gap:8px;break-inside:avoid;}");
            sb.Append("@media print{body{padding:0;}.wm-overlay{position:fixed;}}");
            sb.Append("</style></head><body>");

            if (!string.IsNullOrWhiteSpace(watermark))
            {
                sb.Append($"<div class=\"wm-overlay\"><div class=\"wm-text\">{Enc(watermark)}</div></div>");
            }

            sb.Append("<div class=\"doc-sheet\">");

            foreach (var blk in blocksEl.EnumerateArray())
            {
                if (blk.TryGetProperty("visible", out var visEl) && visEl.ValueKind == JsonValueKind.False)
                    continue;

                var blkType = GetStr(blk, "type", "").ToUpperInvariant();
                var hasProps = blk.TryGetProperty("props", out var props) && props.ValueKind == JsonValueKind.Object;
                if (!hasProps) continue;

                switch (blkType)
                {
                    case "HEADER":
                        RenderHeaderBlockV2(sb, props, rootObj, ctx);
                        break;
                    case "IMAGE":
                        RenderImageBlockV2(sb, props);
                        break;
                    case "FIELD_GRID":
                        RenderFieldGridBlockV2(sb, props, rootObj, ctx);
                        break;
                    case "TEXT":
                        RenderTextBlockV2(sb, props, rootObj, ctx);
                        break;
                    case "ITEMS_TABLE":
                        RenderItemsTableBlockV2(sb, props, rootObj);
                        break;
                    case "SUMMARY":
                        RenderSummaryBlockV2(sb, props, rootObj);
                        break;
                    case "SIGNATURES":
                        RenderSignaturesBlockV2(sb, props, rootObj, ctx);
                        break;
                    case "QR_VERIFY":
                        RenderQrVerifyBlockV2(sb, props, ctx);
                        break;
                    case "DIVIDER":
                        var lineStyle = GetStr(props, "style", "dashed") == "solid" ? "solid" : "dashed";
                        var mPx = Math.Clamp(GetInt(props, "marginPx", 8), 2, 32);
                        sb.Append($"<hr style=\"border:none;border-top:1px {lineStyle} #94a3b8;margin:{mPx}px 0;\"/>");
                        break;
                }
            }

            sb.Append("</div></body></html>");
            return sb.ToString();
        }

        private static void RenderHeaderBlockV2(StringBuilder sb, JsonElement props, JsonObject rootObj, PrintRenderContext ctx)
        {
            var align = NormalizeAlign(GetStr(props, "align", "center"));
            var orgName = ReadPathStr(rootObj, "Company.Name", "orgName", "ERP ELITE STORE");
            var orgTaxCode = ReadPathStr(rootObj, "Company.TaxCode", "orgTaxCode", "");
            var orgAddress = ReadPathStr(rootObj, "Company.Address", "orgAddress", "");
            var orgHotline = ReadPathStr(rootObj, "Company.Hotline", "orgHotline", "");
            var docNo = ReadPathStr(rootObj, "Order.OrderNo", "orderNo",
                ReadPathStr(rootObj, "Invoice.InvoiceNo", "invoiceNo",
                    ReadPathStr(rootObj, "Receipt.ReceiptNo", "receiptNo", "N/A")));
            var createdAt = ReadPathStr(rootObj, "Order.CreatedAt", "createdAt",
                ReadPathStr(rootObj, "Invoice.IssuedAt", "issuedAtUtc",
                    ReadPathStr(rootObj, "Receipt.CreatedAt", "", DateTime.Now.ToString("dd/MM/yyyy HH:mm"))));

            var title = InterpolateText(GetStr(props, "title", "CHỨNG TỪ / HÓA ĐƠN"), rootObj, ctx);
            var subtitle = InterpolateText(GetStr(props, "subtitle", ""), rootObj, ctx);

            sb.Append($"<div class=\"blk doc-header\" style=\"text-align:{align}\">");
            if (GetBool(props, "showOrgName", true))
                sb.Append($"<div class=\"org-name\">{Enc(orgName)}</div>");
            if (GetBool(props, "showTaxCode", true) && !string.IsNullOrWhiteSpace(orgTaxCode))
                sb.Append($"<div class=\"doc-sub\">MST: {Enc(orgTaxCode)}</div>");
            if (GetBool(props, "showAddress", true) && !string.IsNullOrWhiteSpace(orgAddress))
                sb.Append($"<div class=\"doc-sub\">{Enc(orgAddress)}</div>");
            if (GetBool(props, "showHotline", true) && !string.IsNullOrWhiteSpace(orgHotline))
                sb.Append($"<div class=\"doc-sub\">Hotline: {Enc(orgHotline)}</div>");
            if (!string.IsNullOrWhiteSpace(title))
                sb.Append($"<div class=\"doc-title\">{Enc(title)}</div>");
            if (!string.IsNullOrWhiteSpace(subtitle))
                sb.Append($"<div class=\"doc-sub\">{Enc(subtitle)}</div>");
            if (GetBool(props, "showDocMeta", true))
                sb.Append($"<div class=\"doc-sub\">Số phiếu: <strong>{Enc(docNo)}</strong> · {Enc(createdAt)}</div>");
            sb.Append("</div>");
        }

        private static void RenderImageBlockV2(StringBuilder sb, JsonElement props)
        {
            var src = GetStr(props, "src", "").Trim();
            if (string.IsNullOrEmpty(src)) return;
            ValidateImageSource(src);

            var alt = GetStr(props, "alt", "Logo");
            var widthMm = Math.Clamp(GetInt(props, "widthMm", 28), 8, 190);
            var align = NormalizeAlign(GetStr(props, "align", "center"));
            sb.Append($"<div class=\"blk\" style=\"text-align:{align}\"><img src=\"{Enc(src)}\" alt=\"{Enc(alt)}\" style=\"max-width:{widthMm}mm;height:auto;\"/></div>");
        }

        private static void RenderFieldGridBlockV2(StringBuilder sb, JsonElement props, JsonObject rootObj, PrintRenderContext ctx)
        {
            if (!props.TryGetProperty("fields", out var fieldsEl) || fieldsEl.ValueKind != JsonValueKind.Array)
                return;
            var cols = Math.Clamp(GetInt(props, "columns", 2), 1, 3);
            sb.Append($"<div class=\"blk field-grid\" style=\"grid-template-columns:repeat({cols},minmax(0,1fr));\">");
            foreach (var f in fieldsEl.EnumerateArray())
            {
                var label = GetStr(f, "label", "");
                var path = GetStr(f, "path", "");
                if (string.IsNullOrWhiteSpace(label) && string.IsNullOrWhiteSpace(path)) continue;
                var val = ResolveFieldPathForDisplay(path, rootObj, ctx);
                sb.Append($"<div class=\"fg-item\"><strong>{Enc(label)}:</strong> {Enc(val)}</div>");
            }
            sb.Append("</div>");
        }

        private static void RenderTextBlockV2(StringBuilder sb, JsonElement props, JsonObject rootObj, PrintRenderContext ctx)
        {
            var raw = GetStr(props, "content", "");
            var interpolated = InterpolateText(raw, rootObj, ctx);
            if (string.IsNullOrWhiteSpace(interpolated)) return;

            var align = NormalizeAlign(GetStr(props, "align", "left"));
            var fontSizePx = Math.Clamp(GetInt(props, "fontSizePx", 11), 8, 28);
            var bold = GetBool(props, "bold", false);
            var italic = GetBool(props, "italic", false);
            var boxed = GetBool(props, "boxed", false);

            var css = $"text-align:{align};font-size:{fontSizePx}px;{(bold ? "font-weight:700;" : "")}{(italic ? "font-style:italic;" : "")}";
            sb.Append($"<div class=\"blk text-blk{(boxed ? " text-boxed" : "")}\" style=\"{css}\">{Enc(interpolated)}</div>");
        }

        private static void RenderItemsTableBlockV2(StringBuilder sb, JsonElement props, JsonObject rootObj)
        {
            var lines = GetArrayNode(rootObj, "Lines", "lines");
            if (lines.Count == 0) return;

            var showHeader = GetBool(props, "showHeader", true);
            var showSkuSub = GetBool(props, "showSkuSubline", true);
            var showSerialSub = GetBool(props, "showSerialSubline", true);

            var cols = new List<ColumnDef>();
            if (props.TryGetProperty("columns", out var colsEl) && colsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var c in colsEl.EnumerateArray())
                {
                    if (c.TryGetProperty("visible", out var vis) && vis.ValueKind == JsonValueKind.False)
                        continue;
                    var key = GetStr(c, "key", "");
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    var label = GetStr(c, "label", key);
                    var align = NormalizeAlign(GetStr(c, "align", "left"));
                    var widthPct = GetInt(c, "widthPct", 0);
                    cols.Add(new ColumnDef(key, label, align, widthPct));
                }
            }
            if (cols.Count == 0) return;

            sb.Append("<div class=\"blk\"><table class=\"items\">");
            if (showHeader)
            {
                sb.Append("<thead><tr>");
                foreach (var col in cols)
                {
                    var wStyle = col.WidthPct > 0 ? $"width:{Math.Clamp(col.WidthPct, 4, 90)}%;" : "";
                    sb.Append($"<th style=\"text-align:{col.Align};{wStyle}\">{Enc(col.Label)}</th>");
                }
                sb.Append("</tr></thead>");
            }
            sb.Append("<tbody>");
            for (var i = 0; i < lines.Count; i++)
            {
                if (lines[i] is not JsonObject ln) continue;
                sb.Append("<tr>");
                foreach (var col in cols)
                {
                    sb.Append($"<td style=\"text-align:{col.Align}\">{RenderCellValue(ln, col.Key, i + 1, showSerialSub, showSkuSub, true)}</td>");
                }
                sb.Append("</tr>");
            }
            sb.Append("</tbody></table></div>");
        }

        private static void RenderSummaryBlockV2(StringBuilder sb, JsonElement props, JsonObject rootObj)
        {
            var subTotal = ReadPathDecimal(rootObj, "Summary.SubTotal", "subTotal");
            var discountTotal = ReadPathDecimal(rootObj, "Summary.DiscountTotal", "discountTotal");
            var taxAmount = ReadPathDecimal(rootObj, "Summary.TaxAmount", "taxAmount");
            var buybackTotal = ReadPathDecimal(rootObj, "Summary.BuybackTotal", "buybackTotal");
            var grandTotal = ReadPathDecimal(rootObj, "Summary.GrandTotal", "grandTotal");
            var netSettlement = ReadPathDecimal(rootObj, "Summary.NetSettlementAmount", "netSettlementAmount");
            if (netSettlement == 0 && grandTotal != 0) netSettlement = grandTotal;
            var grandLabel = GetStr(props, "grandTotalLabel", netSettlement < 0 ? "CỬA HÀNG CHI TRẢ" : "TỔNG THANH TOÁN");

            sb.Append("<div class=\"blk summary\">");
            if (GetBool(props, "showSubTotal", true) && (subTotal > 0 || grandTotal > 0))
                sb.Append($"<div class=\"sum-row\"><span>Cộng tiền hàng:</span><strong>{FmtVnd(subTotal > 0 ? subTotal : grandTotal)}</strong></div>");
            if (GetBool(props, "showDiscount", true) && discountTotal > 0)
                sb.Append($"<div class=\"sum-row\"><span>Chiết khấu:</span><span>-{FmtVnd(discountTotal)}</span></div>");
            if (GetBool(props, "showTax", true) && taxAmount > 0)
                sb.Append($"<div class=\"sum-row\"><span>Thuế GTGT (VAT):</span><span>{FmtVnd(taxAmount)}</span></div>");
            if (GetBool(props, "showBuyback", true) && buybackTotal > 0)
                sb.Append($"<div class=\"sum-row\"><span>Thu đổi cũ:</span><span>-{FmtVnd(buybackTotal)}</span></div>");
            if (GetBool(props, "showGrandTotal", true))
                sb.Append($"<div class=\"sum-row sum-grand\"><span>{Enc(grandLabel)}:</span><span>{FmtVnd(Math.Abs(netSettlement))}</span></div>");
            if (GetBool(props, "showAmountWords", true))
            {
                var words = ReadPathStr(rootObj, "Summary.GrandTotalWords", "grandTotalWords", "");
                if (string.IsNullOrWhiteSpace(words))
                    words = ToVietnameseWords(Math.Abs(netSettlement));
                sb.Append($"<div class=\"words\">Bằng chữ: {Enc(words)}</div>");
            }
            sb.Append("</div>");
        }

        private static void RenderSignaturesBlockV2(StringBuilder sb, JsonElement props, JsonObject rootObj, PrintRenderContext ctx)
        {
            if (!props.TryGetProperty("slots", out var slotsEl) || slotsEl.ValueKind != JsonValueKind.Array)
                return;
            var slots = slotsEl.EnumerateArray().ToList();
            if (slots.Count == 0) return;

            var colCount = Math.Clamp(slots.Count, 1, 3);
            sb.Append($"<div class=\"blk sigs\" style=\"grid-template-columns:repeat({colCount},1fr);\">");
            foreach (var s in slots)
            {
                var title = InterpolateText(GetStr(s, "title", ""), rootObj, ctx);
                var note = InterpolateText(GetStr(s, "note", ""), rootObj, ctx);
                sb.Append($"<div><strong>{Enc(title)}</strong><div class=\"doc-sub\">{Enc(note)}</div><div class=\"sig-space\"></div></div>");
            }
            sb.Append("</div>");
        }

        private static void RenderQrVerifyBlockV2(StringBuilder sb, JsonElement props, PrintRenderContext ctx)
        {
            var showHash = GetBool(props, "showHash", true);
            var showActor = GetBool(props, "showActor", true);
            var copyTag = ctx.IsPreview
                ? "BẢN XEM TRƯỚC"
                : (ctx.PrintSequenceNo <= 1 ? "BẢN GỐC (Lần 1)" : $"BẢN SAO (Lần {ctx.PrintSequenceNo})");
            var shortHash = !string.IsNullOrWhiteSpace(ctx.PayloadHashSha256) && ctx.PayloadHashSha256.Length >= 12
                ? ctx.PayloadHashSha256[..12]
                : "PREVIEW";

            sb.Append("<div class=\"blk verify-box\">");
            sb.Append($"<div><strong>{Enc(copyTag)}</strong> · Mã lệnh: <code>{Enc(ctx.PrintJobNo)}</code>");
            if (showActor || showHash)
            {
                sb.Append("<br/>");
                if (showActor) sb.Append($"Người in: {Enc(ctx.ActorUsername)}");
                if (showActor && showHash) sb.Append(" · ");
                if (showHash) sb.Append($"SHA256: <code>{Enc(shortHash)}</code>");
            }
            sb.Append("</div>");
            sb.Append($"<div style=\"text-align:right\">Mã xác thực<br/><strong>{Enc(ctx.VerificationCode ?? "PREVIEW-ONLY")}</strong></div>");
            sb.Append("</div>");
        }

        private string RenderLegacyV1(JsonElement layout, JsonElement paper, JsonObject rootObj, PrintRenderContext ctx)
        {
            var paperSize = GetStr(paper, "size", "A5");
            var widthMm = GetInt(paper, "widthMm", paperSize.StartsWith("K80", StringComparison.OrdinalIgnoreCase) ? 80 : (paperSize == "A4" ? 210 : 148));
            var marginTop = GetNestedInt(paper, "marginsMm", "top", widthMm <= 85 ? 4 : 10);
            var marginRight = GetNestedInt(paper, "marginsMm", "right", widthMm <= 85 ? 4 : 10);
            var marginBottom = GetNestedInt(paper, "marginsMm", "bottom", widthMm <= 85 ? 4 : 10);
            var marginLeft = GetNestedInt(paper, "marginsMm", "left", widthMm <= 85 ? 4 : 10);
            var isThermal = widthMm <= 85;

            var title = InterpolateText(GetStr(layout, "title", "CHỨNG TỪ / HÓA ĐƠN"), rootObj, ctx);
            var subtitle = InterpolateText(GetStr(layout, "subtitle", ""), rootObj, ctx);
            var footerNote = InterpolateText(GetStr(layout, "footerNote", "Cảm ơn Quý khách!"), rootObj, ctx);
            var showCustomer = GetBool(layout, "showCustomer", true);
            var showTaxCode = GetBool(layout, "showTaxCode", true);
            var showWeights = GetBool(layout, "showWeights", false);
            var showFees = GetBool(layout, "showFees", false);
            var feeColumnLabel = GetStr(layout, "feeColumnLabel", "Phụ phí");
            var showWarrantyInfo = GetBool(layout, "showWarrantyInfo", false);
            var showSignatures = GetBool(layout, "showSignatures", !isThermal);
            var buyerSignNote = GetStr(layout, "buyerSignNote", "(Ký, ghi rõ họ tên)");
            var sellerSignNote = GetStr(layout, "sellerSignNote", "(Ký, đóng dấu)");
            var showQrVerify = GetBool(layout, "showQrVerify", true);

            var orgName = ReadPathStr(rootObj, "Company.Name", "orgName", "ERP ELITE STORE");
            var orgAddress = ReadPathStr(rootObj, "Company.Address", "orgAddress", "");
            var orgHotline = ReadPathStr(rootObj, "Company.Hotline", "orgHotline", "");
            var orgTaxCode = ReadPathStr(rootObj, "Company.TaxCode", "orgTaxCode", "");

            var docNo = ReadPathStr(rootObj, "Order.OrderNo", "orderNo",
                ReadPathStr(rootObj, "Invoice.InvoiceNo", "invoiceNo",
                    ReadPathStr(rootObj, "Receipt.ReceiptNo", "receiptNo", "N/A")));
            var createdAt = ReadPathStr(rootObj, "Order.CreatedAt", "createdAt",
                ReadPathStr(rootObj, "Invoice.IssuedAt", "issuedAtUtc", DateTime.Now.ToString("dd/MM/yyyy HH:mm")));
            var cashier = ReadPathStr(rootObj, "Order.CashierName", "cashier", ctx.ActorUsername);

            var customerName = ReadPathStr(rootObj, "Customer.FullName", "customer.fullName",
                ReadPathStr(rootObj, "Invoice.BuyerName", "buyerName", "Khách lẻ"));
            var customerPhone = ReadPathStr(rootObj, "Customer.Phone", "customer.phone", "");
            var customerTaxCode = ReadPathStr(rootObj, "Customer.TaxCode", "customer.taxCode",
                ReadPathStr(rootObj, "Invoice.BuyerTaxCode", "buyerTaxCode", ""));
            var customerAddress = ReadPathStr(rootObj, "Customer.Address", "customer.permanentAddress",
                ReadPathStr(rootObj, "customer.addressLine", "", ""));
            var customerCccd = ReadPathStr(rootObj, "Customer.IdentityNo", "customer.identityNo", "");

            var subTotal = ReadPathDecimal(rootObj, "Summary.SubTotal", "subTotal");
            var discountTotal = ReadPathDecimal(rootObj, "Summary.DiscountTotal", "discountTotal");
            var taxAmount = ReadPathDecimal(rootObj, "Summary.TaxAmount", "taxAmount");
            var buybackTotal = ReadPathDecimal(rootObj, "Summary.BuybackTotal", "buybackTotal");
            var grandTotal = ReadPathDecimal(rootObj, "Summary.GrandTotal", "grandTotal");
            var netSettlement = ReadPathDecimal(rootObj, "Summary.NetSettlementAmount", "netSettlementAmount");
            if (netSettlement == 0 && grandTotal != 0) netSettlement = grandTotal;

            var lines = GetArrayNode(rootObj, "Lines", "lines");
            var watermark = ctx.IsPreview
                ? "BẢN XEM TRƯỚC — KHÔNG CÓ GIÁ TRỊ CHỨNG TỪ"
                : ctx.WatermarkText;

            var columns = ParseColumnsV1(layout, showWeights, showWarrantyInfo, showFees, feeColumnLabel);

            var sb = new StringBuilder(4096);
            sb.Append("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"/>");
            sb.Append($"<title>{Enc(title)} - {Enc(docNo)}</title>");
            sb.Append("<style>");
            sb.Append($"@page {{ size: {widthMm}mm auto; margin: {marginTop}mm {marginRight}mm {marginBottom}mm {marginLeft}mm; }}");
            sb.Append("*{box-sizing:border-box;}");
            sb.Append($"body{{margin:0;padding:{(isThermal ? "4mm" : "8mm")};font-family:{(isThermal ? "'Consolas','Courier New',monospace" : "'Segoe UI',Inter,Arial,sans-serif")};color:#0f172a;background:#fff;font-size:{(isThermal ? "11px" : "12.5px")};line-height:1.45;position:relative;}}");
            sb.Append($".doc-sheet{{width:100%;max-width:{(isThermal ? "76mm" : $"{Math.Max(50, widthMm - marginLeft - marginRight)}mm")};margin:0 auto;position:relative;}}");
            sb.Append(".wm-overlay{position:fixed;inset:0;display:flex;align-items:center;justify-content:center;pointer-events:none;z-index:99;overflow:hidden;}");
            sb.Append(".wm-text{transform:rotate(-28deg);font-size:28px;font-weight:800;letter-spacing:2px;color:rgba(220,38,38,0.16);border:3px solid rgba(220,38,38,0.18);padding:10px 22px;text-align:center;text-transform:uppercase;white-space:nowrap;}");
            sb.Append(".doc-header{text-align:center;border-bottom:1.5px dashed #64748b;padding-bottom:8px;margin-bottom:10px;}");
            sb.Append(".org-name{font-size:1.15em;font-weight:800;text-transform:uppercase;}");
            sb.Append(".doc-title{font-size:1.18em;font-weight:800;margin-top:6px;text-transform:uppercase;color:#0f172a;}");
            sb.Append(".doc-sub{font-size:0.85em;color:#475569;margin-top:2px;}");
            sb.Append(".meta-grid{margin-bottom:10px;font-size:0.92em;}");
            sb.Append(".meta-grid div{margin-bottom:2px;}");
            sb.Append("table.items{width:100%;border-collapse:collapse;margin-bottom:10px;font-size:0.92em;}");
            sb.Append("table.items thead{display:table-header-group;}");
            sb.Append("table.items tr{break-inside:avoid;page-break-inside:avoid;}");
            sb.Append("table.items th{border-top:1.5px solid #1e293b;border-bottom:1.5px solid #1e293b;padding:5px 4px;font-weight:700;background:#f8fafc;}");
            sb.Append("table.items td{border-bottom:1px dashed #cbd5e1;padding:5px 4px;vertical-align:top;}");
            sb.Append(".summary{border-top:1.5px solid #1e293b;padding-top:6px;}");
            sb.Append(".sum-row{display:flex;justify-content:space-between;margin-bottom:3px;}");
            sb.Append(".sum-grand{font-size:1.12em;font-weight:800;margin-top:5px;padding-top:4px;border-top:1px dashed #94a3b8;}");
            sb.Append(".words{font-style:italic;font-size:0.88em;color:#334155;margin-top:5px;}");
            sb.Append(".sigs{display:grid;grid-template-columns:1fr 1fr;gap:16px;margin-top:20px;text-align:center;font-size:0.9em;break-inside:avoid;}");
            sb.Append(".sig-space{height:48px;}");
            sb.Append(".verify-box{margin-top:12px;padding:6px 8px;border:1px solid #cbd5e1;border-radius:6px;background:#f8fafc;font-size:0.78em;color:#334155;display:flex;justify-content:space-between;align-items:center;gap:8px;break-inside:avoid;}");
            sb.Append(".footer-note{text-align:center;margin-top:10px;font-size:0.84em;color:#475569;}");
            sb.Append("@media print{body{padding:0;}.wm-overlay{position:fixed;}}");
            sb.Append("</style></head><body>");

            if (!string.IsNullOrWhiteSpace(watermark))
                sb.Append($"<div class=\"wm-overlay\"><div class=\"wm-text\">{Enc(watermark)}</div></div>");

            sb.Append("<div class=\"doc-sheet\">");
            sb.Append("<div class=\"doc-header\">");
            sb.Append($"<div class=\"org-name\">{Enc(orgName)}</div>");
            if (!string.IsNullOrWhiteSpace(orgTaxCode) && showTaxCode)
                sb.Append($"<div class=\"doc-sub\">MST: {Enc(orgTaxCode)}</div>");
            if (!string.IsNullOrWhiteSpace(orgAddress))
                sb.Append($"<div class=\"doc-sub\">{Enc(orgAddress)}</div>");
            if (!string.IsNullOrWhiteSpace(orgHotline))
                sb.Append($"<div class=\"doc-sub\">Hotline: {Enc(orgHotline)}</div>");
            sb.Append($"<div class=\"doc-title\">{Enc(title)}</div>");
            if (!string.IsNullOrWhiteSpace(subtitle))
                sb.Append($"<div class=\"doc-sub\">{Enc(subtitle)}</div>");
            sb.Append($"<div class=\"doc-sub\">Số phiếu: <strong>{Enc(docNo)}</strong> · {Enc(createdAt)}</div>");
            sb.Append("</div>");

            if (showCustomer)
            {
                sb.Append("<div class=\"meta-grid\">");
                sb.Append($"<div><strong>Khách hàng:</strong> {Enc(customerName)}{(!string.IsNullOrWhiteSpace(customerPhone) ? $" — SĐT: {Enc(customerPhone)}" : "")}</div>");
                if (showTaxCode && !string.IsNullOrWhiteSpace(customerTaxCode))
                    sb.Append($"<div><strong>MST người mua:</strong> {Enc(customerTaxCode)}</div>");
                if (!string.IsNullOrWhiteSpace(customerCccd))
                    sb.Append($"<div><strong>CCCD/CMND:</strong> {Enc(customerCccd)}</div>");
                if (!string.IsNullOrWhiteSpace(customerAddress))
                    sb.Append($"<div><strong>Địa chỉ:</strong> {Enc(customerAddress)}</div>");
                if (!string.IsNullOrWhiteSpace(cashier))
                    sb.Append($"<div><strong>Nhân viên / Thu ngân:</strong> {Enc(cashier)}</div>");
                sb.Append("</div>");
            }

            if (lines.Count > 0)
            {
                sb.Append("<table class=\"items\"><thead><tr>");
                foreach (var col in columns)
                    sb.Append($"<th style=\"text-align:{Enc(col.Align)}\">{Enc(col.Label)}</th>");
                sb.Append("</tr></thead><tbody>");

                for (var i = 0; i < lines.Count; i++)
                {
                    if (lines[i] is not JsonObject ln) continue;
                    sb.Append("<tr>");
                    foreach (var col in columns)
                    {
                        sb.Append($"<td style=\"text-align:{Enc(col.Align)}\">{RenderCellValue(ln, col.Key, i + 1, showWarrantyInfo, true, showWeights)}</td>");
                    }
                    sb.Append("</tr>");
                }
                sb.Append("</tbody></table>");
            }

            sb.Append("<div class=\"summary\">");
            if (subTotal > 0 || grandTotal > 0)
                sb.Append($"<div class=\"sum-row\"><span>Cộng tiền hàng:</span><strong>{FmtVnd(subTotal > 0 ? subTotal : grandTotal)}</strong></div>");
            if (discountTotal > 0)
                sb.Append($"<div class=\"sum-row\"><span>Chiết khấu:</span><span>-{FmtVnd(discountTotal)}</span></div>");
            if (taxAmount > 0)
                sb.Append($"<div class=\"sum-row\"><span>Thuế GTGT (VAT):</span><span>{FmtVnd(taxAmount)}</span></div>");
            if (buybackTotal > 0)
                sb.Append($"<div class=\"sum-row\"><span>Thu đổi cũ:</span><span>-{FmtVnd(buybackTotal)}</span></div>");

            sb.Append($"<div class=\"sum-row sum-grand\"><span>{(netSettlement < 0 ? "CỬA HÀNG CHI TRẢ:" : "TỔNG THANH TOÁN:")}</span><span>{FmtVnd(Math.Abs(netSettlement))}</span></div>");
            sb.Append($"<div class=\"words\">Bằng chữ: {Enc(ToVietnameseWords(Math.Abs(netSettlement)))}</div>");
            sb.Append("</div>");

            if (showSignatures)
            {
                sb.Append("<div class=\"sigs\">");
                sb.Append($"<div><strong>KHÁCH HÀNG</strong><div class=\"doc-sub\">{Enc(buyerSignNote)}</div><div class=\"sig-space\"></div></div>");
                sb.Append($"<div><strong>ĐẠI DIỆN ĐƠN VỊ</strong><div class=\"doc-sub\">{Enc(sellerSignNote)}</div><div class=\"sig-space\"></div></div>");
                sb.Append("</div>");
            }

            if (showQrVerify)
            {
                var copyTag = ctx.IsPreview
                    ? "BẢN XEM TRƯỚC"
                    : (ctx.PrintSequenceNo <= 1 ? "BẢN GỐC (Lần 1)" : $"BẢN SAO (Lần {ctx.PrintSequenceNo})");
                var shortHash = !string.IsNullOrWhiteSpace(ctx.PayloadHashSha256) && ctx.PayloadHashSha256.Length >= 12
                    ? ctx.PayloadHashSha256[..12]
                    : "PREVIEW";
                sb.Append("<div class=\"verify-box\">");
                sb.Append($"<div><strong>{Enc(copyTag)}</strong> · Mã lệnh: <code>{Enc(ctx.PrintJobNo)}</code><br/>Người in: {Enc(ctx.ActorUsername)} · SHA256: <code>{Enc(shortHash)}</code></div>");
                sb.Append($"<div style=\"text-align:right\">Mã xác thực<br/><strong>{Enc(ctx.VerificationCode ?? "PREVIEW-ONLY")}</strong></div>");
                sb.Append("</div>");
            }

            if (!string.IsNullOrWhiteSpace(footerNote))
                sb.Append($"<div class=\"footer-note\">{Enc(footerNote)}</div>");

            sb.Append("</div></body></html>");
            return sb.ToString();
        }

        private sealed record ColumnDef(string Key, string Label, string Align, int WidthPct = 0);

        private static List<ColumnDef> ParseColumnsV1(
            JsonElement layout, bool showWeights, bool showWarrantyInfo, bool showFees, string feeLabel)
        {
            var list = new List<ColumnDef>();
            if (layout.TryGetProperty("columns", out var colsEl) && colsEl.ValueKind == JsonValueKind.Array)
            {
                foreach (var c in colsEl.EnumerateArray())
                {
                    if (c.TryGetProperty("visible", out var vis) && vis.ValueKind == JsonValueKind.False)
                        continue;
                    var key = GetStr(c, "key", "");
                    if (string.IsNullOrWhiteSpace(key)) continue;
                    var label = GetStr(c, "label", key);
                    var align = NormalizeAlign(GetStr(c, "align", "left"));
                    list.Add(new ColumnDef(key, label, align));
                }
            }

            if (list.Count > 0) return list;

            list.Add(new ColumnDef("ProductName", "Hàng hóa", "left"));
            if (showWeights) list.Add(new ColumnDef("Weights", "Trọng lượng", "right"));
            if (showWarrantyInfo) list.Add(new ColumnDef("WarrantyMonths", "Bảo hành", "center"));
            list.Add(new ColumnDef("Qty", "SL", "right"));
            list.Add(new ColumnDef("UnitPrice", "Đơn giá", "right"));
            if (showFees) list.Add(new ColumnDef("TotalFee", feeLabel, "right"));
            list.Add(new ColumnDef("LineTotal", "Thành tiền", "right"));
            return list;
        }

        private static string ResolveFieldPathForDisplay(string path, JsonObject rootObj, PrintRenderContext ctx)
        {
            if (string.IsNullOrWhiteSpace(path)) return string.Empty;

            // 1. Bien he thong Print.*
            if (path.Equals("Print.JobNo", StringComparison.OrdinalIgnoreCase)) return ctx.PrintJobNo;
            if (path.Equals("Print.SequenceNo", StringComparison.OrdinalIgnoreCase)) return ctx.PrintSequenceNo.ToString(CultureInfo.InvariantCulture);
            if (path.Equals("Print.CopyLabel", StringComparison.OrdinalIgnoreCase))
                return ctx.IsPreview ? "BẢN XEM TRƯỚC" : (ctx.PrintSequenceNo <= 1 ? "BẢN GỐC" : $"BẢN SAO LẦN {ctx.PrintSequenceNo}");
            if (path.Equals("Print.VerificationCode", StringComparison.OrdinalIgnoreCase)) return ctx.VerificationCode ?? "PREVIEW-ONLY";
            if (path.Equals("Print.ActorUsername", StringComparison.OrdinalIgnoreCase)) return ctx.ActorUsername;

            // 2. Tong tien bang chu
            if (path.Equals("Summary.GrandTotalWords", StringComparison.OrdinalIgnoreCase))
            {
                var explicitWords = ReadDotPath(rootObj, "Summary.GrandTotalWords") ?? ReadDotPath(rootObj, "grandTotalWords");
                if (!string.IsNullOrWhiteSpace(explicitWords)) return explicitWords;
                var gt = ReadPathDecimal(rootObj, "Summary.GrandTotal", "grandTotal");
                return ToVietnameseWords(gt);
            }

            // 3. Tra cuu truc tiep + alias quen thuoc cua ReceiptPrintModal
            var val = ReadDotPath(rootObj, path);
            if (val == null)
            {
                val = path.ToLowerInvariant() switch
                {
                    "company.name" => ReadDotPath(rootObj, "orgName"),
                    "company.address" => ReadDotPath(rootObj, "orgAddress"),
                    "company.hotline" => ReadDotPath(rootObj, "orgHotline"),
                    "company.taxcode" => ReadDotPath(rootObj, "orgTaxCode"),
                    "order.orderno" => ReadDotPath(rootObj, "orderNo"),
                    "order.createdat" => ReadDotPath(rootObj, "createdAt"),
                    "order.cashiername" => ReadDotPath(rootObj, "cashier") ?? ctx.ActorUsername,
                    "customer.fullname" => ReadDotPath(rootObj, "customer.fullName") ?? ReadDotPath(rootObj, "buyerName"),
                    "customer.phone" => ReadDotPath(rootObj, "customer.phone"),
                    "customer.taxcode" => ReadDotPath(rootObj, "customer.taxCode") ?? ReadDotPath(rootObj, "buyerTaxCode"),
                    "customer.address" => ReadDotPath(rootObj, "customer.permanentAddress") ?? ReadDotPath(rootObj, "customer.addressLine"),
                    "customer.identityno" => ReadDotPath(rootObj, "customer.identityNo"),
                    "summary.subtotal" => ReadDotPath(rootObj, "subTotal"),
                    "summary.discounttotal" => ReadDotPath(rootObj, "discountTotal"),
                    "summary.taxamount" => ReadDotPath(rootObj, "taxAmount"),
                    "summary.buybacktotal" => ReadDotPath(rootObj, "buybackTotal"),
                    "summary.grandtotal" => ReadDotPath(rootObj, "grandTotal"),
                    _ => null
                };
            }

            if (string.IsNullOrEmpty(val)) return string.Empty;

            if (IsMoneyFieldKey(path) && decimal.TryParse(val, NumberStyles.Any, CultureInfo.InvariantCulture, out var money))
                return FmtVnd(money);

            return val;
        }

        private static string RenderCellValue(
            JsonObject ln, string rawKey, int rowIdx, bool showSerialSub, bool showSkuSub, bool showWeights)
        {
            var key = rawKey.StartsWith("Lines[].", StringComparison.OrdinalIgnoreCase)
                ? rawKey["Lines[].".Length..]
                : rawKey;

            switch (key.ToLowerInvariant())
            {
                case "rowindex":
                case "stt":
                    return rowIdx.ToString(CultureInfo.InvariantCulture);

                case "productname":
                    var name = ReadObjStr(ln, "productName", "ProductName", ReadObjStr(ln, "name", "Name", ""));
                    var lineType = ReadObjStr(ln, "lineType", "LineType", "");
                    var sku = ReadObjStr(ln, "skuCode", "SkuCode", ReadObjStr(ln, "sku", "SKU", ""));
                    var serial = ReadObjStr(ln, "serialNo", "SerialNo", "");
                    var purity = ReadObjStr(ln, "goldPurityPercent", "GoldPurityPercent", "");
                    var prefix = string.Equals(lineType, "BUYBACK", StringComparison.OrdinalIgnoreCase) ? "[THU ĐỔI] " : "";
                    var html = $"<strong>{Enc(prefix + name)}</strong>";
                    if (showSkuSub && !string.IsNullOrWhiteSpace(sku)) html += $"<div style=\"font-size:0.84em;color:#475569\">Mã: {Enc(sku)}</div>";
                    if (showSerialSub && !string.IsNullOrWhiteSpace(serial)) html += $"<div style=\"font-size:0.84em;color:#334155\">S/N: {Enc(serial)}</div>";
                    if (showWeights && !string.IsNullOrWhiteSpace(purity)) html += $"<div style=\"font-size:0.84em\">Hàm lượng: {Enc(purity)}%</div>";
                    return html;

                case "weights":
                    var tlt = ReadObjStr(ln, "totalWeight", "TotalWeight", "");
                    var tlh = ReadObjStr(ln, "stoneWeight", "StoneWeight", "0");
                    var tlv = ReadObjStr(ln, "goldWeight", "GoldWeight", ReadObjStr(ln, "qty", "Qty", ""));
                    var unitW = ReadObjStr(ln, "unitCode", "UnitCode", "");
                    return !string.IsNullOrWhiteSpace(tlt)
                        ? Enc($"{tlt} / {tlh} / {tlv} {unitW}".Trim())
                        : Enc($"{tlv} {unitW}".Trim());

                case "warrantymonths":
                    var wm = ReadObjStr(ln, "warrantyMonths", "WarrantyMonths", "");
                    return !string.IsNullOrWhiteSpace(wm) && wm != "0" ? Enc($"{wm} tháng") : "Theo tem";

                case "qty":
                    var qty = ReadObjStr(ln, "qty", "Qty", "0");
                    var unit = ReadObjStr(ln, "unitCode", "UnitCode", ReadObjStr(ln, "unit", "Unit", ""));
                    return Enc($"{qty} {unit}".Trim());

                case "unitprice":
                    return Enc(FmtVnd(ReadObjDecimal(ln, "unitPrice", "UnitPrice")));

                case "totalfee":
                    decimal fee;
                    try
                    {
                        fee = ReadObjDecimal(ln, "totalFee", "TotalFee")
                            + ReadObjDecimal(ln, "laborFee", "LaborFee")
                            + ReadObjDecimal(ln, "stoneFee", "StoneFee")
                            + ReadObjDecimal(ln, "craftFee", "CraftFee")
                            + ReadObjDecimal(ln, "prepFee", "PrepFee");
                    }
                    catch (OverflowException)
                    {
                        throw new BusinessException("Tổng các khoản phụ phí trên dòng chứng từ vượt quá giới hạn tính toán.");
                    }
                    return Enc(FmtVnd(fee));

                case "linetotal":
                    var lt = ReadObjDecimal(ln, "lineTotal", "LineTotal");
                    var isBuyback = string.Equals(ReadObjStr(ln, "lineType", "LineType", ""), "BUYBACK", StringComparison.OrdinalIgnoreCase);
                    return $"<strong>{Enc((isBuyback ? "-" : "") + FmtVnd(lt))}</strong>";

                default:
                    // Cot dong bat ky tu Dataset (VD: SkuCode, SerialNo, BatchNo, ExpiryDate, CostPrice, UnitCost...)
                    var dynamicVal = ReadObjStr(ln, key, key, "");
                    if (string.IsNullOrEmpty(dynamicVal)) return string.Empty;
                    if (IsMoneyFieldKey(key) && decimal.TryParse(dynamicVal, NumberStyles.Any, CultureInfo.InvariantCulture, out var moneyVal))
                        return Enc(FmtVnd(moneyVal));
                    return Enc(dynamicVal);
            }
        }

        private static bool IsMoneyFieldKey(string key)
        {
            var last = key.Contains('.') ? key[(key.LastIndexOf('.') + 1)..] : key;
            if (last.EndsWith("Words", StringComparison.OrdinalIgnoreCase)) return false;
            return last.Contains("Price", StringComparison.OrdinalIgnoreCase)
                || last.Contains("Total", StringComparison.OrdinalIgnoreCase)
                || last.Contains("Amount", StringComparison.OrdinalIgnoreCase)
                || last.Contains("Fee", StringComparison.OrdinalIgnoreCase)
                || last.Contains("Cost", StringComparison.OrdinalIgnoreCase);
        }

        private static string NormalizeAlign(string? align)
            => align?.ToLowerInvariant() is "center" or "right" ? align.ToLowerInvariant() : "left";

        private static string Enc(string? s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s
                .Replace("&", "&amp;")
                .Replace("<", "&lt;")
                .Replace(">", "&gt;")
                .Replace("\"", "&quot;")
                .Replace("'", "&#39;");
        }

        private static string FmtVnd(decimal v)
            => $"{Math.Round(v, 0, MidpointRounding.AwayFromZero).ToString("#,##0", CultureInfo.GetCultureInfo("vi-VN"))}đ";

        private static string GetStr(JsonElement el, string prop, string fallback)
            => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? fallback) : fallback;

        private static bool GetBool(JsonElement el, string prop, bool fallback)
            => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False) ? v.GetBoolean() : fallback;

        private static int GetInt(JsonElement el, string prop, int fallback)
            => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : fallback;

        private static int GetNestedInt(JsonElement el, string parent, string prop, int fallback)
            => el.ValueKind == JsonValueKind.Object && el.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? GetInt(p, prop, fallback) : fallback;

        private static JsonArray GetArrayNode(JsonObject root, string key1, string key2)
        {
            if (TryGetIgnoreCase(root, key1) is JsonArray a1) return a1;
            if (TryGetIgnoreCase(root, key2) is JsonArray a2) return a2;
            return new JsonArray();
        }

        private static string ReadPathStr(JsonObject root, string path1, string path2, string fallback)
        {
            var v1 = ReadDotPath(root, path1);
            if (!string.IsNullOrWhiteSpace(v1)) return v1;
            if (!string.IsNullOrWhiteSpace(path2))
            {
                var v2 = ReadDotPath(root, path2);
                if (!string.IsNullOrWhiteSpace(v2)) return v2;
            }
            return fallback;
        }

        private static decimal ReadPathDecimal(JsonObject root, string path1, string path2)
        {
            var raw = ReadPathStr(root, path1, path2, "0");
            return decimal.TryParse(raw, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
        }

        private static string? ReadDotPath(JsonObject root, string dotPath)
        {
            if (string.IsNullOrWhiteSpace(dotPath)) return null;
            JsonNode? cur = root;
            foreach (var part in dotPath.Split('.'))
            {
                if (cur is not JsonObject obj) return null;
                cur = TryGetIgnoreCase(obj, part);
                if (cur == null) return null;
            }
            return cur is JsonValue val ? val.ToString() : null;
        }

        private static string ReadObjStr(JsonObject obj, string k1, string k2, string fallback)
        {
            var n = TryGetIgnoreCase(obj, k1) ?? TryGetIgnoreCase(obj, k2);
            return n is JsonValue v ? (v.ToString() ?? fallback) : fallback;
        }

        private static decimal ReadObjDecimal(JsonObject obj, string k1, string k2)
        {
            var s = ReadObjStr(obj, k1, k2, "0");
            return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out var d) ? d : 0m;
        }

        private static JsonNode? TryGetIgnoreCase(JsonObject obj, string key)
        {
            foreach (var kv in obj)
            {
                if (string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase))
                    return kv.Value;
            }
            return null;
        }
    }
}
