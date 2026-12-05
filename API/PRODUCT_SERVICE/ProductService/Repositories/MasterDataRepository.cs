using System.Data;
using Dapper;
using ProductService.Data;
using ProductService.Models;

namespace ProductService.Repositories
{
    public class MasterDataRepository
    {
        private readonly CatalogDbContext _db;

        public MasterDataRepository(CatalogDbContext db)
        {
            _db = db;
        }

        public async Task<List<CategoryDto>> GetCategoriesAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<CategoryDto>(
                "cat.usp_Category_GetAll",
                new
                {
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim(),
                    IncludeInactive = includeInactive
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<(Guid CategoryId, string CategoryCode)> CreateCategoryAsync(Guid categoryId, CreateCategoryRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Category_Create",
                new
                {
                    CategoryId = categoryId,
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(request.IndustryCode) ? null : request.IndustryCode.Trim(),
                    CategoryCode = string.IsNullOrWhiteSpace(request.CategoryCode) ? null : request.CategoryCode.Trim(),
                    request.CategoryName,
                    request.ParentCategoryId,
                    request.DisplayOrder,
                    request.AttributeSchemaJson,
                    request.DefaultVatRate,
                    request.ShowOnBackoffice,
                    request.ShowOnStorefront,
                    request.IsActive,
                    request.DefaultPricingFormulaId,
                    DefaultPriceScheduleItemCode = string.IsNullOrWhiteSpace(request.DefaultPriceScheduleItemCode) ? null : request.DefaultPriceScheduleItemCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);
            return ((Guid)row.CategoryId, (string)(row.CategoryCode ?? request.CategoryCode ?? string.Empty));
        }

        public async Task UpdateCategoryAsync(Guid categoryId, UpdateCategoryRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_Category_Update",
                new
                {
                    CategoryId = categoryId,
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(request.IndustryCode) ? null : request.IndustryCode.Trim(),
                    request.CategoryName,
                    request.ParentCategoryId,
                    request.DisplayOrder,
                    request.AttributeSchemaJson,
                    request.DefaultVatRate,
                    request.ShowOnBackoffice,
                    request.ShowOnStorefront,
                    request.IsActive,
                    request.DefaultPricingFormulaId,
                    DefaultPriceScheduleItemCode = string.IsNullOrWhiteSpace(request.DefaultPriceScheduleItemCode) ? null : request.DefaultPriceScheduleItemCode.Trim().ToUpperInvariant()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> MergeCategoriesAsync(Guid? organizationId, MergeCategoryRequest request)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Category_Merge",
                new
                {
                    OrganizationId = organizationId,
                    request.SourceCategoryId,
                    request.TargetCategoryId,
                    request.DeactivateSource
                },
                commandType: CommandType.StoredProcedure);
            return (int)row.MovedProductCount;
        }

        public async Task<List<PriceScheduleDto>> GetPriceSchedulesAsync(
            Guid? organizationId,
            string? industryCode,
            DateTime? atUtc,
            bool includeHistory,
            string? branchCode = null)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<PriceScheduleDto>(
                "cat.usp_PriceSchedule_GetActive",
                new
                {
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim(),
                    AtUtc = atUtc,
                    IncludeHistory = includeHistory
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<(Guid PriceScheduleId, string ItemCode)> UpsertPriceScheduleAsync(Guid scheduleId, Guid organizationId, UpsertPriceScheduleRequest request, string? createdBy)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "cat.usp_PriceSchedule_Upsert",
                new
                {
                    PriceScheduleId = scheduleId,
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? null : request.BranchCode.Trim().ToUpperInvariant(),
                    request.IndustryCode,
                    ItemCode = string.IsNullOrWhiteSpace(request.ItemCode) ? null : request.ItemCode.Trim(),
                    request.ItemName,
                    request.UnitCode,
                    request.BuyPrice,
                    request.SellPrice,
                    request.GoldPurityPercent,
                    request.PricingMode,
                    request.EffectiveFromUtc,
                    request.EffectiveToUtc,
                    request.Note,
                    CreatedBy = createdBy,
                    request.IsPublishedToBoard,
                    request.DisplayOrder,
                    request.BoardGroupName
                },
                commandType: CommandType.StoredProcedure);
            return ((Guid)row.PriceScheduleId, (string)(row.ItemCode ?? request.ItemCode ?? string.Empty));
        }

        public async Task<(List<DailyPriceBoardItemDto> Items, PriceBoardOrgInfoDto? Org)> GetEffectivePriceBoardAsync(
            Guid? organizationId,
            string? orgCode,
            string? branchCode,
            string? industryCode,
            DateTime? businessDate,
            bool publishedOnly,
            bool changedTodayOnly)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_PriceSchedule_GetEffectiveBoard",
                new
                {
                    OrganizationId = organizationId,
                    OrgCode = string.IsNullOrWhiteSpace(orgCode) ? null : orgCode.Trim(),
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim().ToUpperInvariant(),
                    BusinessDate = businessDate?.Date,
                    PublishedOnly = publishedOnly,
                    ChangedTodayOnly = changedTodayOnly
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<DailyPriceBoardItemDto>()).ToList();
            var org = multi.IsConsumed ? null : await multi.ReadFirstOrDefaultAsync<PriceBoardOrgInfoDto>();
            return (items, org);
        }

        public async Task<dynamic> BulkPublishPriceSchedulesAsync(Guid organizationId, BulkPublishPriceScheduleRequest request, string actor)
        {
            var dt = new DataTable();
            dt.Columns.Add("ItemCode", typeof(string));
            dt.Columns.Add("ItemName", typeof(string));
            dt.Columns.Add("UnitCode", typeof(string));
            dt.Columns.Add("BuyPrice", typeof(decimal));
            dt.Columns.Add("SellPrice", typeof(decimal));
            dt.Columns.Add("GoldPurityPercent", typeof(decimal));
            dt.Columns.Add("PricingMode", typeof(string));
            dt.Columns.Add("IsPublishedToBoard", typeof(bool));
            dt.Columns.Add("DisplayOrder", typeof(int));
            dt.Columns.Add("BoardGroupName", typeof(string));
            dt.Columns.Add("Note", typeof(string));

            foreach (var it in request.Items)
            {
                dt.Rows.Add(
                    it.ItemCode.Trim().ToUpperInvariant(),
                    it.ItemName.Trim(),
                    string.IsNullOrWhiteSpace(it.UnitCode) ? "KG" : it.UnitCode.Trim().ToUpperInvariant(),
                    it.BuyPrice,
                    it.SellPrice,
                    it.GoldPurityPercent.HasValue ? it.GoldPurityPercent.Value : DBNull.Value,
                    string.IsNullOrWhiteSpace(it.PricingMode) ? "DAILY_MARKET" : it.PricingMode.Trim().ToUpperInvariant(),
                    it.IsPublishedToBoard,
                    it.DisplayOrder,
                    string.IsNullOrWhiteSpace(it.BoardGroupName) ? DBNull.Value : it.BoardGroupName.Trim(),
                    string.IsNullOrWhiteSpace(it.Note) ? DBNull.Value : it.Note.Trim());
            }

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId, DbType.Guid);
            p.Add("@BranchCode", string.IsNullOrWhiteSpace(request.BranchCode) ? null : request.BranchCode.Trim().ToUpperInvariant(), DbType.String);
            p.Add("@IndustryCode", request.IndustryCode.Trim().ToUpperInvariant(), DbType.String);
            p.Add("@EffectiveFromUtc", request.EffectiveFromUtc, DbType.DateTime2);
            p.Add("@Actor", string.IsNullOrWhiteSpace(actor) ? "admin" : actor.Trim(), DbType.String);
            p.Add("@Items", dt.AsTableValuedParameter("cat.tt_BulkPriceScheduleItem"));

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_PriceSchedule_BulkPublish",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task DeactivatePriceScheduleAsync(Guid scheduleId, Guid? organizationId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_PriceSchedule_Deactivate",
                new { PriceScheduleId = scheduleId, OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<PricingFormulaDto>> GetPricingFormulasAsync(Guid? organizationId, string? industryCode, bool includeInactive)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<PricingFormulaDto>(
                "cat.usp_PricingFormula_GetAll",
                new
                {
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim(),
                    IncludeInactive = includeInactive
                },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<(Guid FormulaId, string FormulaCode)> UpsertPricingFormulaAsync(Guid formulaId, Guid organizationId, UpsertPricingFormulaRequest request)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "cat.usp_PricingFormula_Upsert",
                new
                {
                    FormulaId = formulaId,
                    OrganizationId = organizationId,
                    request.IndustryCode,
                    FormulaCode = string.IsNullOrWhiteSpace(request.FormulaCode) ? null : request.FormulaCode.Trim(),
                    request.FormulaName,
                    request.FormulaType,
                    request.ExpressionText,
                    request.DefaultUnitCode,
                    request.DefaultLaborFee,
                    request.DefaultStoneFee,
                    request.DefaultCraftFee,
                    request.DefaultPrepFee,
                    request.DefaultWastagePct,
                    request.DefaultTaxRate,
                    request.IsActive,
                    request.CalculationMode,
                    request.FormulaGroupName,
                    DefaultScheduleItemCode = string.IsNullOrWhiteSpace(request.DefaultScheduleItemCode) ? null : request.DefaultScheduleItemCode.Trim().ToUpperInvariant(),
                    request.DefaultGoldPurityPercent,
                    request.ApplyPurityFactor,
                    request.VisibleFieldsJson,
                    request.AllowManualPriceEdit
                },
                commandType: CommandType.StoredProcedure);
            return ((Guid)row.FormulaId, (string)(row.FormulaCode ?? request.FormulaCode ?? string.Empty));
        }

        public async Task<int> BindFormulaCategoriesAsync(Guid organizationId, Guid formulaId, BindFormulaCategoriesRequest request)
        {
            var dt = new DataTable();
            dt.Columns.Add("Id", typeof(Guid));
            foreach (var cid in (request.CategoryIds ?? new List<Guid>()).Where(id => id != Guid.Empty).Distinct())
                dt.Rows.Add(cid);

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId, DbType.Guid);
            p.Add("@FormulaId", formulaId, DbType.Guid);
            p.Add("@DefaultScheduleItemCode", string.IsNullOrWhiteSpace(request.DefaultScheduleItemCode) ? null : request.DefaultScheduleItemCode.Trim().ToUpperInvariant(), DbType.String);
            p.Add("@ApplyScheduleCode", request.ApplyScheduleCode, DbType.Boolean);
            p.Add("@CategoryIds", dt.AsTableValuedParameter("cat.tt_GuidIdList"));

            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "cat.usp_PricingFormula_BindCategories",
                p,
                commandType: CommandType.StoredProcedure);
            return (int)row.BoundCategoryCount;
        }

