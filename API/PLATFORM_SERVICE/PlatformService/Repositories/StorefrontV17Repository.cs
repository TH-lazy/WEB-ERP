using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using PlatformService.Data;
using PlatformService.Models;

namespace PlatformService.Repositories
{
    public sealed class StorefrontV17Repository
    {
        private readonly PlatformDbContext _db;

        public StorefrontV17Repository(PlatformDbContext db)
        {
            _db = db;
        }

        public async Task<List<dynamic>> UpsertFeatureOverrideAsync(Guid organizationId, TenantFeatureOverrideRequest req, string actor)
        {
            using var conn = _db.CreateSystemConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "sub.usp_TenantFeatureOverride_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    req.FeatureCode,
                    req.IsEnabled,
                    req.ExpiresAtUtc,
                    req.Notes,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<List<dynamic>> GetThemeCatalogAsync(Guid? organizationId, string? category, bool includeInactive)
        {
            using var conn = _db.CreateSystemConnection();
            var rows = await conn.QueryAsync<dynamic>(
                "sfr.usp_ThemeCatalog_GetAll",
                new { OrganizationId = organizationId, Category = category, IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure);
            return rows.ToList();
        }

        public async Task<dynamic?> UpsertThemeCatalogAsync(UpsertThemeCatalogRequest req)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sfr.usp_ThemeCatalog_Upsert",
                new
                {
                    req.ThemeCode,
                    req.ThemeName,
                    req.Description,
                    req.Category,
                    req.CompatibleIndustriesJson,
                    req.EngineType,
                    req.PricingTier,
                    req.PriceVnd,
                    req.CurrentVersion,
                    req.PreviewImageUrl,
                    req.DefaultTokensJson,
                    req.DefaultSectionsJson,
                    req.BundleEntryUrl,
                    req.SriHash,
                    req.IsPrivate,
                    req.PrivateOrgId,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetOrCreateStorefrontAsync(Guid organizationId, string defaultTheme, string storefrontMode)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sfr.usp_Storefront_GetOrCreate",
                new { OrganizationId = organizationId, DefaultTheme = defaultTheme, StorefrontMode = storefrontMode },
                commandType: CommandType.StoredProcedure);
            var storefront = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var layouts = (await multi.ReadAsync<dynamic>()).ToList();
            return new { storefront, layouts };
        }

        public async Task<object> UpdateStorefrontSettingsAsync(
            Guid organizationId, UpdateStorefrontSettingsRequest req, string? apiKeyHash, string? apiKeyPrefix, string actor)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sfr.usp_Storefront_UpdateSettings",
                new
                {
                    OrganizationId = organizationId,
                    req.ActiveThemeCode,
                    req.StorefrontMode,
                    req.EngineType,
                    req.ShowPricesOnShowcase,
                    req.InquiryContactPhone,
                    req.InquiryZaloUrl,
                    HeadlessApiKeyHash = apiKeyHash,
                    HeadlessApiKeyPrefix = apiKeyPrefix,
                    req.AllowedCorsOriginsJson,
                    req.SeoMetaJson,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
            var storefront = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var layouts = (await multi.ReadAsync<dynamic>()).ToList();
            return new { storefront, layouts };
        }

        public async Task<dynamic?> SavePageLayoutDraftAsync(Guid organizationId, SavePageLayoutDraftRequest req, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sfr.usp_PageLayout_SaveDraft",
                new
                {
                    OrganizationId = organizationId,
                    req.PageType,
                    req.ThemeCode,
                    req.DesignTokensJson,
                    req.SectionsJson,
                    req.CustomContentJson,
                    Actor = actor
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic?> PublishPageLayoutAsync(Guid organizationId, Guid layoutId, string actor)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sfr.usp_PageLayout_Publish",
                new { OrganizationId = organizationId, LayoutId = layoutId, Actor = actor },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> PublicResolveStorefrontAsync(Guid organizationId)
        {
            using var conn = _db.CreateSystemConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sfr.usp_Storefront_PublicResolve",
                new { OrganizationId = organizationId },
                commandType: CommandType.StoredProcedure);
            var storefront = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var publishedLayouts = (await multi.ReadAsync<dynamic>()).ToList();
            return new { storefront, publishedLayouts };
        }

        public async Task<dynamic?> CreateInquiryAsync(Guid organizationId, CreateStorefrontInquiryRequest req, string? ipHash)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sfr.usp_Inquiry_Create",
                new
                {
                    OrganizationId = organizationId,
                    req.ProductRef,
                    req.ProductName,
                    req.CustomerName,
                    req.CustomerPhone,
                    req.CustomerEmail,
                    req.RequestedQty,
                    req.Message,
                    ClientIpHash = ipHash
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetInquiriesPagedAsync(Guid organizationId, string? status, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "sfr.usp_Inquiry_GetPaged",
                new { OrganizationId = organizationId, Status = status, Page = page, PageSize = pageSize },
                commandType: CommandType.StoredProcedure);
            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public async Task<dynamic?> VerifyHeadlessApiKeyByPrefixAsync(string keyPrefix)
        {
            using var conn = _db.CreateSystemConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "sfr.usp_Storefront_VerifyApiKey",
                new { HeadlessApiKeyPrefix = keyPrefix },
                commandType: CommandType.StoredProcedure);
        }
    }
}
