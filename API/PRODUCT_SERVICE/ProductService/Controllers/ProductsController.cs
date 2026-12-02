using ERP.BuildingBlocks.Common;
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
            var isStaff = string.Equals(_tenant.AccountType, "STAFF", StringComparison.OrdinalIgnoreCase);
            query.OrganizationId = isStaff && _tenant.OrganizationId.HasValue
                ? _tenant.OrganizationId
                : query.OrganizationId ?? _tenant.OrganizationId;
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
            var isStaff = string.Equals(_tenant.AccountType, "STAFF", StringComparison.OrdinalIgnoreCase);
            query.OrganizationId = isStaff && _tenant.OrganizationId.HasValue
                ? _tenant.OrganizationId
                : query.OrganizationId ?? _tenant.OrganizationId;
            var paged = await _service.GetAllPagedAsync(query);
            RedactCostFieldsIfUnauthorized(paged.Items);
            return Ok(ApiResponse<PagedResult<dynamic>>.Ok(paged, "Lấy danh sách sản phẩm phân trang thành công."));
        }

        /// <summary>
        /// Chi tiết sản phẩm đầy đủ: Product + Variants (kèm giá hiện hành) + UnitConversions + Images + Attributes.
        /// </summary>
        [HttpGet("{productId:guid}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(Guid productId)
        {
            var detail = await _service.GetDetailByIdAsync(productId);
            return Ok(ApiResponse<object>.Ok(detail, "Lấy chi tiết sản phẩm thành công."));
        }

        /// <summary>
        /// Quét nhanh mã Barcode / SKU / VariantCode phục vụ POS & bán hàng.
        /// </summary>
        [HttpPost("sync-search")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> SyncMeilisearch(CancellationToken ct)
        {
            var paged = await _service.GetAllPagedAsync(new ProductFilterQuery { OrganizationId = _tenant.OrganizationId, Page = 1, PageSize = 200 });
            var res = await _meiliSync.SyncProductsAsync(paged.Items, ct);
            return Ok(ApiResponse<object>.Ok(res, "Đã thực thi đồng bộ chỉ mục tìm kiếm Meilisearch."));
        }

        [HttpGet("lookup")]
        [AllowAnonymous]
        public async Task<IActionResult> LookupByCode([FromQuery] string code)
        {
            var result = await _service.LookupByCodeAsync(code);
            return Ok(ApiResponse<object>.Ok(result, "Tra cứu sản phẩm theo mã thành công."));
        }

        [HttpPost]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> Create([FromBody] CreateProductRequest request)
        {
            if (_tenant.OrganizationId.HasValue && _tenant.OrganizationId.Value != Guid.Empty)
                request.OrganizationId = _tenant.OrganizationId.Value;
            var created = await _service.CreateAsync(request);
            return Ok(ApiResponse<object>.Ok(created, "Tạo sản phẩm thành công."));
        }

        [HttpPut("{productId:guid}")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> Update(Guid productId, [FromBody] UpdateProductRequest request)
        {
            await _service.UpdateAsync(productId, request);
            return Ok(ApiResponse<object>.Ok(new { productId }, "Cập nhật sản phẩm thành công."));
        }

        [HttpDelete("{productId:guid}")]
        [Authorize(Policy = "product.products.delete")]
        public async Task<IActionResult> Deactivate(Guid productId)
        {
            await _service.DeactivateAsync(productId);
            return Ok(ApiResponse<object>.Ok(new { productId, isActive = false }, "Đã ngừng kinh doanh sản phẩm."));
        }

        [HttpPost("{productId:guid}/variants")]
        [Authorize(Policy = "product.products.create")]
        public async Task<IActionResult> CreateVariant(Guid productId, [FromBody] CreateVariantRequest request)
        {
            var variantId = await _service.CreateVariantAsync(productId, request);
            return Ok(ApiResponse<object>.Ok(new { productId, variantId }, "Thêm biến thể sản phẩm thành công."));
        }

        [HttpPost("/api/variants/{variantId:guid}/price")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> SetVariantPrice(Guid variantId, [FromBody] SetVariantPriceRequest request)
        {
            var result = await _service.SetVariantPriceAsync(variantId, request.Price);
            return Ok(ApiResponse<object>.Ok(result, "Cập nhật giá biến thể thành công."));
        }

        [HttpGet("/api/variants/{variantId:guid}/price-history")]
        [Authorize(Policy = "product.products.view")]
        public async Task<IActionResult> GetVariantPriceHistory(Guid variantId)
        {
            var history = await _service.GetVariantPriceHistoryAsync(variantId);
            return Ok(ApiResponse<IEnumerable<dynamic>>.Ok(history, "Lấy lịch sử giá biến thể thành công."));
        }

        [HttpPost("{productId:guid}/unit-conversions")]
        [Authorize(Policy = "product.products.update")]
        public async Task<IActionResult> UpsertUnitConversion(Guid productId, [FromBody] UpsertUnitConversionRequest request)
        {
            var conversionId = await _service.UpsertUnitConversionAsync(productId, request);
            return Ok(ApiResponse<object>.Ok(new { productId, conversionId }, "Lưu quy đổi đơn vị tính thành công."));
        }

        /// <summary>
        /// Quy đổi số lượng giữa 2 đơn vị tính bất kỳ của sản phẩm bằng thuật toán BFS đa cấp 2 chiều.
        /// </summary>
        [HttpGet("{productId:guid}/convert-unit")]
        [AllowAnonymous]
        public async Task<IActionResult> ConvertUnit(
            Guid productId,
            [FromQuery] string fromUnitCode,
            [FromQuery] string toUnitCode,
            [FromQuery] decimal qty = 1m)
        {
            var result = await _service.ConvertUnitAsync(productId, fromUnitCode, toUnitCode, qty);
            return Ok(ApiResponse<UnitConversionResult>.Ok(result, "Quy đổi đơn vị tính thành công."));
        }
    }
}
