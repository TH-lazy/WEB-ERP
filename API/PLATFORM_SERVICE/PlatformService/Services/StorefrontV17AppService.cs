using System.Security.Cryptography;
using System.Text;
using ERP.BuildingBlocks.Caching;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Security;
using ERP.BuildingBlocks.Tenancy;
using Microsoft.Data.SqlClient;
using PlatformService.Models;
using PlatformService.Repositories;

namespace PlatformService.Services
{
    public sealed class StorefrontV17AppService : IHeadlessStorefrontKeyVerifier
    {
        private readonly StorefrontV17Repository _repo;
        private readonly IAppCacheService? _cache;

        public StorefrontV17AppService(StorefrontV17Repository repo, IAppCacheService? cache = null)
        {
            _repo = repo;
            _cache = cache;
        }

        private static Exception MapSql(SqlException ex) => SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) ?? (Exception)ex;

        public async Task<List<dynamic>> UpsertFeatureOverrideAsync(Guid organizationId, TenantFeatureOverrideRequest req, string actor)
        {
            try
            {
                var rows = await _repo.UpsertFeatureOverrideAsync(organizationId, req, actor);
                if (_cache != null)
                    await _cache.RemoveAsync($"lic:entitlements:{organizationId:N}");
                return rows;
            }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<List<dynamic>> GetThemeCatalogAsync(Guid? organizationId, string? category, bool includeInactive = false)
            => _repo.GetThemeCatalogAsync(organizationId, category, includeInactive);

        public async Task<dynamic?> UpsertThemeCatalogAsync(UpsertThemeCatalogRequest req)
        {
            try { return await _repo.UpsertThemeCatalogAsync(req); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<object> GetOrCreateStorefrontAsync(Guid organizationId, string? defaultTheme = null, string? storefrontMode = null)
            => _repo.GetOrCreateStorefrontAsync(organizationId, defaultTheme ?? "universal-showcase", storefrontMode ?? "ECOMMERCE");

        public async Task<(object Data, string? PlainApiKey)> UpdateStorefrontSettingsAsync(
            Guid organizationId, UpdateStorefrontSettingsRequest req, string actor)
        {
            string? rawKey = null;
            string? keyHash = null;
            string? keyPrefix = null;
            if (req.RotateHeadlessApiKey)
            {
                var randomBytes = RandomNumberGenerator.GetBytes(24);
                rawKey = "sfk_" + Convert.ToHexString(randomBytes).ToLowerInvariant();
                keyPrefix = rawKey[..12];
                keyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(rawKey))).ToLowerInvariant();
            }

            try
            {
                var data = await _repo.UpdateStorefrontSettingsAsync(organizationId, req, keyHash, keyPrefix, actor);
                return (data, rawKey);
            }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> SavePageLayoutDraftAsync(Guid organizationId, SavePageLayoutDraftRequest req, string actor)
        {
            try { return await _repo.SavePageLayoutDraftAsync(organizationId, req, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public async Task<dynamic?> PublishPageLayoutAsync(Guid organizationId, Guid layoutId, string actor)
        {
            try { return await _repo.PublishPageLayoutAsync(organizationId, layoutId, actor); }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<object> PublicResolveStorefrontAsync(Guid organizationId)
            => _repo.PublicResolveStorefrontAsync(organizationId);

        public async Task<dynamic?> CreateInquiryAsync(Guid organizationId, CreateStorefrontInquiryRequest req, string? clientIp)
        {
            try
            {
                var ipHash = AntiAbuseGuardEngine.ComputeStableHash(clientIp);
                return await _repo.CreateInquiryAsync(organizationId, req, ipHash);
            }
            catch (SqlException ex) { throw MapSql(ex); }
        }

        public Task<PagedResult<dynamic>> GetInquiriesPagedAsync(Guid organizationId, string? status, int page, int pageSize)
        {
            var (p, ps) = PaginationGuard.ValidateAndClamp(page, pageSize, 100);
            return _repo.GetInquiriesPagedAsync(organizationId, status, p, ps);
        }

        public async Task<HeadlessStorefrontKeyResult?> VerifyAsync(string rawApiKey, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(rawApiKey) || rawApiKey.Length < 12 || !rawApiKey.StartsWith("sfk_", StringComparison.Ordinal))
                return null;

            var prefix = rawApiKey.Trim()[..12];
            var candidateHash = HeadlessStorefrontApiKeyMiddleware.ComputeApiKeySha256Hex(rawApiKey);

            var row = await _repo.VerifyHeadlessApiKeyByPrefixAsync(prefix);
            if (row == null) return null;

            var dict = (IDictionary<string, object>)row;
            var storedHash = dict.TryGetValue("HeadlessApiKeyHash", out var hVal) ? hVal?.ToString() : null;
            if (!HeadlessStorefrontApiKeyMiddleware.ConstantTimeHexEquals(storedHash, candidateHash))
                return null;

            var orgId = dict.TryGetValue("OrganizationId", out var oVal) && oVal is Guid g ? g : Guid.Empty;
            if (orgId == Guid.Empty) return null;

            var activeTheme = dict.TryGetValue("ActiveThemeCode", out var tVal) ? tVal?.ToString() : null;
            var mode = dict.TryGetValue("StorefrontMode", out var mVal) ? mVal?.ToString() : null;
            var corsJson = dict.TryGetValue("AllowedCorsOriginsJson", out var cVal) ? cVal?.ToString() : null;
            var allowedOrigins = HeadlessStorefrontApiKeyMiddleware.ParseAllowedOrigins(corsJson);

            return new HeadlessStorefrontKeyResult(true, orgId, activeTheme, mode, allowedOrigins);
        }
    }
}
