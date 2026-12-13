using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security.Authorization;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProductService.Models;
using ProductService.Services;

namespace ProductService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly ProductCatalogService _service;
        private readonly MeilisearchSyncService _meiliSync;
        private readonly TenantContext _tenant;
        private readonly CurrentUserContext _current;

        public ProductsController(
            ProductCatalogService service,
            MeilisearchSyncService meiliSync,
            TenantContext tenant,
            CurrentUserContext current)
        {
            _service = service;
            _meiliSync = meiliSync;
            _tenant = tenant;
            _current = current;
        }

        /// <summary>
        /// Field-Level Authorization (PERM-06): Ẩn hoàn toàn trường giá vốn (CostPrice/AvgCost/UnitCost)
        /// nếu caller không được cấp quyền 'product.products.view_cost'.
        /// </summary>
        private static readonly string[] SensitiveCostFields = { "CostPrice", "costPrice", "AvgCost", "avgCost", "UnitCost", "unitCost" };

        private IReadOnlyList<dynamic> RedactCostFieldsIfUnauthorized(IReadOnlyList<dynamic> items)
        {
            if (_current.IsAuthenticated && _current.HasPermission("product.products.view_cost"))
                return items;

            foreach (var item in items)
            {
                if (item is IDictionary<string, object> dict)
                {
                    foreach (var f in SensitiveCostFields) dict.Remove(f);
                }
            }
            return items;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] ProductFilterQuery query)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, query.OrganizationId, query.BranchCode, requireOrganization: false);
            query.OrganizationId = scope.OrganizationId == Guid.Empty ? query.OrganizationId : scope.OrganizationId;
            query.BranchCode = scope.BranchCode;
            // DEF-V9-001 Fail-Closed: Khách vãng lai / không có product.products.view luôn bị ép ForStorefront = true
            var canViewInternal = _current.IsAuthenticated && _current.HasPermission("product.products.view");
            query.ForStorefront = StorefrontVisibilityGuard.ShouldEnforceStorefrontFilter(
                _current.IsAuthenticated, canViewInternal, query.ForStorefront);

            var paged = await _service.GetAllPagedAsync(query);
            RedactCostFieldsIfUnauthorized(paged.Items);
            Response.Headers["X-Total-Count"] = paged.TotalCount.ToString();
            Response.Headers["X-Page"] = paged.Page.ToString();
            Response.Headers["X-Page-Size"] = paged.PageSize.ToString();
            Response.Headers["X-Total-Pages"] = paged.TotalPages.ToString();

            return Ok(ApiResponse<IReadOnlyList<dynamic>>.Ok(paged.Items, "Lấy danh sách sản phẩm thành công."));
        }

        [HttpGet("paged")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPaged([FromQuery] ProductFilterQuery query)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, query.OrganizationId, query.BranchCode, requireOrganization: false);
            query.OrganizationId = scope.OrganizationId == Guid.Empty ? query.OrganizationId : scope.OrganizationId;
            query.BranchCode = scope.BranchCode;
            // DEF-V9-001 Fail-Closed: Khách vãng lai / không có product.products.view luôn bị ép ForStorefront = true
            var canViewInternal = _current.IsAuthenticated && _current.HasPermission("product.products.view");
            query.ForStorefront = StorefrontVisibilityGuard.ShouldEnforceStorefrontFilter(
                _current.IsAuthenticated, canViewInternal, query.ForStorefront);

            var paged = await _service.GetAllPagedAsync(query);
            RedactCostFieldsIfUnauthorized(paged.Items);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách sản phẩm phân trang thành công."));
        }

        /// <summary>
        /// Chi tiết sản phẩm đầy đủ: kiểm soát phạm vi Tổ chức & Chi nhánh trước khi trả về.
        /// </summary>
        [HttpGet("{productId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(
            Guid productId,
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? branchCode = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, branchCode, requireOrganization: true);
            var detail = await _service.GetDetailByIdAsync(productId, scope.OrganizationId, scope.BranchCode);
            var productProp = detail.GetType().GetProperty("product")?.GetValue(detail);
            // DEF-V9-001 Fail-Closed: Chặn khách vãng lai truy cập trực tiếp sản phẩm DRAFT/HIDDEN/POS_ONLY/SUSPENDED/DISCONTINUED
            var canViewInternal = _current.IsAuthenticated && _current.HasPermission("product.products.view");
            if (!canViewInternal && !StorefrontVisibilityGuard.IsDynamicProductVisibleOnStorefront(productProp))
            {
                throw new NotFoundException($"Không tìm thấy sản phẩm {productId}.");
            }
            if (!_current.IsAuthenticated || !_current.HasPermission("product.products.view_cost"))
            {
                if (productProp is IDictionary<string, object> dict)
                {
                    foreach (var f in SensitiveCostFields) dict.Remove(f);
                }
            }
            return Ok(ApiResponse<object>.Ok(detail, "Lấy chi tiết sản phẩm thành công."));
        }

        [HttpGet("{productId:guid}/images")]
        [AllowAnonymous]
        public async Task<IActionResult> GetImages(Guid productId, [FromQuery] Guid? organizationId = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, null, requireOrganization: true);
            var images = await _service.GetProductImagesAsync(productId, scope.OrganizationId);
            return Ok(ApiResponse<List<ProductImageDto>>.Ok(images, "Lấy danh sách hình ảnh sản phẩm thành công."));
        }

        [HttpPost("{productId:guid}/images")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> AddImage(Guid productId, [FromBody] AddProductImageRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var created = await _service.AddProductImageAsync(productId, request, scope.OrganizationId);
            return Ok(ApiResponse<ProductImageDto>.Ok(created, "Thêm hình ảnh sản phẩm thành công."));
        }

        [HttpPut("{productId:guid}/images/reorder")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> ReorderImages(Guid productId, [FromBody] ReorderProductImagesRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var updated = await _service.ReorderProductImagesAsync(productId, request, scope.OrganizationId);
            return Ok(ApiResponse<List<ProductImageDto>>.Ok(updated, "Cập nhật thứ tự hình ảnh sản phẩm thành công."));
        }

        [HttpDelete("{productId:guid}/images/{imageId:guid}")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> DeleteImage(Guid productId, Guid imageId)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            await _service.DeleteProductImageAsync(productId, imageId, scope.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { productId, imageId }, "Đã xóa hình ảnh sản phẩm."));
        }

        /// <summary>
        /// Đọc cấu hình hiển thị Storefront theo Doanh nghiệp & Ngành hàng (dùng cho PDP & Trang quản trị Storefront).
        /// </summary>
        [HttpGet("storefront-config")]
        [AllowAnonymous]
        public async Task<IActionResult> GetStorefrontConfig(
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string industryCode = "IND-PC")
        {
            var effectiveOrg = _tenant.OrganizationId ?? organizationId ?? Guid.Empty;
            if (effectiveOrg == Guid.Empty)
                return Ok(ApiResponse<StorefrontDisplayConfigDto?>.Ok(null, "Sử dụng cấu hình hiển thị Storefront mặc định."));

            var cfg = await _service.GetStorefrontDisplayConfigAsync(effectiveOrg, industryCode);
            return Ok(ApiResponse<StorefrontDisplayConfigDto?>.Ok(cfg, "Lấy cấu hình hiển thị Storefront thành công."));
        }

        /// <summary>
        /// Lưu & xuất bản cấu hình hiển thị Storefront theo Doanh nghiệp & Ngành hàng.
        /// </summary>
        [HttpPut("storefront-config")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertStorefrontConfig([FromBody] UpsertStorefrontDisplayConfigRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, request.OrganizationId, null, requireOrganization: true, isOrgLevelMutation: true);
            var saved = await _service.UpsertStorefrontDisplayConfigAsync(scope.OrganizationId, request, _current.Username);
            return Ok(ApiResponse<StorefrontDisplayConfigDto>.Ok(saved, "Đã lưu cấu hình hiển thị Storefront."));
        }

        [HttpPost("sync-search")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> SyncMeilisearch(CancellationToken ct)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var paged = await _service.GetAllPagedAsync(new ProductFilterQuery { OrganizationId = scope.OrganizationId, Page = 1, PageSize = 200 });
            var res = await _meiliSync.SyncProductsAsync(paged.Items, ct);
            return Ok(ApiResponse<object>.Ok(res, "Đã thực thi đồng bộ chỉ mục tìm kiếm Meilisearch."));
        }

        /// <summary>
        /// Quét mã Barcode / SKU / ProductCode tất định cho POS theo phạm vi Tổ chức & Chi nhánh:
        /// - Ưu tiên mã chi nhánh trước mã dùng chung tổ chức.
        /// - Trả RESOLVED_VARIANT (1 đích duy nhất), REQUIRES_VARIANT_SELECTION (nhiều biến thể) hoặc lỗi ERR_AMBIGUOUS_CODE nếu xung đột.
        /// </summary>
        [HttpGet("lookup")]
        [AllowAnonymous]
        public async Task<IActionResult> LookupByCode(
            [FromQuery] string code,
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? branchCode = null,
            [FromQuery] DateTime? atUtc = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, branchCode, requireOrganization: true);
            var result = await _service.LookupByCodeAsync(code, scope.OrganizationId, scope.BranchCode, atUtc);
            return Ok(ApiResponse<CatalogLookupResult>.Ok(result, "Tra cứu sản phẩm theo mã thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, request.OrganizationId, null, requireOrganization: true, isOrgLevelMutation: true);
            request.OrganizationId = scope.OrganizationId;
            var created = await _service.CreateAsync(request);
            return Ok(ApiResponse<object>.Ok(created, "Tạo sản phẩm thành công."));
        }

        [HttpPut("{productId:guid}")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> Update(Guid productId, [FromBody] UpdateProductRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            await _service.UpdateAsync(productId, request, scope.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { productId }, "Cập nhật sản phẩm thành công."));
        }

        [HttpDelete("{productId:guid}")]
        [Authorize(Policy = "product.products.delete")]
        public async Task<IActionResult> Deactivate(Guid productId)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            await _service.DeactivateAsync(productId, scope.OrganizationId, _current.Username);
            return Ok(ApiResponse<object>.Ok(new { productId, isActive = false }, "Đã ngừng kinh doanh sản phẩm."));
        }

        [HttpPatch("{productId:guid}/lifecycle")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpdateLifecycle(Guid productId, [FromBody] UpdateProductLifecycleRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var updated = await _service.UpdateLifecycleStatusAsync(productId, scope.OrganizationId, request, _current.Username ?? "admin");
            return Ok(ApiResponse<object>.Ok(updated, "Cập nhật trạng thái vòng đời sản phẩm thành công."));
        }

        [HttpPost("{productId:guid}/variants")]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> CreateVariant(Guid productId, [FromBody] CreateVariantRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var variantId = await _service.CreateVariantAsync(productId, request, scope.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { productId, variantId }, "Thêm biến thể sản phẩm thành công."));
        }

        [HttpPost("/api/variants/{variantId:guid}/price")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> SetVariantPrice(Guid variantId, [FromBody] SetVariantPriceRequest request)
        {
            var isOrgMutation = string.IsNullOrWhiteSpace(request.BranchCode) && string.IsNullOrWhiteSpace(_tenant.BranchCode);
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, request.BranchCode, requireOrganization: true, isOrgLevelMutation: isOrgMutation);
            var targetBranch = string.IsNullOrWhiteSpace(request.BranchCode) ? scope.BranchCode : request.BranchCode.Trim().ToUpperInvariant();
            var result = await _service.SetVariantPriceAsync(
                variantId,
                request.Price,
                scope.OrganizationId,
                targetBranch,
                request.BuyPrice,
                request.OriginalPrice,
                _current.Username);
            return Ok(ApiResponse<object>.Ok(result, "Cập nhật giá biến thể thành công."));
        }

        [HttpGet("/api/variants/{variantId:guid}/price-history")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> GetVariantPriceHistory(Guid variantId, [FromQuery] string? branchCode = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, branchCode, requireOrganization: true);
            var history = await _service.GetVariantPriceHistoryAsync(variantId, scope.OrganizationId, scope.BranchCode);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(history, "Lấy lịch sử giá biến thể thành công."));
        }

        /// <summary>
        /// Cấu hình giá bán, giá thu mua (BuyPrice), trạng thái bán (IsSellable) và chế độ công thức riêng cho chi nhánh trên Variant dùng chung.
        /// </summary>
        [HttpPut("/api/variants/{variantId:guid}/branch-catalog")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertBranchVariantCatalog(Guid variantId, [FromBody] UpsertBranchVariantCatalogRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, request.BranchCode, requireOrganization: true, requireExplicitBranch: true);
            request.BranchCode = scope.BranchCode!;
            var saved = await _service.UpsertBranchVariantCatalogAsync(scope.OrganizationId, variantId, request, _current.Username);
            return Ok(ApiResponse<object>.Ok(saved, "Cập nhật cấu hình sản phẩm theo chi nhánh thành công."));
        }

        [HttpGet("{productId:guid}/branch-catalog")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> GetBranchCatalog(Guid productId, [FromQuery] string? branchCode = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, branchCode, requireOrganization: true);
            var data = await _service.GetBranchCatalogByProductAsync(scope.OrganizationId, productId, scope.BranchCode);
            return Ok(ApiResponse<List<dynamic>>.Ok(data, "Lấy cấu hình danh mục theo chi nhánh thành công."));
        }

        /// <summary>
        /// Danh sách mã bán hàng (ProductCode / SKU / Barcode) theo phạm vi và thời hạn hiệu lực.
        /// </summary>
        [HttpGet("codes")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> ListCatalogCodes(
            [FromQuery] string? branchCode = null,
            [FromQuery] Guid? productId = null,
            [FromQuery] string? codeValue = null,
            [FromQuery] bool includeRetired = true)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, branchCode, requireOrganization: true);
            var data = await _service.ListCatalogCodesAsync(scope.OrganizationId, scope.BranchCode, productId, codeValue, includeRetired);
            return Ok(ApiResponse<List<dynamic>>.Ok(data, "Lấy sổ quản lý mã bán hàng thành công."));
        }

        /// <summary>
        /// Cấp hoặc cấp lại mã bán hàng theo phạm vi Tổ chức hoặc Chi nhánh (yêu cầu confirmOverride khi trùng mã chung tổ chức).
        /// </summary>
        [HttpPost("codes")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> AssignCatalogCode([FromBody] AssignCatalogCodeRequest request)
        {
            var isBranchScope = string.Equals(request.ScopeType, "BRANCH", StringComparison.OrdinalIgnoreCase);
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant,
                _current,
                null,
                isBranchScope ? request.BranchCode : null,
                requireOrganization: true,
                isOrgLevelMutation: !isBranchScope,
                requireExplicitBranch: isBranchScope);

            if (isBranchScope)
                request.BranchCode = scope.BranchCode;
            else
                request.BranchCode = null;

            var assigned = await _service.AssignCatalogCodeAsync(scope.OrganizationId, request, _current.Username);
            return Ok(ApiResponse<object>.Ok(assigned, "Cấp mã bán hàng thành công."));
        }

        /// <summary>
        /// Kết thúc hiệu lực một mã bán hàng (retire) để chuẩn bị tái sử dụng cho sản phẩm/biến thể mới mà không làm hỏng chứng từ cũ.
        /// </summary>
        [HttpPost("codes/{codeAssignmentId:guid}/retire")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> RetireCatalogCode(
            Guid codeAssignmentId,
            [FromBody] RetireCatalogCodeRequest? request = null,
            [FromQuery] string? branchCode = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, branchCode, requireOrganization: true);
            var enforceBranch = string.Equals(_current.GetModuleScope("PRODUCT"), "BRANCH", StringComparison.OrdinalIgnoreCase)
                ? scope.BranchCode
                : null;
            var retired = await _service.RetireCatalogCodeAsync(
                codeAssignmentId,
                scope.OrganizationId,
                enforceBranch,
                request ?? new RetireCatalogCodeRequest(),
                _current.Username);
            return Ok(ApiResponse<object>.Ok(retired, "Đã kết thúc hiệu lực mã bán hàng."));
        }

        [HttpPost("{productId:guid}/unit-conversions")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertUnitConversion(Guid productId, [FromBody] UpsertUnitConversionRequest request)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var conversionId = await _service.UpsertUnitConversionAsync(productId, request, scope.OrganizationId);
            return Ok(ApiResponse<object>.Ok(new { productId, conversionId }, "Lưu quy đổi đơn vị tính thành công."));
        }

        /// <summary>
        /// Quy đổi số lượng giữa 2 đơn vị tính bất kỳ của sản phẩm bằng thuật toán BFS đa cấp 2 chiều (có kiểm soát phạm vi tổ chức).
        /// </summary>
        [HttpGet("{productId:guid}/convert-unit")]
        [AllowAnonymous]
        public async Task<IActionResult> ConvertUnit(
            Guid productId,
            [FromQuery] string fromUnitCode,
            [FromQuery] string toUnitCode,
            [FromQuery] decimal qty = 1m,
            [FromQuery] Guid? organizationId = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, null, requireOrganization: true);
            var result = await _service.ConvertUnitAsync(productId, fromUnitCode, toUnitCode, qty, scope.OrganizationId);
            return Ok(ApiResponse<UnitConversionResult>.Ok(result, "Quy đổi đơn vị tính thành công."));
        }

        [HttpGet("{productId:guid}/allowed-units")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllowedUnits(
            Guid productId,
            [FromQuery] Guid? organizationId = null,
            [FromQuery] string? branchCode = null)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, organizationId, branchCode, requireOrganization: true);
            var data = await _service.GetAllowedUnitsAsync(scope.OrganizationId, productId, scope.BranchCode);
            return Ok(ApiResponse<object>.Ok(data, "Lấy danh sách đơn vị tính hợp lệ thành công."));
        }

        [HttpPost("{productId:guid}/unit-prices")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertUnitPrice(Guid productId, [FromBody] UpsertProductUnitPriceRequest req)
        {
            var scope = CatalogScopeGuard.ResolveAndAuthorize(
                _tenant, _current, null, req.BranchCode, requireOrganization: true, isOrgLevelMutation: true);
            var rows = await _service.UpsertProductUnitPriceAsync(
                scope.OrganizationId, productId, req.ProductVariantId, req.UnitId, scope.BranchCode, req.SellingPrice, req.OriginalPrice);
            return Ok(ApiResponse<object>.Ok(rows, "Lưu giá bán theo đơn vị tính thành công."));
        }

        [HttpDelete("{productId:guid}/unit-conversions/{conversionId:guid}")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> DeleteUnitConversion(Guid productId, Guid conversionId)
        {
            CatalogScopeGuard.ResolveAndAuthorize(_tenant, _current, null, null, requireOrganization: true, isOrgLevelMutation: true);
            var affected = await _service.DeleteUnitConversionAsync(conversionId, productId);
            return Ok(ApiResponse<object>.Ok(new { affected }, "Đã xóa quy đổi đơn vị tính."));
        }
    }

    public class UpsertProductUnitPriceRequest
    {
        public Guid? ProductVariantId { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        public Guid UnitId { get; set; }

        [System.ComponentModel.DataAnnotations.StringLength(50)]
        public string? BranchCode { get; set; }

        [System.ComponentModel.DataAnnotations.Range(0, double.MaxValue, ErrorMessage = "Giá bán không được âm.")]
        public decimal SellingPrice { get; set; }

        [System.ComponentModel.DataAnnotations.Range(0, double.MaxValue, ErrorMessage = "Giá gốc không được âm.")]
        public decimal? OriginalPrice { get; set; }
    }
}
