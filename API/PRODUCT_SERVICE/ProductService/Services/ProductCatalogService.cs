using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using Microsoft.Data.SqlClient;
using ProductService.Models;
using ProductService.Repositories;

namespace ProductService.Services
{
    public class ProductCatalogService
    {
        private readonly ProductRepository _repo;

        public ProductCatalogService(ProductRepository repo)
        {
            _repo = repo;
        }

        private static Exception MapSqlException(SqlException ex) => ex.Number switch
        {
            50001 => new NotFoundException(ex.Message),
            50003 => new BusinessException(ex.Message, ErrorCodes.Conflict, ex),
            >= 50000 and <= 50099 => new BusinessException(ex.Message, ErrorCodes.ValidationError, ex),
            _ => ex
        };

        public Task<PagedResult<dynamic>> GetAllPagedAsync(ProductFilterQuery query) =>
            _repo.GetAllPagedAsync(query);

        public async Task<object> GetDetailByIdAsync(Guid productId)
        {
            var detail = await _repo.GetDetailByIdAsync(productId);
            if (detail == null)
                throw new NotFoundException($"Không tìm thấy sản phẩm {productId}.");
            return detail;
        }

        public async Task<dynamic> LookupByCodeAsync(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new BusinessException("Mã Barcode/SKU tìm kiếm không được để trống.");

            var result = await _repo.LookupByCodeAsync(code);
            if (result == null)
                throw new NotFoundException($"Không tìm thấy sản phẩm hoặc biến thể với mã '{code}'.");

            return result;
        }