        public async Task<IEnumerable<dynamic>> GetBrandsAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "cat.usp_Brand_GetAll",
                new
                {
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim(),
                    IncludeInactive = includeInactive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Guid> CreateBrandAsync(Guid brandId, CreateBrandRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_Brand_Create",
                new
                {
                    BrandId = brandId,
                    request.BrandCode,
                    request.BrandName,
                    OrganizationId = organizationId
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetUnitsAsync(Guid? organizationId = null, string? industryCode = null, bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "cat.usp_Unit_GetAll",
                new
                {
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(industryCode) ? null : industryCode.Trim(),
                    IncludeInactive = includeInactive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Guid> CreateUnitAsync(Guid unitId, CreateUnitRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_Unit_Create",
                new
                {
                    UnitId = unitId,
                    request.UnitCode,
                    request.UnitName
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpsertVariantCostSnapshotAsync(Guid organizationId, VariantCostSnapshotItem item)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_VariantCostSnapshot_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    item.ProductVariantId,
                    WarehouseRef = string.IsNullOrWhiteSpace(item.WarehouseRef) ? "ALL" : item.WarehouseRef.Trim(),
                    item.AvgCost,
                    item.LatestReceiptCost,
                    item.NextFifoCost
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetPricingMatrixPagedAsync(
            Guid organizationId,
            string? branchCode,
            string? search,
            Guid? categoryId,
            string marginStatus,
            decimal lowMarginThreshold,
            int page,
            int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_PricingMatrix_GetPaged",
                new
                {
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(branchCode) ? null : branchCode.Trim().ToUpperInvariant(),
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    CategoryId = categoryId,
                    MarginStatus = string.IsNullOrWhiteSpace(marginStatus) ? "ALL" : marginStatus.Trim().ToUpperInvariant(),
                    LowMarginThreshold = lowMarginThreshold,
                    Page = page,
                    PageSize = pageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var summary = await multi.ReadFirstOrDefaultAsync<dynamic>();
            int totalCount = summary != null ? (int)(summary.FilteredCount ?? items.Count) : items.Count;
            return new
            {
                items,
                page = page < 1 ? 1 : page,
                pageSize = pageSize is < 1 or > 200 ? 20 : pageSize,
                totalCount,
                summary
            };
        }

        public async Task<int> BulkUpdatePricingAsync(Guid organizationId, BulkPriceUpdateRequest request, string changedBy)
        {
            var dt = new DataTable();
            dt.Columns.Add("ProductVariantId", typeof(Guid));
            dt.Columns.Add("NewSellingPrice", typeof(decimal));
            dt.Columns.Add("MinSellingPrice", typeof(decimal));
            dt.Columns.Add("TargetMarginPercent", typeof(decimal));
            dt.Columns.Add("AutoPriceMode", typeof(string));
            dt.Columns.Add("CostSnapshot", typeof(decimal));

            foreach (var it in request.Items)
            {
                dt.Rows.Add(
                    it.ProductVariantId,
                    it.NewSellingPrice,
                    it.MinSellingPrice.HasValue ? it.MinSellingPrice.Value : DBNull.Value,
                    it.TargetMarginPercent.HasValue ? it.TargetMarginPercent.Value : DBNull.Value,
                    string.IsNullOrWhiteSpace(it.AutoPriceMode) ? DBNull.Value : it.AutoPriceMode.Trim().ToUpperInvariant(),
                    it.CostSnapshot.HasValue ? it.CostSnapshot.Value : DBNull.Value);
            }

            var p = new DynamicParameters();
            p.Add("@OrganizationId", organizationId, DbType.Guid);
            p.Add("@BranchCode", string.IsNullOrWhiteSpace(request.BranchCode) ? null : request.BranchCode.Trim().ToUpperInvariant(), DbType.String);
            p.Add("@ChangeReason", string.IsNullOrWhiteSpace(request.ChangeReason) ? "Cập nhật giá hàng loạt" : request.ChangeReason.Trim(), DbType.String);
            p.Add("@ChangedBy", changedBy, DbType.String);
            p.Add("@Items", dt.AsTableValuedParameter("cat.tt_BulkPriceUpdate"));

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<int>(
                "cat.usp_Pricing_BulkUpdate",
                p,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<dynamic>> GetPriceListsAsync(Guid organizationId, bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "cat.usp_PriceList_GetAll",
                new { OrganizationId = organizationId, IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<Guid> UpsertPriceListAsync(Guid organizationId, UpsertPriceListRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_PriceList_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    request.PriceListId,
                    request.PriceListCode,
                    request.PriceListName,
                    request.ChannelScope,
                    request.CustomerGroupCode,
                    request.BranchCode,
                    request.Priority,
                    request.EffectiveFromUtc,
                    request.EffectiveToUtc,
                    request.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> ResolveEffectivePriceAsync(Guid organizationId, ResolvePriceRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "cat.usp_PriceList_ResolveEffectivePrice",
                new
                {
                    OrganizationId = organizationId,
                    request.VariantId,
                    request.BranchCode,
                    request.Channel,
                    request.CustomerGroupCode,
                    request.AtUtc
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
