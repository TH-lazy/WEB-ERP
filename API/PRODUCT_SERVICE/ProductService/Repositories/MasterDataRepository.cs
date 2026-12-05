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

        public async Task<Guid> CreateCategoryAsync(Guid categoryId, CreateCategoryRequest request, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_Category_Create",
                new
                {
                    CategoryId = categoryId,
                    OrganizationId = organizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(request.IndustryCode) ? null : request.IndustryCode.Trim(),
                    request.CategoryCode,
                    request.CategoryName,
                    request.ParentCategoryId,
                    request.DisplayOrder,
                    request.AttributeSchemaJson,
                    request.DefaultVatRate,
                    request.ShowOnBackoffice,
                    request.ShowOnStorefront,
                    request.IsActive
                },
                commandType: CommandType.StoredProcedure);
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
                    request.IsActive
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

        public async Task<Guid> UpsertPriceScheduleAsync(Guid scheduleId, Guid organizationId, UpsertPriceScheduleRequest request, string? createdBy)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_PriceSchedule_Upsert",
                new
                {
                    PriceScheduleId = scheduleId,
                    OrganizationId = organizationId,
                    BranchCode = string.IsNullOrWhiteSpace(request.BranchCode) ? null : request.BranchCode.Trim().ToUpperInvariant(),
                    request.IndustryCode,
                    request.ItemCode,
                    request.ItemName,
                    request.UnitCode,
                    request.BuyPrice,
                    request.SellPrice,
                    request.GoldPurityPercent,
                    request.PricingMode,
                    request.EffectiveFromUtc,
                    request.EffectiveToUtc,
                    request.Note,
                    CreatedBy = createdBy
                },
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

        public async Task<Guid> UpsertPricingFormulaAsync(Guid formulaId, Guid organizationId, UpsertPricingFormulaRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_PricingFormula_Upsert",
                new
                {
                    FormulaId = formulaId,
                    OrganizationId = organizationId,
                    request.IndustryCode,
                    request.FormulaCode,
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
                    request.IsActive
                },
                commandType: CommandType.StoredProcedure);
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
    }
}
