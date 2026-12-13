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
        private readonly ILogger<ProductCatalogService>? _logger;

        public ProductCatalogService(ProductRepository repo, ILogger<ProductCatalogService>? logger = null)
        {
            _repo = repo;
            _logger = logger;
        }

        private static Exception MapSqlException(SqlException ex) =>
            SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;

        public async Task<PagedResult<dynamic>> GetAllPagedAsync(ProductFilterQuery query)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(query.Page, query.PageSize, 200);
            query.Page = validPage;
            query.PageSize = validPageSize;
            try
            {
                return await _repo.GetAllPagedAsync(query);
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<object> GetDetailByIdAsync(Guid productId, Guid? organizationId = null, string? branchCode = null)
        {
            try
            {
                var detail = await _repo.GetDetailByIdAsync(productId, organizationId, branchCode);
                if (detail == null)
                    throw new NotFoundException($"Không tìm thấy sản phẩm {productId}.");
                return detail;
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<CatalogLookupResult> LookupByCodeAsync(
            string code,
            Guid organizationId,
            string? branchCode = null,
            DateTime? atUtc = null)
        {
            if (string.IsNullOrWhiteSpace(code))
                throw new BusinessException("Mã Barcode/SKU/ProductCode tìm kiếm không được để trống.");
            if (organizationId == Guid.Empty)
                throw new BusinessException("Bắt buộc xác định OrganizationId khi tra cứu mã sản phẩm.");

            try
            {
                var (candidates, variants, conversions) = await _repo.LookupByCodeAsync(code, organizationId, branchCode, atUtc);
                return ResolveLookupCandidates(code.Trim().ToUpperInvariant(), branchCode, candidates, variants, conversions);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        /// <summary>
        /// Thuật toán tra cứu POS tất định (Unit-testable):
        /// 1. Ưu tiên mã chi nhánh (BRANCH) nếu có trước mã chung tổ chức (ORGANIZATION).
        /// 2. Báo lỗi xung đột (ERR_AMBIGUOUS_CODE) nếu mã trỏ đến >= 2 sản phẩm hoặc >= 2 biến thể khác nhau.
        /// 3. Nếu khớp Product có >= 2 biến thể đang hoạt động -> trả REQUIRES_VARIANT_SELECTION kèm danh sách biến thể.
        /// 4. Nếu khớp 1 biến thể duy nhất (hoặc Product chỉ có 1 biến thể) -> trả RESOLVED_VARIANT.
        /// </summary>
        public static CatalogLookupResult ResolveLookupCandidates(
            string code,
            string? branchCode,
            IReadOnlyList<CatalogLookupCandidate> candidates,
            IReadOnlyList<CatalogLookupVariantOption> productVariants,
            IReadOnlyList<UnitConversionEdge> unitConversions)
        {
            if (candidates == null || candidates.Count == 0)
                throw new NotFoundException($"Không tìm thấy sản phẩm hoặc biến thể đang hiệu lực với mã '{code}'.");

            var cleanBranch = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant();

            // 1. Ưu tiên tuyệt đối mã chi nhánh khi có bản ghi khớp ở chi nhánh hiện hành
            IReadOnlyList<CatalogLookupCandidate> effectiveCandidates = candidates;
            if (!string.IsNullOrWhiteSpace(cleanBranch))
            {
                var branchHits = candidates
                    .Where(c => string.Equals(c.MatchedScope, "BRANCH", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (branchHits.Count > 0)
                    effectiveCandidates = branchHits;
            }

            // 2. Phát hiện xung đột nhiều ProductId
            var distinctProducts = effectiveCandidates
                .Select(c => c.ProductId)
                .Distinct()
                .ToList();

            if (distinctProducts.Count > 1)
            {
                var conflictNames = string.Join(", ", effectiveCandidates
                    .GroupBy(c => c.ProductId)
                    .Select(g => $"{g.First().ProductCode} ({g.First().ProductName})"));
                throw new BusinessException(
                    $"Mã '{code}' đang bị xung đột giữa nhiều sản phẩm trong cùng phạm vi: {conflictNames}. Vui lòng kiểm tra cấu hình mã bán hàng.",
                    ErrorCodes.AmbiguousCode);
            }

            var primary = effectiveCandidates[0];

            // 3. Phát hiện xung đột nhiều VariantId trực tiếp
            var distinctVariantCandidates = effectiveCandidates
                .Where(c => c.VariantId.HasValue && c.VariantId.Value != Guid.Empty)
                .GroupBy(c => c.VariantId!.Value)
                .Select(g => g.First())
                .ToList();

            if (distinctVariantCandidates.Count > 1)
            {
                var conflictVars = string.Join(", ", distinctVariantCandidates.Select(v => $"{v.VariantCode} ({v.VariantName})"));
                throw new BusinessException(
                    $"Mã '{code}' đang bị xung đột giữa nhiều biến thể của sản phẩm '{primary.ProductName}': {conflictVars}.",
                    ErrorCodes.AmbiguousCode);
            }

            var variantList = productVariants?.ToList() ?? new List<CatalogLookupVariantOption>();
            var convList = unitConversions?.ToList() ?? new List<UnitConversionEdge>();

            // 4. Đích là 1 Variant cụ thể
            if (distinctVariantCandidates.Count == 1)
            {
                var hit = distinctVariantCandidates[0];
                return BuildResolvedVariantResult(code, cleanBranch, hit, variantList, convList);
            }

            // 5. Đích là Product -> kiểm tra số biến thể hoạt động
            if (variantList.Count == 0)
            {
                throw new BusinessException(
                    $"Sản phẩm '{primary.ProductName}' ({primary.ProductCode}) chưa có biến thể hoạt động để bán trên POS.");
            }

            if (variantList.Count == 1)
            {
                var sole = variantList[0];
                return new CatalogLookupResult
                {
                    ResolutionStatus = "RESOLVED_VARIANT",
                    RequiresVariantSelection = false,
                    MatchType = "PRODUCT",
                    MatchedScope = primary.MatchedScope,
                    MatchedCode = code,
                    OverridesOrgCode = primary.OverridesOrgCode,
                    OrganizationId = primary.OrganizationId,
                    BranchCode = cleanBranch ?? primary.BranchCode,
                    ProductId = primary.ProductId,
                    ProductCode = primary.ProductCode,
                    ProductName = primary.ProductName,
                    IndustryCode = primary.IndustryCode,
                    InventoryTrackingType = primary.InventoryTrackingType,
                    LifecycleStatus = primary.LifecycleStatus,
                    StorefrontVisibility = primary.StorefrontVisibility,
                    ReleaseAtUtc = primary.ReleaseAtUtc,
                    StatusReason = primary.StatusReason,
                    VariantId = sole.VariantId,
                    VariantCode = sole.VariantCode,
                    VariantName = sole.VariantName,
                    SkuCode = sole.SkuCode,
                    Barcode = sole.Barcode ?? primary.Barcode,
                    BaseUnitCode = primary.BaseUnitCode,
                    DefaultVatRate = primary.DefaultVatRate,
                    CurrentPrice = sole.CurrentPrice,
                    OriginalPrice = sole.OriginalPrice,
                    BuyPrice = sole.BuyPrice,
                    IsSellable = primary.ProductIsSellable && sole.IsSellable,
                    PricingMode = sole.PricingMode,
                    PricingFormulaId = sole.PricingFormulaId,
                    PriceScheduleItemCode = sole.PriceScheduleItemCode,
                    PricingParamsJson = sole.PricingParamsJson,
                    BranchWarehouseRef = sole.BranchWarehouseRef,
                    PriceScheduleId = sole.PriceScheduleId,
                    ScheduleSellPrice = sole.ScheduleSellPrice,
                    ScheduleBuyPrice = sole.ScheduleBuyPrice,
                    ScheduleUnitCode = sole.ScheduleUnitCode,
                    ScheduleGoldPurityPercent = sole.ScheduleGoldPurityPercent,
                    ScheduleBusinessDate = sole.ScheduleBusinessDate,
                    ScheduleEffectiveFromUtc = sole.ScheduleEffectiveFromUtc,
                    SchedulePriceSourceStatus = sole.SchedulePriceSourceStatus,
                    EffectiveFormulaCode = sole.EffectiveFormulaCode,
                    EffectiveFormulaName = sole.EffectiveFormulaName,
                    EffectiveCalculationMode = sole.EffectiveCalculationMode,
                    VisibleFieldsJson = sole.VisibleFieldsJson,
                    AllowManualPriceEdit = sole.AllowManualPriceEdit,
                    FormulaDefaultUnitCode = sole.FormulaDefaultUnitCode,
                    FormulaDefaultLaborFee = sole.FormulaDefaultLaborFee,
                    FormulaDefaultStoneFee = sole.FormulaDefaultStoneFee,
                    FormulaDefaultCraftFee = sole.FormulaDefaultCraftFee,
                    FormulaDefaultPrepFee = sole.FormulaDefaultPrepFee,
                    FormulaDefaultWastagePct = sole.FormulaDefaultWastagePct,
                    FormulaDefaultTaxRate = sole.FormulaDefaultTaxRate,
                    FormulaDefaultGoldPurityPercent = sole.FormulaDefaultGoldPurityPercent,
                    FormulaApplyPurityFactor = sole.FormulaApplyPurityFactor,
                    Variants = variantList,
                    UnitConversions = convList
                };
            }

            // >= 2 biến thể -> yêu cầu POS chọn biến thể cụ thể
            return new CatalogLookupResult
            {
                ResolutionStatus = "REQUIRES_VARIANT_SELECTION",
                RequiresVariantSelection = true,
                MatchType = "PRODUCT",
                MatchedScope = primary.MatchedScope,
                MatchedCode = code,
                OverridesOrgCode = primary.OverridesOrgCode,
                OrganizationId = primary.OrganizationId,
                BranchCode = cleanBranch ?? primary.BranchCode,
                ProductId = primary.ProductId,
                ProductCode = primary.ProductCode,
                ProductName = primary.ProductName,
                IndustryCode = primary.IndustryCode,
                InventoryTrackingType = primary.InventoryTrackingType,
                LifecycleStatus = primary.LifecycleStatus,
                StorefrontVisibility = primary.StorefrontVisibility,
                ReleaseAtUtc = primary.ReleaseAtUtc,
                StatusReason = primary.StatusReason,
                VariantId = null,
                VariantCode = null,
                VariantName = null,
                SkuCode = primary.SkuCode,
                Barcode = primary.Barcode,
                BaseUnitCode = primary.BaseUnitCode,
                DefaultVatRate = primary.DefaultVatRate,
                CurrentPrice = variantList.Min(v => v.CurrentPrice),
                OriginalPrice = variantList.Max(v => v.OriginalPrice),
                BuyPrice = variantList.Max(v => v.BuyPrice),
                IsSellable = primary.ProductIsSellable && variantList.Any(v => v.IsSellable),
                PricingMode = variantList[0].PricingMode,
                Variants = variantList,
                UnitConversions = convList
            };
        }

        private static CatalogLookupResult BuildResolvedVariantResult(
            string code,
            string? branchCode,
            CatalogLookupCandidate hit,
            List<CatalogLookupVariantOption> variantList,
            List<UnitConversionEdge> convList) => new()
        {
            ResolutionStatus = "RESOLVED_VARIANT",
            RequiresVariantSelection = false,
            MatchType = "VARIANT",
            MatchedScope = hit.MatchedScope,
            MatchedCode = code,
            OverridesOrgCode = hit.OverridesOrgCode,
            OrganizationId = hit.OrganizationId,
            BranchCode = branchCode ?? hit.BranchCode,
            ProductId = hit.ProductId,
            ProductCode = hit.ProductCode,
            ProductName = hit.ProductName,
            IndustryCode = hit.IndustryCode,
            InventoryTrackingType = hit.InventoryTrackingType,
            LifecycleStatus = hit.LifecycleStatus,
            StorefrontVisibility = hit.StorefrontVisibility,
            ReleaseAtUtc = hit.ReleaseAtUtc,
            StatusReason = hit.StatusReason,
            VariantId = hit.VariantId,
            VariantCode = hit.VariantCode,
            VariantName = hit.VariantName,
            SkuCode = hit.SkuCode,
            Barcode = hit.Barcode,
            BaseUnitCode = hit.BaseUnitCode,
            DefaultVatRate = hit.DefaultVatRate,
            CurrentPrice = hit.CurrentPrice,
            OriginalPrice = hit.OriginalPrice,
            BuyPrice = hit.BuyPrice,
            IsSellable = hit.ProductIsSellable && hit.IsSellable,
            PricingMode = hit.PricingMode,
            PricingFormulaId = hit.PricingFormulaId,
            PriceScheduleItemCode = hit.PriceScheduleItemCode,
            PricingParamsJson = hit.PricingParamsJson,
            BranchWarehouseRef = hit.BranchWarehouseRef,
            PriceScheduleId = hit.PriceScheduleId,
            ScheduleSellPrice = hit.ScheduleSellPrice,
            ScheduleBuyPrice = hit.ScheduleBuyPrice,
            ScheduleUnitCode = hit.ScheduleUnitCode,
            ScheduleGoldPurityPercent = hit.ScheduleGoldPurityPercent,
            ScheduleBusinessDate = hit.ScheduleBusinessDate,
            ScheduleEffectiveFromUtc = hit.ScheduleEffectiveFromUtc,
            SchedulePriceSourceStatus = hit.SchedulePriceSourceStatus,
            EffectiveFormulaCode = hit.EffectiveFormulaCode,
            EffectiveFormulaName = hit.EffectiveFormulaName,
            EffectiveCalculationMode = hit.EffectiveCalculationMode,
            VisibleFieldsJson = hit.VisibleFieldsJson,
            AllowManualPriceEdit = hit.AllowManualPriceEdit,
            FormulaDefaultUnitCode = hit.FormulaDefaultUnitCode,
            FormulaDefaultLaborFee = hit.FormulaDefaultLaborFee,
            FormulaDefaultStoneFee = hit.FormulaDefaultStoneFee,
            FormulaDefaultCraftFee = hit.FormulaDefaultCraftFee,
            FormulaDefaultPrepFee = hit.FormulaDefaultPrepFee,
            FormulaDefaultWastagePct = hit.FormulaDefaultWastagePct,
            FormulaDefaultTaxRate = hit.FormulaDefaultTaxRate,
            FormulaDefaultGoldPurityPercent = hit.FormulaDefaultGoldPurityPercent,
            FormulaApplyPurityFactor = hit.FormulaApplyPurityFactor,
            Variants = variantList,
            UnitConversions = convList
        };

        public async Task<dynamic> CreateAsync(CreateProductRequest request)
        {
            request.ProductCode = MasterDataValidator.ValidateOptionalCode(request.ProductCode, "Mã sản phẩm");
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

        public async Task UpdateAsync(Guid productId, UpdateProductRequest request, Guid? organizationId = null)
        {
            if (string.IsNullOrWhiteSpace(request.ProductName))
                throw new BusinessException("Tên sản phẩm không được để trống.");
            if (request.CategoryId == Guid.Empty)
                throw new BusinessException("Danh mục sản phẩm không hợp lệ.");
            MasterDataValidator.ValidateProductMetrics(request.WarrantyMonths, request.ReorderPoint);
            request.SpecificationsJson = ProductProfileValidator.ValidateAndNormalizeSpecificationsJson(request.SpecificationsJson);

            try
            {
                await _repo.UpdateAsync(productId, request, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task DeactivateAsync(Guid productId, Guid? organizationId = null, string? actor = null)
        {
            try
            {
                await _repo.DeactivateAsync(productId, organizationId, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<dynamic> UpdateLifecycleStatusAsync(Guid productId, Guid? organizationId, UpdateProductLifecycleRequest request, string? actor = null)
        {
            if (string.IsNullOrWhiteSpace(request.LifecycleStatus))
                throw new BusinessException("Trạng thái vòng đời sản phẩm (LifecycleStatus) không được để trống.");

            try
            {
                return await _repo.UpdateLifecycleStatusAsync(productId, organizationId, request, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<Guid> CreateVariantAsync(Guid productId, CreateVariantRequest request, Guid? organizationId = null)
        {
            if (string.IsNullOrWhiteSpace(request.VariantCode))
                throw new BusinessException("VariantCode không được để trống.");
            if (string.IsNullOrWhiteSpace(request.VariantName))
                throw new BusinessException("VariantName không được để trống.");
            if (request.Price.HasValue && request.Price.Value < 0)
                throw new BusinessException("Giá bán biến thể không được âm.");
            if (request.BuyPrice.HasValue && request.BuyPrice.Value < 0)
                throw new BusinessException("Giá thu mua biến thể không được âm.");

            try
            {
                return await _repo.CreateVariantAsync(Guid.NewGuid(), productId, request, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<dynamic> SetVariantPriceAsync(
            Guid variantId,
            decimal price,
            Guid? organizationId = null,
            string? branchCode = null,
            decimal? buyPrice = null,
            decimal? originalPrice = null,
            string? actor = null)
        {
            if (price < 0 || (buyPrice.HasValue && buyPrice.Value < 0) || (originalPrice.HasValue && originalPrice.Value < 0))
                throw new BusinessException("Giá bán và giá thu mua không được âm.");

            try
            {
                return await _repo.SetVariantPriceAsync(variantId, price, organizationId, branchCode, buyPrice, originalPrice, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<IEnumerable<dynamic>> GetVariantPriceHistoryAsync(
            Guid variantId,
            Guid? organizationId = null,
            string? branchCode = null)
        {
            try
            {
                return await _repo.GetVariantPriceHistoryAsync(variantId, organizationId, branchCode);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<Guid> UpsertUnitConversionAsync(Guid productId, UpsertUnitConversionRequest request, Guid? organizationId = null)
        {
            if (request.FromUnitId == Guid.Empty || request.ToUnitId == Guid.Empty)
                throw new BusinessException("FromUnitId và ToUnitId không hợp lệ.");
            if (request.FromUnitId == request.ToUnitId)
                throw new BusinessException("Đơn vị nguồn và đơn vị đích phải khác nhau.");
            if (request.MultiplyValue <= 0)
                throw new BusinessException("Hệ số quy đổi (MultiplyValue) phải lớn hơn 0.");

            try
            {
                return await _repo.UpsertUnitConversionAsync(productId, request, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        /// <summary>
        /// Thuật toán BFS quy đổi đơn vị tính đa cấp 2 chiều (VD: CARTON -> PACK -> CAN hoặc ngược lại CAN -> CARTON).
        /// </summary>
        public async Task<UnitConversionResult> ConvertUnitAsync(
            Guid productId,
            string fromUnitCode,
            string toUnitCode,
            decimal qty,
            Guid? organizationId = null)
        {
            if (string.IsNullOrWhiteSpace(fromUnitCode) || string.IsNullOrWhiteSpace(toUnitCode))
                throw new BusinessException("Cần truyền đầy đủ fromUnitCode và toUnitCode.");
            if (qty <= 0)
                throw new BusinessException("Số lượng quy đổi phải lớn hơn 0.", ErrorCodes.InvalidQuantity);

            List<UnitConversionEdge> edges;
            try
            {
                // Luôn xác thực quyền sở hữu productId theo OrganizationId kể cả khi from == to
                edges = await _repo.GetUnitConversionsAsync(productId, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }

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

                    decimal nextFactor;
                    try
                    {
                        nextFactor = factor * edgeFactor;
                    }
                    catch (OverflowException)
                    {
                        throw new BusinessException("Hệ số quy đổi đơn vị đa cấp vượt quá giới hạn tính toán.");
                    }
                    var nextPath = new List<string>(path) { next };

                    if (string.Equals(next, to, StringComparison.OrdinalIgnoreCase))
                    {
                        decimal outputQty;
                        try
                        {
                            outputQty = Math.Round(qty * nextFactor, 6, MidpointRounding.AwayFromZero);
                        }
                        catch (OverflowException)
                        {
                            throw new BusinessException("Số lượng sau quy đổi vượt quá giới hạn tính toán.");
                        }
                        var roundedFactor = Math.Round(nextFactor, 6, MidpointRounding.AwayFromZero);
                        return new UnitConversionResult
                        {
                            ProductId = productId,
                            FromUnitCode = from,
                            ToUnitCode = to,
                            InputQty = qty,
                            ConversionFactor = roundedFactor,
                            OutputQty = outputQty,
                            Path = nextPath
                        };
                    }

                    queue.Enqueue((next, nextFactor, nextPath));
                }
            }

            throw new BusinessException($"Không tìm thấy đường quy đổi đơn vị từ '{from}' sang '{to}' cho sản phẩm {productId}.");
        }

        public async Task<object> GetAllowedUnitsAsync(Guid organizationId, Guid productId, string? branchCode = null)
        {
            var (info, conversions, unitPrices) = await _repo.GetAllowedUnitsRawAsync(organizationId, productId, branchCode);
            if (info == null)
                throw new NotFoundException($"Không tìm thấy sản phẩm {productId}.");

            var dict = (IDictionary<string, object>)info;
            var baseUnitCode = dict.TryGetValue("BaseUnitCode", out var buc) && buc != null ? buc.ToString()!.Trim().ToUpperInvariant() : "PCS";
            var baseUnitName = dict.TryGetValue("BaseUnitName", out var bun) && bun != null ? bun.ToString()! : baseUnitCode;
            var baseDim = dict.TryGetValue("BaseUnitDimension", out var bdim) && bdim != null ? bdim.ToString()!.Trim().ToUpperInvariant() : "COUNT";
            var isFrac = dict.TryGetValue("IsFractionalAllowed", out var ifrac) && ifrac != null && Convert.ToBoolean(ifrac);

            // Xay do thi BFS tu moi DVT -> BaseUnitCode
            var graph = new Dictionary<string, List<(string Next, decimal FactorToNext, string Name, string Dim, bool Frac)>>(StringComparer.OrdinalIgnoreCase);
            void AddEdge(string u, string uName, string uDim, bool uFrac, string v, string vName, string vDim, bool vFrac, decimal mult)
            {
                if (mult <= 0) return;
                if (!graph.TryGetValue(u, out var lu)) { lu = new(); graph[u] = lu; }
                if (!graph.TryGetValue(v, out var lv)) { lv = new(); graph[v] = lv; }
                lu.Add((v, mult, vName, vDim, vFrac));
                lv.Add((u, 1m / mult, uName, uDim, uFrac));
            }

            foreach (var c in conversions)
            {
                var cd = (IDictionary<string, object>)c;
                var fCode = cd["FromUnitCode"]?.ToString()?.Trim().ToUpperInvariant() ?? "";
                var fName = cd["FromUnitName"]?.ToString() ?? fCode;
                var fDim = cd.TryGetValue("FromUnitDimension", out var fd) ? fd?.ToString() ?? "COUNT" : "COUNT";
                var tCode = cd["ToUnitCode"]?.ToString()?.Trim().ToUpperInvariant() ?? "";
                var tName = cd["ToUnitName"]?.ToString() ?? tCode;
                var tDim = cd.TryGetValue("ToUnitDimension", out var td) ? td?.ToString() ?? "COUNT" : "COUNT";
                var mult = Convert.ToDecimal(cd["MultiplyValue"]);
                AddEdge(fCode, fName, fDim, fDim != "COUNT", tCode, tName, tDim, tDim != "COUNT", mult);
            }

            // Tu dong bo sung quy doi chuan cung dai luong WEIGHT / GOLD_WEIGHT / VOLUME
            if (baseDim == "WEIGHT")
                AddEdge("KG", "Kilogram (kg)", "WEIGHT", true, "GRAM", "Gram (g)", "WEIGHT", true, 1000m);
            else if (baseDim == "VOLUME")
                AddEdge("LTR", "Lít (l)", "VOLUME", true, "ML", "Mililít (ml)", "VOLUME", true, 1000m);
            else if (baseDim == "GOLD_WEIGHT")
            {
                AddEdge("LUONG", "Lượng (37.5g)", "GOLD_WEIGHT", true, "CHI", "Chỉ (3.75g)", "GOLD_WEIGHT", true, 10m);
                AddEdge("CHI", "Chỉ (3.75g)", "GOLD_WEIGHT", true, "PHAN", "Phân (0.375g)", "GOLD_WEIGHT", true, 10m);
                AddEdge("PHAN", "Phân (0.375g)", "GOLD_WEIGHT", true, "LY", "Ly (0.0375g)", "GOLD_WEIGHT", true, 10m);
                AddEdge("CHI", "Chỉ (3.75g)", "GOLD_WEIGHT", true, "GRAM", "Gram (g)", "WEIGHT", true, 3.75m);
            }

            // BFS tu BaseUnitCode de tim tat ca DVT hop le va FactorToBase (1 Unit = FactorToBase * BaseUnit)
            var allowed = new List<object>
            {
                new { unitCode = baseUnitCode, unitName = baseUnitName, dimension = baseDim, factorToBase = 1m, isBaseUnit = true, isFractionalAllowed = isFrac }
            };
            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { baseUnitCode };
            var queue = new Queue<(string Code, decimal FactorFromBase)>();
            queue.Enqueue((baseUnitCode, 1m));

            while (queue.Count > 0)
            {
                var (curr, factorFromBase) = queue.Dequeue();
                if (!graph.TryGetValue(curr, out var neighbors)) continue;
                foreach (var (next, factorToNext, nextName, nextDim, nextFrac) in neighbors)
                {
                    if (!visited.Add(next)) continue;
                    // curr -> next co he so factorToNext (1 curr = factorToNext next)
                    // 1 base = factorFromBase curr = factorFromBase * factorToNext next
                    // => 1 next = 1 / (factorFromBase * factorToNext) base
                    var nextFactorFromBase = factorFromBase * factorToNext;
                    var factorToBase = Math.Round(1m / nextFactorFromBase, 6, MidpointRounding.AwayFromZero);
                    allowed.Add(new
                    {
                        unitCode = next,
                        unitName = nextName,
                        dimension = nextDim,
                        factorToBase,
                        isBaseUnit = false,
                        isFractionalAllowed = nextFrac
                    });
                    queue.Enqueue((next, nextFactorFromBase));
                }
            }

            return new
            {
                productId,
                baseUnitCode,
                baseUnitName,
                baseUnitDimension = baseDim,
                isFractionalAllowed = isFrac,
                allowedUnits = allowed,
                unitPrices
            };
        }

        public Task<List<dynamic>> UpsertProductUnitPriceAsync(
            Guid organizationId, Guid productId, Guid? productVariantId, Guid unitId, string? branchCode, decimal sellingPrice, decimal? originalPrice) =>
            _repo.UpsertProductUnitPriceAsync(organizationId, productId, productVariantId, unitId, branchCode, sellingPrice, originalPrice);

        public Task<int> DeleteUnitConversionAsync(Guid conversionId, Guid productId) =>
            _repo.DeleteUnitConversionAsync(conversionId, productId);

        public async Task<dynamic> UpsertBranchVariantCatalogAsync(
            Guid organizationId,
            Guid variantId,
            UpsertBranchVariantCatalogRequest request,
            string? actor)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ.");
            if (variantId == Guid.Empty)
                throw new BusinessException("VariantId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(request.BranchCode))
                throw new BusinessException("BranchCode không được để trống.");

            try
            {
                return await _repo.UpsertBranchVariantCatalogAsync(organizationId, variantId, request, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<List<dynamic>> GetBranchCatalogByProductAsync(
            Guid organizationId,
            Guid productId,
            string? branchCode = null)
        {
            try
            {
                return await _repo.GetBranchCatalogByProductAsync(organizationId, productId, branchCode);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<dynamic> AssignCatalogCodeAsync(
            Guid organizationId,
            AssignCatalogCodeRequest request,
            string? actor)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("OrganizationId không hợp lệ.");
            if (request.ProductId == Guid.Empty)
                throw new BusinessException("ProductId không hợp lệ.");
            if (string.IsNullOrWhiteSpace(request.CodeValue))
                throw new BusinessException("Mã bán hàng (CodeValue) không được để trống.");

            request.CodeValue = MasterDataValidator.ValidateCode(request.CodeValue, "Mã bán hàng");

            try
            {
                return await _repo.AssignCatalogCodeAsync(Guid.NewGuid(), organizationId, request, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<dynamic> RetireCatalogCodeAsync(
            Guid codeAssignmentId,
            Guid organizationId,
            string? branchCode,
            RetireCatalogCodeRequest request,
            string? actor)
        {
            if (codeAssignmentId == Guid.Empty)
                throw new BusinessException("CodeAssignmentId không hợp lệ.");

            try
            {
                return await _repo.RetireCatalogCodeAsync(codeAssignmentId, organizationId, branchCode, request, actor);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<List<dynamic>> ListCatalogCodesAsync(
            Guid organizationId,
            string? branchCode = null,
            Guid? productId = null,
            string? codeValue = null,
            bool includeRetired = true)
        {
            try
            {
                return await _repo.ListCatalogCodesAsync(organizationId, branchCode, productId, codeValue, includeRetired);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<List<ProductImageDto>> GetProductImagesAsync(Guid productId, Guid? organizationId = null)
        {
            try
            {
                return await _repo.GetProductImagesAsync(productId, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task<ProductImageDto> AddProductImageAsync(Guid productId, AddProductImageRequest request, Guid? organizationId = null)
        {
            if (productId == Guid.Empty)
                throw new BusinessException("ProductId không hợp lệ.");
            var safeUrl = ProductProfileValidator.ValidateSafeMediaUrl(request.ImageUrl, "URL hình ảnh sản phẩm");

            try
            {
                return await _repo.AddProductImageAsync(productId, safeUrl, request.DisplayOrder, request.SetAsPrimary, organizationId);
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

        public async Task<List<ProductImageDto>> ReorderProductImagesAsync(
            Guid productId,
            ReorderProductImagesRequest request,
            Guid? organizationId = null)
        {
            if (productId == Guid.Empty)
                throw new BusinessException("ProductId không hợp lệ.");
            if (request.OrderedImageIds == null || request.OrderedImageIds.Count == 0)
                throw new BusinessException("Danh sách thứ tự hình ảnh không được để trống.");

            try
            {
                return await _repo.ReorderProductImagesAsync(productId, request.OrderedImageIds, organizationId);
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
        }

        public async Task DeleteProductImageAsync(Guid productId, Guid imageId, Guid? organizationId = null)
        {
            if (productId == Guid.Empty || imageId == Guid.Empty)
                throw new BusinessException("ProductId hoặc ImageId không hợp lệ.");

            try
            {
                var deleted = await _repo.DeleteProductImageAsync(productId, imageId, organizationId);
                if (!deleted)
                    throw new NotFoundException($"Không tìm thấy hình ảnh {imageId} của sản phẩm {productId}.");
            }
            catch (SqlException ex)
            {
                throw MapSqlException(ex);
            }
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
                _logger?.LogWarning(ex, "StorefrontDisplayConfig DB object missing (SqlError={ErrorNumber}) for Org={OrgId} Industry={Industry}. Returning null fallback.", ex.Number, organizationId, normalizedIndustry);
                return null;
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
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
