using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using ProductService.Data;
using ProductService.Models;

namespace ProductService.Repositories
{
    public class ProductRepository
    {
        private readonly CatalogDbContext _db;

        public ProductRepository(CatalogDbContext db)
        {
            _db = db;
        }

        public async Task<PagedResult<dynamic>> GetAllPagedAsync(ProductFilterQuery query)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Product_GetAll",
                new
                {
                    query.OrganizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(query.IndustryCode) ? null : query.IndustryCode.Trim(),
                    Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
                    query.CategoryId,
                    query.BrandId,
                    query.MinPrice,
                    query.MaxPrice,
                    query.IsActive,
                    query.IsSellable,
                    InventoryTrackingType = string.IsNullOrWhiteSpace(query.InventoryTrackingType) ? null : query.InventoryTrackingType.Trim(),
                    query.SortBy,
                    query.Page,
                    query.PageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var totalCount = await multi.ReadFirstOrDefaultAsync<int>();

            return new PagedResult<dynamic>
            {
                Items = items,
                Page = query.Page < 1 ? 1 : query.Page,
                PageSize = query.PageSize is < 1 or > 200 ? 50 : query.PageSize,
                TotalCount = totalCount
            };
        }

        public async Task<object?> GetDetailByIdAsync(Guid productId)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "cat.usp_Product_GetById",
                new { ProductId = productId },
                commandType: CommandType.StoredProcedure);

            var product = await multi.ReadFirstOrDefaultAsync<dynamic>();
            if (product == null) return null;

            var variants = (await multi.ReadAsync<dynamic>()).ToList();
            var conversions = (await multi.ReadAsync<dynamic>()).ToList();
            var images = (await multi.ReadAsync<dynamic>()).ToList();
            var attributes = (await multi.ReadAsync<dynamic>()).ToList();

            return new
            {
                product,
                variants,
                unitConversions = conversions,
                images,
                attributes
            };
        }

        public async Task<dynamic?> LookupByCodeAsync(string code)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "cat.usp_Product_LookupByCode",
                new { Code = code.Trim() },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> CreateAsync(Guid productId, CreateProductRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Product_Create",
                new
                {
                    ProductId = productId,
                    request.OrganizationId,
                    IndustryCode = string.IsNullOrWhiteSpace(request.IndustryCode) ? null : request.IndustryCode.Trim(),
                    request.ProductCode,
                    request.ProductName,
                    request.ShortName,
                    request.CategoryId,
                    request.BrandId,
                    request.BaseUnitId,
                    request.ProductType,
                    request.Barcode,
                    SKU = request.Sku,
                    request.ManufacturerPartNo,
                    request.InventoryTrackingType,
                    request.WarrantyMonths,
                    request.WarrantyType,
                    request.ReorderPoint,
                    request.SpecificationsJson,
                    request.Description,
                    request.IsSellable,
                    request.IsPurchasable,
                    request.HasVariant,
                    request.DefaultPrice
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpdateAsync(Guid productId, UpdateProductRequest request)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_Product_Update",
                new
                {
                    ProductId = productId,
                    request.ProductName,
                    request.ShortName,
                    request.CategoryId,
                    request.BrandId,
                    request.BaseUnitId,
                    request.Barcode,
                    SKU = request.Sku,
                    request.ManufacturerPartNo,
                    request.InventoryTrackingType,
                    request.WarrantyMonths,
                    request.WarrantyType,
                    request.ReorderPoint,
                    request.SpecificationsJson,
                    request.Description,
                    request.IsActive,
                    request.IsSellable,
                    request.IsPurchasable
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task DeactivateAsync(Guid productId)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "cat.usp_Product_Deactivate",
                new { ProductId = productId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Guid> CreateVariantAsync(Guid variantId, Guid productId, CreateVariantRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_Variant_Create",
                new
                {
                    ProductVariantId = variantId,
                    ProductId = productId,
                    request.VariantCode,
                    request.VariantName,
                    request.Barcode,
                    SKU = request.Sku,
                    request.Description,
                    request.Price
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> SetVariantPriceAsync(Guid variantId, decimal price)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "cat.usp_Variant_SetPrice",
                new { ProductVariantId = variantId, Price = price },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetVariantPriceHistoryAsync(Guid variantId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "cat.usp_Variant_GetPriceHistory",
                new { ProductVariantId = variantId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<List<UnitConversionEdge>> GetUnitConversionsAsync(Guid productId)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<UnitConversionEdge>(
                "cat.usp_UnitConversion_GetByProduct",
                new { ProductId = productId },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<Guid> UpsertUnitConversionAsync(Guid productId, UpsertUnitConversionRequest request)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "cat.usp_UnitConversion_Upsert",
                new
                {
                    ProductId = productId,
                    request.FromUnitId,
                    request.ToUnitId,
                    request.MultiplyValue,
                    request.Notes
                },
                commandType: CommandType.StoredProcedure);
        }
    }
}
