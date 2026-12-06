using System.Text.Json;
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
        [InlineData("{\"logo\":\"file:///etc/passwd\"}")]
        public void ValidateLayoutSafety_BlocksDangerousXssSstiSsrfPayloads(string unsafeLayout)
        {
            Assert.Throws<BusinessException>(() => PrintDocumentRenderer.ValidateLayoutSafety(unsafeLayout));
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
        public void RenderDocumentHtml_InjectsServerWatermark_EscapesUserData_AndAppliesCustomColumns()
        {
            const string layoutJson = """
            {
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
            Assert.DoesNotContain(">Đơn giá<", html); // Hidden column must not render
            Assert.DoesNotContain("<script>x</script>", html); // Must be HTML-encoded
            Assert.Contains("&lt;script&gt;x&lt;/script&gt;", html);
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

            // Explicit Deny must override Allow
            Assert.False(PermissionEvaluator.IsAuthorized(
                "print.document.reprint",
                new[] { "print.document.print", "print.document.reprint" },
                new[] { "print.document.reprint" },
                orgA,
                orgA));

            // Cross-tenant attempt must fail closed
            Assert.False(PermissionEvaluator.IsAuthorized(
                "print.audit.view",
                new[] { "print.audit.view" },
                null,
                orgA,
                orgB));
        }
    }
}
