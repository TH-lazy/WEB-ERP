using System.Net.Http.Json;
using System.Text.RegularExpressions;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using IdentityService.Infrastructure.Security;
using IdentityService.Models;
using IdentityService.Repositories;
using Microsoft.Data.SqlClient;

namespace IdentityService.Services
{
    public class SaaSAppService
    {
        private readonly SaaSRepository _repo;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory? _httpFactory;
        private readonly ILogger<SaaSAppService>? _logger;

        public SaaSAppService(
            SaaSRepository repo,
            IConfiguration config,
            IHttpClientFactory? httpFactory = null,
            ILogger<SaaSAppService>? logger = null)
        {
            _repo = repo;
            _config = config;
            _httpFactory = httpFactory;
            _logger = logger;
        }

        public async Task<object?> ResolveTenantAsync(string? hostname, string? slug)
        {
            if (string.IsNullOrWhiteSpace(hostname) && string.IsNullOrWhiteSpace(slug))
                throw new BusinessException("Cần truyền hostname hoặc slug để phân giải doanh nghiệp.");

            var (tenant, industries) = await _repo.ResolveTenantByHostOrSlugAsync(hostname, slug);
            if (tenant == null) return null;

            return new
            {
                tenant,
                industries
            };
        }

        public async Task<PagedResult<dynamic>> GetOrganizationsPagedAsync(
            string? keyword, string? industryCode, string? lifecycleStatus, int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            var (items, total) = await _repo.GetOrganizationsPagedAsync(keyword, industryCode, lifecycleStatus, validPage, validPageSize);
            return new PagedResult<dynamic>
            {
                Items = items,
                TotalCount = total,
                Page = validPage,
                PageSize = validPageSize
            };
        }

