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
    }
}
