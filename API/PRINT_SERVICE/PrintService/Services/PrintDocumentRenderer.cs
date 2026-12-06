using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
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
        private static readonly HashSet<string> SensitiveCostFields = new(StringComparer.OrdinalIgnoreCase)
        {
            "costPrice", "unitCost", "exactCogs", "netCogs", "grossProfit", "grossMargin", "grossMarginPct"
        };

        private static readonly string[] ForbiddenTokens =
        {
            "<script", "</script", "javascript:", "onerror=", "onload=", "onclick=", "file://"
        };

        public static void ValidateLayoutSafety(string layoutJson, string? paperConfigJson = null)
        {
            if (string.IsNullOrWhiteSpace(layoutJson))
                throw new BusinessException("LayoutJson không được để trống.");

            try
            {
                using var _ = JsonDocument.Parse(layoutJson);
            }
            catch (JsonException ex)
            {
                throw new BusinessException($"LayoutJson không đúng cú pháp JSON: {ex.Message}");
            }

            if (!string.IsNullOrWhiteSpace(paperConfigJson))
            {
                try
                {
                    using var _ = JsonDocument.Parse(paperConfigJson);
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
            var rounded = (long)Math.Round(Math.Abs(amount), 0, MidpointRounding.AwayFromZero);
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

        public string RenderDocumentHtml(string layoutJson, string paperConfigJson, JsonNode sanitizedPayload, PrintRenderContext ctx)
        {
            ValidateLayoutSafety(layoutJson, paperConfigJson);

            using var layoutDoc = JsonDocument.Parse(layoutJson);
            using var paperDoc = JsonDocument.Parse(string.IsNullOrWhiteSpace(paperConfigJson) ? "{}" : paperConfigJson);
            var layout = layoutDoc.RootElement;
            var paper = paperDoc.RootElement;

            var paperSize = GetStr(paper, "size", "A5");
            var widthMm = GetInt(paper, "widthMm", paperSize.StartsWith("K80", StringComparison.OrdinalIgnoreCase) ? 80 : (paperSize == "A4" ? 210 : 148));
            var marginTop = GetNestedInt(paper, "marginsMm", "top", widthMm <= 85 ? 4 : 10);
            var marginRight = GetNestedInt(paper, "marginsMm", "right", widthMm <= 85 ? 4 : 10);
            var marginBottom = GetNestedInt(paper, "marginsMm", "bottom", widthMm <= 85 ? 4 : 10);
            var marginLeft = GetNestedInt(paper, "marginsMm", "left", widthMm <= 85 ? 4 : 10);
            var isThermal = widthMm <= 85;

            var title = GetStr(layout, "title", "CHỨNG TỪ / HÓA ĐƠN");
            var subtitle = GetStr(layout, "subtitle", "");
            var footerNote = GetStr(layout, "footerNote", "Cảm ơn Quý khách!");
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

            var rootObj = sanitizedPayload as JsonObject ?? new JsonObject();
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

            var columns = ParseColumns(layout, showWeights, showWarrantyInfo, showFees, feeColumnLabel);

            var sb = new StringBuilder(4096);
            sb.Append("<!DOCTYPE html><html lang=\"vi\"><head><meta charset=\"utf-8\"/>");
            sb.Append($"<title>{Enc(title)} - {Enc(docNo)}</title>");
            sb.Append("<style>");
            sb.Append($"@page {{ size: {widthMm}mm auto; margin: {marginTop}mm {marginRight}mm {marginBottom}mm {marginLeft}mm; }}");
            sb.Append("*{box-sizing:border-box;}");
            sb.Append($"body{{margin:0;padding:{(isThermal ? "4mm" : "8mm")};font-family:{(isThermal ? "'Consolas','Courier New',monospace" : "'Segoe UI',Inter,Arial,sans-serif")};color:#0f172a;background:#fff;font-size:{(isThermal ? "11px" : "12.5px")};line-height:1.45;position:relative;}}");
            sb.Append($".doc-sheet{{width:100%;max-width:{(isThermal ? "76mm" : $"{widthMm - marginLeft - marginRight}mm")};margin:0 auto;position:relative;}}");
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
            {
                sb.Append($"<div class=\"wm-overlay\"><div class=\"wm-text\">{Enc(watermark)}</div></div>");
            }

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
                        sb.Append($"<td style=\"text-align:{Enc(col.Align)}\">{RenderCellValue(ln, col.Key, i + 1, showWarrantyInfo, showWeights)}</td>");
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

        private sealed record ColumnDef(string Key, string Label, string Align);

        private static List<ColumnDef> ParseColumns(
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
                    var align = GetStr(c, "align", "left");
                    if (align is not ("left" or "right" or "center")) align = "left";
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

        private static string RenderCellValue(JsonObject ln, string key, int rowIdx, bool showWarranty, bool showWeights)
        {
            switch (key.ToLowerInvariant())
            {
                case "rowindex":
                case "stt":
                    return rowIdx.ToString(CultureInfo.InvariantCulture);

                case "productname":
                    var name = ReadObjStr(ln, "productName", "ProductName", "");
                    var lineType = ReadObjStr(ln, "lineType", "LineType", "");
                    var sku = ReadObjStr(ln, "skuCode", "SkuCode", "");
                    var serial = ReadObjStr(ln, "serialNo", "SerialNo", "");
                    var purity = ReadObjStr(ln, "goldPurityPercent", "GoldPurityPercent", "");
                    var prefix = string.Equals(lineType, "BUYBACK", StringComparison.OrdinalIgnoreCase) ? "[THU ĐỔI] " : "";
                    var html = $"<strong>{Enc(prefix + name)}</strong>";
                    if (!string.IsNullOrWhiteSpace(sku)) html += $"<div style=\"font-size:0.84em;color:#475569\">Mã: {Enc(sku)}</div>";
                    if (showWarranty && !string.IsNullOrWhiteSpace(serial)) html += $"<div style=\"font-size:0.84em;color:#334155\">S/N: {Enc(serial)}</div>";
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
                    var unit = ReadObjStr(ln, "unitCode", "UnitCode", "");
                    return Enc($"{qty} {unit}".Trim());

                case "unitprice":
                    return Enc(FmtVnd(ReadObjDecimal(ln, "unitPrice", "UnitPrice")));

                case "totalfee":
                    var fee = ReadObjDecimal(ln, "totalFee", "TotalFee")
                        + ReadObjDecimal(ln, "laborFee", "LaborFee")
                        + ReadObjDecimal(ln, "stoneFee", "StoneFee")
                        + ReadObjDecimal(ln, "craftFee", "CraftFee")
                        + ReadObjDecimal(ln, "prepFee", "PrepFee");
                    return Enc(FmtVnd(fee));

                case "linetotal":
                    var lt = ReadObjDecimal(ln, "lineTotal", "LineTotal");
                    var isBuyback = string.Equals(ReadObjStr(ln, "lineType", "LineType", ""), "BUYBACK", StringComparison.OrdinalIgnoreCase);
                    return $"<strong>{Enc((isBuyback ? "-" : "") + FmtVnd(lt))}</strong>";

                default:
                    return Enc(ReadObjStr(ln, key, key, ""));
            }
        }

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
            => el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? (v.GetString() ?? fallback) : fallback;

        private static bool GetBool(JsonElement el, string prop, bool fallback)
            => el.TryGetProperty(prop, out var v) && (v.ValueKind == JsonValueKind.True || v.ValueKind == JsonValueKind.False) ? v.GetBoolean() : fallback;

        private static int GetInt(JsonElement el, string prop, int fallback)
            => el.TryGetProperty(prop, out var v) && v.TryGetInt32(out var n) ? n : fallback;

        private static int GetNestedInt(JsonElement el, string parent, string prop, int fallback)
            => el.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? GetInt(p, prop, fallback) : fallback;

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