        /// <summary>
        /// Saga Onboarding 1-Click cho doanh nghiệp mới (Zero Open SQL Transaction Across HTTP):
        /// 1) Shop_IdentityDb: Tạo Org + Ngành + Subdomain + Chi nhánh HQ + Bộ phận mẫu + Tài khoản ORG_ADMIN
        /// 2) PlatformService: Cấp gói License + Subscription theo hợp đồng
        /// 3) InventoryService: Tạo inv.Organizations + Kho mặc định
        /// 4) ProductService  : Đồng bộ cat.OrganizationDirectory
        /// </summary>
        public async Task<object> ProvisionOrganizationAsync(ProvisionOrganizationRequest req, string actor)
        {
            if (string.IsNullOrWhiteSpace(req.OrganizationCode) || !Regex.IsMatch(req.OrganizationCode.Trim(), @"^[A-Za-z0-9_\-]{3,40}$"))
                throw new BusinessException("Mã doanh nghiệp phải dài 3–40 ký tự (chỉ chữ, số, gạch ngang, gạch dưới).");
            if (string.IsNullOrWhiteSpace(req.OrganizationName) || req.OrganizationName.Trim().Length < 2)
                throw new BusinessException("Tên doanh nghiệp không được để trống.");
            if (string.IsNullOrWhiteSpace(req.Slug) || !Regex.IsMatch(req.Slug.Trim(), @"^[a-z0-9\-]{3,60}$"))
                throw new BusinessException("Slug URL chỉ chấp nhận chữ thường, số và dấu gạch ngang (3–60 ký tự, VD: tiemvang-kimphat).");
            if (string.IsNullOrWhiteSpace(req.AdminUsername) || req.AdminUsername.Trim().Length < 3)
                throw new BusinessException("Tên đăng nhập Admin doanh nghiệp phải có ít nhất 3 ký tự.");
            if (string.IsNullOrWhiteSpace(req.AdminPassword) || req.AdminPassword.Length < 8)
                throw new BusinessException("Mật khẩu khởi tạo Admin doanh nghiệp phải dài tối thiểu 8 ký tự.");

            var orgId = Guid.NewGuid();
            var adminUserId = Guid.NewGuid();
            var passwordHash = JwtTokenService.HashPassword(req.AdminPassword);
            var defaultWhCode = string.IsNullOrWhiteSpace(req.DefaultWarehouseCode)
                ? $"{req.OrganizationCode.Trim().ToUpperInvariant()}-MAIN"
                : req.DefaultWarehouseCode.Trim().ToUpperInvariant();

            dynamic? created;
            try
            {
                created = await _repo.CreateOrganizationWithAdminAsync(orgId, adminUserId, passwordHash, req, defaultWhCode, actor);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }

            var provisioningSteps = new Dictionary<string, string>
            {
                ["identity"] = "OK"
            };

            // Step 2: Issue License on PlatformService
            var platformUrl = _config["Services:PlatformServiceUrl"] ?? "http://localhost:5107";
            provisioningSteps["license"] = await TryPostInternalAsync(
                $"{platformUrl.TrimEnd('/')}/api/internal/licenses/issue",
                orgId,
                new
                {
                    organizationId = orgId,
                    organizationCode = req.OrganizationCode.Trim().ToUpperInvariant(),
                    planCode = string.IsNullOrWhiteSpace(req.PlanCode) ? "STARTER" : req.PlanCode.Trim().ToUpperInvariant(),
                    status = string.IsNullOrWhiteSpace(req.LicenseStatus) ? "ACTIVE" : req.LicenseStatus.Trim().ToUpperInvariant(),
                    billingCycle = string.IsNullOrWhiteSpace(req.BillingCycle) ? "YEARLY" : req.BillingCycle.Trim().ToUpperInvariant(),
                    durationDays = req.DurationDays <= 0 ? 365 : req.DurationDays,
                    notes = $"Cấp tự động khi khởi tạo doanh nghiệp bởi {actor}"
                });

            // Step 3: Provision default warehouse on InventoryService
            var invUrl = _config["Services:InventoryServiceUrl"] ?? "http://localhost:5165";
            provisioningSteps["inventory"] = await TryPostInternalAsync(
                $"{invUrl.TrimEnd('/')}/api/internal/organizations/provision",
                orgId,
                new
                {
                    organizationId = orgId,
                    organizationCode = req.OrganizationCode.Trim().ToUpperInvariant(),
                    organizationName = req.OrganizationName.Trim(),
                    warehouseCode = defaultWhCode,
                    addressLine = req.Headquarters,
                    phoneNumber = req.Hotline,
                    actor
                });

            // Step 4: Sync OrganizationDirectory on ProductService
            var prodUrl = _config["Services:ProductServiceUrl"] ?? "http://localhost:5102";
            provisioningSteps["catalog"] = await TryPostInternalAsync(
                $"{prodUrl.TrimEnd('/')}/api/internal/organizations/sync",
                orgId,
                new
                {
                    organizationId = orgId,
                    organizationCode = req.OrganizationCode.Trim().ToUpperInvariant(),
                    organizationName = req.OrganizationName.Trim(),
                    slug = req.Slug.Trim().ToLowerInvariant(),
                    primaryIndustryCode = req.PrimaryIndustryCode,
                    primaryColor = req.PrimaryColor,
                    hotline = req.Hotline,
                    headquarters = req.Headquarters,
                    isActive = true
                });

            return new
            {
                organization = created,
                storefrontSlugPath = $"/s/{req.Slug.Trim().ToLowerInvariant()}",
                storefrontSubdomain = $"{req.Slug.Trim().ToLowerInvariant()}.erp-elite.vn",
                adminCredentials = new
                {
                    username = req.AdminUsername.Trim(),
                    mustChangePassword = true
                },
                provisioningSteps
            };
        }

