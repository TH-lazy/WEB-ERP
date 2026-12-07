using System.Text.Json;
using System.Text.Json.Nodes;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using PrintService.Services;
using Xunit;

namespace ERP.UnitTests
{
    public class PrintEngineTests
    {
        private readonly PrintDocumentRenderer _renderer = new();

        [Theory]
        [InlineData("{\"title\":\"<script>alert(1)</script>\"}")]
        [InlineData("{\"title\":\"javascript:void(0)\"}")]
        [InlineData("{\"footerNote\":\"<img onerror=alert(1)>\"}")]
        [InlineData("{\"footerNote\":\"<details open ontoggle=alert(1)>\"}")]
        [InlineData("{\"footerNote\":\"<input onfocus=alert(1)>\"}")]
        [InlineData("{\"footerNote\":\"<iframe src='https://evil.com'>\"}")]
        [InlineData("{\"footerNote\":\"<svg onload=alert(1)>\"}")]
        [InlineData("{\"logo\":\"file:///etc/passwd\"}")]
        public void ValidateLayoutSafety_BlocksDangerousXssSstiSsrfPayloads(string unsafeLayout)
        {
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ValidateLayoutSafety(unsafeLayout));
        }

        [Theory]
        [InlineData("http://example.com/logo.png")]
        [InlineData("https://localhost/logo.png")]
        [InlineData("https://127.0.0.1/logo.png")]
        [InlineData("https://169.254.169.254/latest/meta-data")]
        [InlineData("https://192.168.1.50/logo.png")]
        [InlineData("https://10.0.0.5/logo.png")]
        [InlineData("data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=")]
        public void ValidateImageSource_BlocksSsrfInternalUrlsAndSvg(string badSrc)
        {
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ValidateImageSource(badSrc));
        }

        [Fact]
        public void ValidateImageSource_BlocksOversizeBase64_AndAllowsSmallPngAndPublicHttps()
        {
            var smallPng = "data:image/png;base64," + Convert.ToBase64String(new byte[128]);
            PrintDocumentRenderer.ValidateImageSource(smallPng);
            PrintDocumentRenderer.ValidateImageSource("https://cdn.example.com/logo.png");

            var oversized = "data:image/png;base64," + Convert.ToBase64String(new byte[210 * 1024]);
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ValidateImageSource(oversized));
        }

        [Fact]
        public void SanitizePayloadForPermissions_StripsSensitiveCostFields_WhenCallerLacksCostPermission()
        {
            using var doc = JsonDocument.Parse(
                """
                {
                  "orderNo": "ORD-001",
                  "grossProfit": 500000,
                  "lines": [
                    { "productName": "Laptop Pro", "unitPrice": 25000000, "costPrice": 20000000, "unitCost": 20000000 }
                  ]
                }
                """);

            var stripped = PrintDocumentRenderer.SanitizePayloadForPermissions(doc.RootElement, canViewCost: false);
            var json = stripped.ToJsonString();

            Assert.DoesNotContain("costPrice", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("unitCost", json, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("grossProfit", json, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("unitPrice", json, StringComparison.OrdinalIgnoreCase);

            var allowed = PrintDocumentRenderer.SanitizePayloadForPermissions(doc.RootElement, canViewCost: true);
            Assert.Contains("costPrice", allowed.ToJsonString(), StringComparison.OrdinalIgnoreCase);
        }

        [Theory]
        [InlineData(0, "Không đồng.")]
        [InlineData(150000, "Một trăm năm mươi nghìn đồng chẵn.")]
        [InlineData(22000000, "Hai mươi hai triệu đồng chẵn.")]
        [InlineData(30480000, "Ba mươi triệu bốn trăm tám mươi nghìn đồng chẵn.")]
        public void ToVietnameseWords_FormatsCurrencyAccurately(decimal amount, string expected)
        {
            var actual = PrintDocumentRenderer.ToVietnameseWords(amount);
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void RenderDocumentHtml_V1BackwardCompatibility_EscapesUserDataAndAppliesCustomColumns()
        {
            const string layoutJson = """
            {
              "schemaVersion": "1.0",
              "title": "HÓA ĐƠN TÙY BIẾN CHI NHÁNH 2",
              "showSignatures": true,
              "showQrVerify": true,
              "columns": [
                { "key": "stt", "label": "#", "align": "center", "visible": true },
                { "key": "ProductName", "label": "Mặt hàng", "align": "left", "visible": true },
                { "key": "UnitPrice", "label": "Đơn giá", "align": "right", "visible": false },
                { "key": "LineTotal", "label": "Tổng dòng", "align": "right", "visible": true }
              ]
            }
            """;
            const string paperJson = """{"size":"A5","widthMm":148,"marginsMm":{"top":8,"right":8,"bottom":8,"left":8}}""";

            using var payloadDoc = JsonDocument.Parse("""
            {
              "orgName": "Store <b>XSS</b>",
              "orderNo": "ORD-2026-999",
              "lines": [
                { "productName": "Chuột <script>x</script>", "qty": 2, "unitCode": "Cái", "unitPrice": 250000, "lineTotal": 500000 }
              ],
              "grandTotal": 500000
            }
            """);

            var sanitized = PrintDocumentRenderer.SanitizePayloadForPermissions(payloadDoc.RootElement, canViewCost: false);
            var hash = PrintDocumentRenderer.ComputePayloadHashSha256(sanitized.ToJsonString());
            var verifyCode = PrintDocumentRenderer.GenerateVerificationCode(Guid.Parse("11111111-1111-1111-1111-111111111111"), hash);

            var html = _renderer.RenderDocumentHtml(layoutJson, paperJson, sanitized, new PrintRenderContext
            {
                PrintJobNo = "PRT-20261206-TEST01",
                PrintSequenceNo = 2,
                WatermarkText = "BẢN SAO — IN LẦN THỨ 2",
                VerificationCode = verifyCode,
                PayloadHashSha256 = hash,
                ActorUsername = "cashier01",
                IsPreview = false
            });

            Assert.Contains("HÓA ĐƠN TÙY BIẾN CHI NHÁNH 2", html);
            Assert.Contains("BẢN SAO — IN LẦN THỨ 2", html);
            Assert.Contains(verifyCode, html);
            Assert.Contains("Mặt hàng", html);
            Assert.Contains("Tổng dòng", html);
            Assert.DoesNotContain(">Đơn giá<", html);
            Assert.DoesNotContain("<script>x</script>", html);
            Assert.Contains("&lt;script&gt;x&lt;/script&gt;", html);
        }

        [Fact]
        public void RenderDocumentHtml_V2Blocks_InterpolatesSafely_RendersDynamicColumns_AndHidesCostWithoutPermission()
        {
            const string layoutV2 = """
            {
              "schemaVersion": "2.0",
              "theme": { "fontFamily": "sans", "baseFontSizePx": 12, "primaryColor": "#0f172a", "accentColor": "#1e3a8a" },
              "blocks": [
                {
                  "id": "b-top-note",
                  "type": "TEXT",
                  "visible": true,
                  "props": {
                    "content": "Đơn {{Order.OrderNo}} của {{Customer.FullName}} ({{Customer.Phone}}) — Bằng chữ: {{Summary.GrandTotalWords}}",
                    "align": "left",
                    "fontSizePx": 11,
                    "boxed": true
                  }
                },
                {
                  "id": "b-grid",
                  "type": "FIELD_GRID",
                  "visible": true,
                  "props": {
                    "columns": 2,
                    "fields": [
                      { "label": "CCCD", "path": "Customer.IdentityNo" },
                      { "label": "Mã lệnh in", "path": "Print.JobNo" }
                    ]
                  }
                },
                {
                  "id": "b-items",
                  "type": "ITEMS_TABLE",
                  "visible": true,
                  "props": {
                    "showHeader": true,
                    "columns": [
                      { "key": "RowIndex", "label": "STT", "align": "center", "visible": true, "widthPct": 8 },
                      { "key": "ProductName", "label": "Sản phẩm", "align": "left", "visible": true, "widthPct": 35 },
                      { "key": "Lines[].SerialNo", "label": "IMEI/Serial", "align": "left", "visible": true, "widthPct": 22 },
                      { "key": "Lines[].CostPrice", "label": "Giá vốn", "align": "right", "visible": true, "widthPct": 17 },
                      { "key": "LineTotal", "label": "Thành tiền", "align": "right", "visible": true, "widthPct": 18 }
                    ]
                  }
                },
                {
                  "id": "b-sigs",
                  "type": "SIGNATURES",
                  "visible": true,
                  "props": {
                    "slots": [
                      { "title": "NGƯỜI MUA", "note": "(Ký tên)" },
                      { "title": "THỦ KHO", "note": "(Ký tên)" },
                      { "title": "KẾ TOÁN", "note": "(Ký, đóng dấu)" }
                    ]
                  }
                }
              ]
            }
            """;
            const string paperJson = """{"size":"A4","widthMm":210,"marginsMm":{"top":10,"right":10,"bottom":10,"left":10}}""";

            using var payloadDoc = JsonDocument.Parse("""
            {
              "Order": { "OrderNo": "ORD-V2-888" },
              "Customer": { "FullName": "Trần <script>bad</script> Nam", "Phone": "0912345678", "IdentityNo": "079099001234" },
              "Lines": [
                { "ProductName": "MacBook Pro M3", "SerialNo": "SN-MBP-777", "CostPrice": 35000000, "LineTotal": 42000000 }
              ],
              "Summary": { "GrandTotal": 42000000 }
            }
            """);

            // Case 1: Nhan vien KHONG co quyen view_cost -> CostPrice phai bi xoa trang
            var sanitizedNoCost = PrintDocumentRenderer.SanitizePayloadForPermissions(payloadDoc.RootElement, canViewCost: false);
            var htmlNoCost = _renderer.RenderDocumentHtml(layoutV2, paperJson, sanitizedNoCost, new PrintRenderContext
            {
                PrintJobNo = "PRT-V2-001",
                PrintSequenceNo = 1,
                VerificationCode = "VRF-1111-2222-3333",
                ActorUsername = "cashier_a"
            });

            Assert.Contains("Đơn ORD-V2-888", htmlNoCost);
            Assert.Contains("0912345678", htmlNoCost);
            Assert.Contains("079099001234", htmlNoCost);
            Assert.Contains("SN-MBP-777", htmlNoCost);
            Assert.Contains("Bốn mươi hai triệu đồng chẵn.", htmlNoCost);
            Assert.Contains("THỦ KHO", htmlNoCost);
            Assert.DoesNotContain("<script>bad</script>", htmlNoCost);
            Assert.Contains("&lt;script&gt;bad&lt;/script&gt;", htmlNoCost);
            Assert.DoesNotContain("35.000.000", htmlNoCost);
            Assert.DoesNotContain("35000000", htmlNoCost);

            // Case 2: Quan ly CO quyen view_cost -> Hien thi gia von
            var sanitizedWithCost = PrintDocumentRenderer.SanitizePayloadForPermissions(payloadDoc.RootElement, canViewCost: true);
            var htmlWithCost = _renderer.RenderDocumentHtml(layoutV2, paperJson, sanitizedWithCost, new PrintRenderContext
            {
                PrintJobNo = "PRT-V2-002",
                PrintSequenceNo = 1,
                ActorUsername = "manager_a",
                CanViewCost = true
            });
            Assert.Contains("35.000.000đ", htmlWithCost);
        }

        [Fact]
        public void RenderDocumentHtml_PreviewMode_AlwaysEnforcesPreviewWatermark()
        {
            const string layoutJson = """{"title":"PHIẾU BÁN HÀNG","showQrVerify":true}""";
            const string paperJson = """{"size":"K80","widthMm":80}""";
            var sanitized = PrintDocumentRenderer.SanitizePayloadForPermissions(null, canViewCost: false);

            var html = _renderer.RenderDocumentHtml(layoutJson, paperJson, sanitized, new PrintRenderContext
            {
                IsPreview = true,
                WatermarkText = null,
                ActorUsername = "staff01"
            });

            Assert.Contains("BẢN XEM TRƯỚC — KHÔNG CÓ GIÁ TRỊ CHỨNG TỪ", html);
            Assert.Contains("PREVIEW-ONLY", html);
        }

        [Fact]
        public void PrintPermissions_ExplicitDenyOverridesRoleAllow_AndEnforcesTenantBoundary()
        {
            var orgA = Guid.Parse("70000000-0000-0000-0000-000000000001");
            var orgB = Guid.Parse("70000000-0000-0000-0000-000000000002");

            Assert.True(PermissionEvaluator.IsAuthorized(
                "print.document.print",
                new[] { "print.document.print", "print.template.view" },
                null,
                orgA,
                orgA));

            Assert.False(PermissionEvaluator.IsAuthorized(
                "print.document.reprint",
                new[] { "print.document.print", "print.document.reprint" },
                new[] { "print.document.reprint" },
                orgA,
                orgA));

            Assert.False(PermissionEvaluator.IsAuthorized(
                "print.audit.view",
                new[] { "print.audit.view" },
                null,
                orgA,
                orgB));
        }
    }
}