        public async Task<dynamic> CreateAsync(CreateProductRequest request)
        {
            request.ProductCode = MasterDataValidator.ValidateCode(request.ProductCode, "Mã sản phẩm");
            if (string.IsNullOrWhiteSpace(request.ProductName))
                throw new BusinessException("Tên sản phẩm không được để trống.");
            if (request.CategoryId == Guid.Empty)
                throw new BusinessException("Danh mục sản phẩm không hợp lệ.");
            MasterDataValidator.ValidateProductMetrics(request.WarrantyMonths, request.ReorderPoint, request.DefaultPrice);
            request.SpecificationsJson = ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(request.SpecificationsJson);

            try
            {
                return await _repo.CreateAsync(Guid.NewGuid(), request);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task UpdateAsync(Guid productId, UpdateProductRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.ProductName))
                throw new BusinessException("Tên sản phẩm không được để trống.");
            if (request.CategoryId == Guid.Empty)
                throw new BusinessException("Danh mục sản phẩm không hợp lệ.");
            MasterDataValidator.ValidateProductMetrics(request.WarrantyMonths, request.ReorderPoint);
            request.SpecificationsJson = ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(request.SpecificationsJson);

            try
            {
                await _repo.UpdateAsync(productId, request);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task DeactivateAsync(Guid productId)
        {
            try
            {
                await _repo.DeactivateAsync(productId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<Guid> CreateVariantAsync(Guid productId, CreateVariantRequest request)
        {
            if (string.IsNullOrWhiteSpace(request.VariantCode))
                throw new BusinessException("VariantCode không được để trống.");
            if (string.IsNullOrWhiteSpace(request.VariantName))
                throw new BusinessException("VariantName không được để trống.");

            try
            {
                return await _repo.CreateVariantAsync(Guid.NewGuid(), productId, request);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<dynamic> SetVariantPriceAsync(Guid variantId, decimal price)
        {
            if (price < 0)
                throw new BusinessException("Giá bán không được âm.");

            try
            {
                return await _repo.SetVariantPriceAsync(variantId, price);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public Task<IEnumerable<dynamic>> GetVariantPriceHistoryAsync(Guid variantId) =>
            _repo.GetVariantPriceHistoryAsync(variantId);

        public async Task<Guid> UpsertUnitConversionAsync(Guid productId, UpsertUnitConversionRequest request)
        {
            if (request.FromUnitId == Guid.Empty || request.ToUnitId == Guid.Empty)
                throw new BusinessException("FromUnitId và ToUnitId không hợp lệ.");
            if (request.FromUnitId == request.ToUnitId)
                throw new BusinessException("Đơn vị nguồn và đơn vị đích phải khác nhau.");
            if (request.MultiplyValue <= 0)
                throw new BusinessException("Hệ số quy đổi (MultiplyValue) phải lớn hơn 0.");

            try
            {
                return await _repo.UpsertUnitConversionAsync(productId, request);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        /// <summary>
        /// Thuật toán BFS quy đổi đơn vị tính đa cấp 2 chiều (VD: CARTON -> PACK -> CAN hoặc ngược lại CAN -> CARTON).
        /// </summary>
        public async Task<UnitConversionResult> ConvertUnitAsync(Guid productId, string fromUnitCode, string toUnitCode, decimal qty)
        {
            if (string.IsNullOrWhiteSpace(fromUnitCode) || string.IsNullOrWhiteSpace(toUnitCode))
                throw new BusinessException("Cần truyền đầy đủ fromUnitCode và toUnitCode.");
            if (qty <= 0)
                throw new BusinessException("Số lượng quy đổi phải lớn hơn 0.", ErrorCodes.InvalidQuantity);

            var from = fromUnitCode.Trim().ToUpperInvariant();
            var to = toUnitCode.Trim().ToUpperInvariant();

            if (from == to)
            {
                return new UnitConversionResult
                {
                    ProductId = productId,
                    FromUnitCode = from,
                    ToUnitCode = to,
                    InputQty = qty,
                    ConversionFactor = 1m,
                    OutputQty = qty,
                    Path = new List<string> { from }
                };
            }

            var edges = await _repo.GetUnitConversionsAsync(productId);
            var graph = new Dictionary<string, List<(string Next, decimal Factor)>>(StringComparer.OrdinalIgnoreCase);

            foreach (var e in edges)
            {
                var u = e.FromUnitCode.Trim().ToUpperInvariant();
                var v = e.ToUnitCode.Trim().ToUpperInvariant();
                if (!graph.TryGetValue(u, out var listU)) { listU = new(); graph[u] = listU; }
                if (!graph.TryGetValue(v, out var listV)) { listV = new(); graph[v] = listV; }

                listU.Add((v, e.MultiplyValue));
                if (e.MultiplyValue != 0)
                    listV.Add((u, 1m / e.MultiplyValue));
            }

            var queue = new Queue<(string Unit, decimal Factor, List<string> Path)>();
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { from };
            queue.Enqueue((from, 1m, new List<string> { from }));

            while (queue.Count > 0)
            {
                var (curr, factor, path) = queue.Dequeue();
                if (!graph.TryGetValue(curr, out var neighbors)) continue;

                foreach (var (next, edgeFactor) in neighbors)
                {
                    if (!visited.Add(next)) continue;

                    var nextFactor = factor * edgeFactor;
                    var nextPath = new List<string>(path) { next };

                    if (string.Equals(next, to, StringComparison.OrdinalIgnoreCase))
                    {
                        var roundedFactor = Math.Round(nextFactor, 6, MidpointRounding.AwayFromZero);
                        return new UnitConversionResult
                        {
                            ProductId = productId,
                            FromUnitCode = from,
                            ToUnitCode = to,
                            InputQty = qty,
                            ConversionFactor = roundedFactor,
                            OutputQty = Math.Round(qty * nextFactor, 6, MidpointRounding.AwayFromZero),
                            Path = nextPath
                        };
                    }

                    queue.Enqueue((next, nextFactor, nextPath));
                }
            }

            throw new BusinessException($"Không tìm thấy đường quy đổi đơn vị từ '{from}' sang '{to}' cho sản phẩm {productId}.");
        }

        public Task<List<ProductImageDto>> GetProductImagesAsync(Guid productId) =>
            _repo.GetProductImagesAsync(productId);

        public async Task<ProductImageDto> AddProductImageAsync(Guid productId, AddProductImageRequest request)
        {
            if (productId == Guid.Empty)
                throw new BusinessException("ProductId không hợp lệ.");
            var safeUrl = ProductProfileValidator.ValidateSafeMediaUrl(request.ImageUrl, "URL hình ảnh sản phẩm");

            try
            {
                return await _repo.AddProductImageAsync(productId, safeUrl, request.DisplayOrder, request.SetAsPrimary);
            }
            catch (KeyNotFoundException ex)
            {
                throw new NotFoundException(ex.Message);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<List<ProductImageDto>> ReorderProductImagesAsync(Guid productId, ReorderProductImagesRequest request)
        {
            if (productId == Guid.Empty)
                throw new BusinessException("ProductId không hợp lệ.");
            if (request.OrderedImageIds == null || request.OrderedImageIds.Count == 0)
                throw new BusinessException("Danh sách thứ tự hình ảnh không được để trống.");

            try
            {
                return await _repo.ReorderProductImagesAsync(productId, request.OrderedImageIds);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task DeleteProductImageAsync(Guid productId, Guid imageId)
        {
            if (productId == Guid.Empty || imageId == Guid.Empty)
                throw new BusinessException("ProductId hoặc ImageId không hợp lệ.");

            var deleted = await _repo.DeleteProductImageAsync(productId, imageId);
            if (!deleted)
                throw new NotFoundException($"Không tìm thấy hình ảnh {imageId} của sản phẩm {productId}.");
        }

        public async Task<StorefrontDisplayConfigDto?> GetStorefrontDisplayConfigAsync(Guid organizationId, string industryCode)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ.");
            var normalizedIndustry = MasterDataValidator.ValidateCode(industryCode, "Mã ngành hàng");
            try
            {
                return await _repo.GetStorefrontDisplayConfigAsync(organizationId, normalizedIndustry);
            }
            catch (SqlException ex) when (ex.Number == 2812 || ex.Number == 208)
            {
                // Migration chưa chạy trên DB runtime -> trả null an toàn để Storefront dùng cấu hình mặc định
                return null;
            }
        }

        public async Task<StorefrontDisplayConfigDto> UpsertStorefrontDisplayConfigAsync(
            Guid organizationId,
            UpsertStorefrontDisplayConfigRequest request,
            string? actorUsername)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ.");
            var normalizedIndustry = MasterDataValidator.ValidateCode(request.IndustryCode, "Mã ngành hàng");
            var cleanJson = ProductProfileValidator.ValidateStorefrontConfigJson(request.ConfigJson, out var presetCode);

            try
            {
                var saved = await _repo.UpsertStorefrontDisplayConfigAsync(
                    organizationId,
                    normalizedIndustry,
                    presetCode,
                    cleanJson,
                    actorUsername);

                if (saved == null)
                {
                    throw new BusinessException(
                        "Không thể lưu cấu hình hiển thị Storefront.",
                        ErrorCodes.ValidationError);
                }

                return saved;
            }
            catch (SqlException ex) when (ex.Number == 2812 || ex.Number == 208)
            {
                throw new BusinessException(
                    "Stored Procedure/Bảng cat.StorefrontDisplayConfigs chưa được khởi tạo trong Shop_CatalogDb. Vui lòng chạy migration docs/database/migrations/20261202_ProductModuleUpgrade_Idempotent.sql.",
                    ErrorCodes.ValidationError,
                    ex);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }
    }
}