        public async Task<dynamic?> UpdateOrganizationStatusAsync(Guid orgId, UpdateOrganizationStatusRequest req)
        {
            try
            {
                return await _repo.UpdateOrganizationStatusAsync(orgId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<IReadOnlyList<dynamic>> GetDepartmentsAsync(Guid organizationId) =>
            _repo.GetDepartmentsAsync(organizationId);

        public async Task<dynamic?> UpsertDepartmentAsync(Guid organizationId, UpsertDepartmentRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.DepartmentCode) || string.IsNullOrWhiteSpace(req.DepartmentName))
                throw new BusinessException("Mã bộ phận và Tên bộ phận là bắt buộc.");
            try
            {
                return await _repo.UpsertDepartmentAsync(organizationId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<int> DeleteDepartmentAsync(Guid organizationId, Guid departmentId)
        {
            try
            {
                return await _repo.DeleteDepartmentAsync(organizationId, departmentId);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<IReadOnlyList<dynamic>> GetBranchesAsync(Guid organizationId) =>
            _repo.GetBranchesAsync(organizationId);

        public async Task<dynamic?> UpsertBranchAsync(Guid organizationId, UpsertBranchRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.BranchCode) || string.IsNullOrWhiteSpace(req.BranchName))
                throw new BusinessException("Mã chi nhánh và Tên chi nhánh là bắt buộc.");

            // Nếu tạo mới chi nhánh -> kiểm tra hạn mức MaxBranches từ PlatformService
            if (!req.BranchId.HasValue || req.BranchId.Value == Guid.Empty)
            {
                await EnforceQuotaOrThrowAsync(organizationId, "BRANCHES", 1);
            }

            try
            {
                return await _repo.UpsertBranchAsync(organizationId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<IReadOnlyList<dynamic>> GetTenantDomainsAsync(Guid organizationId) =>
            _repo.GetTenantDomainsAsync(organizationId);

        public async Task<dynamic?> UpsertTenantDomainAsync(Guid organizationId, UpsertTenantDomainRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Hostname) || !req.Hostname.Contains('.'))
                throw new BusinessException("Hostname tên miền không hợp lệ (VD: vangkimphat.vn).");
            try
            {
                return await _repo.UpsertTenantDomainAsync(organizationId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> AssignUserOrgUnitAsync(Guid organizationId, Guid userId, AssignUserOrgUnitRequest req)
        {
            try
            {
                return await _repo.AssignUserOrgUnitAsync(organizationId, userId, req);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task EnforceQuotaOrThrowAsync(Guid organizationId, string metricCode, int delta)
        {
            var platformUrl = _config["Services:PlatformServiceUrl"] ?? "http://localhost:5107";
            try
            {
                using var client = _httpFactory != null ? _httpFactory.CreateClient() : new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(3);
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, $"{platformUrl.TrimEnd('/')}/api/internal/quota/check");
                httpReq.Headers.TryAddWithoutValidation(InternalServiceKeyGuard.HeaderName, InternalServiceKeyGuard.ResolveExpectedKey(_config));
                httpReq.Content = JsonContent.Create(new { organizationId, metricCode, delta, commitIncrement = true });
                using var res = await client.SendAsync(httpReq);
                if (!res.IsSuccessStatusCode)
                {
                    var body = await res.Content.ReadAsStringAsync();
                    if ((int)res.StatusCode == 400 || (int)res.StatusCode == 403 || (int)res.StatusCode == 402)
                    {
                        throw new BusinessException($"Kiểm tra hạn mức gói License ({metricCode}) không đạt: {body}");
                    }
                    _logger?.LogWarning("PlatformService quota check trả về HTTP {Status}: {Body}", (int)res.StatusCode, body);
                }
            }
            catch (BusinessException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Không thể kết nối PlatformService để kiểm tra quota {Metric} cho Org={OrgId}.", metricCode, organizationId);
            }
        }

        private async Task<string> TryPostInternalAsync(string url, Guid orgId, object payload)
        {
            try
            {
                using var client = _httpFactory != null ? _httpFactory.CreateClient() : new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(5);
                using var httpReq = new HttpRequestMessage(HttpMethod.Post, url);
                httpReq.Headers.TryAddWithoutValidation("X-Organization-Id", orgId.ToString());
                httpReq.Headers.TryAddWithoutValidation(InternalServiceKeyGuard.HeaderName, InternalServiceKeyGuard.ResolveExpectedKey(_config));
                httpReq.Content = JsonContent.Create(payload);
                using var res = await client.SendAsync(httpReq);
                return res.IsSuccessStatusCode ? "OK" : $"WARN_HTTP_{(int)res.StatusCode}";
            }
            catch (Exception ex)
            {
                _logger?.LogWarning(ex, "Lỗi gọi bước Provisioning S2S tới {Url} cho Org={OrgId}", url, orgId);
                return "DEFERRED_RETRY";
            }
        }
    }
}
