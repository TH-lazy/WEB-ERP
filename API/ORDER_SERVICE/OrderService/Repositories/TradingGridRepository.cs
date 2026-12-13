using System.Data;
using Dapper;
using OrderService.Data;
using OrderService.Models;

namespace OrderService.Repositories
{
    public class TradingGridRepository
    {
        private readonly OrderDbContext _db;

        public TradingGridRepository(OrderDbContext db) => _db = db;

        public async Task<dynamic?> CreateAndSettleAsync(
            Guid orderId,
            string orderNo,
            Guid organizationId,
            TradingSettleRequest req,
            TradingSettlementCalculation calc,
            string createdBy)
        {
            var linesTable = new DataTable();
            linesTable.Columns.Add("LineNumber", typeof(int));
            linesTable.Columns.Add("LineType", typeof(string));
            linesTable.Columns.Add("WarehouseRef", typeof(string));
            linesTable.Columns.Add("ProductRef", typeof(Guid));
            linesTable.Columns.Add("VariantRef", typeof(Guid));
            linesTable.Columns.Add("SkuCode", typeof(string));
            linesTable.Columns.Add("ProductName", typeof(string));
            linesTable.Columns.Add("UnitCode", typeof(string));
            linesTable.Columns.Add("CertificateNo", typeof(string));
            linesTable.Columns.Add("ItemGroupName", typeof(string));
            linesTable.Columns.Add("MaterialTypeName", typeof(string));
            linesTable.Columns.Add("ModelCode", typeof(string));
            linesTable.Columns.Add("Qty", typeof(decimal));
            linesTable.Columns.Add("GrossWeight", typeof(decimal));
            linesTable.Columns.Add("StoneWeight", typeof(decimal));
            linesTable.Columns.Add("NetWeight", typeof(decimal));
            linesTable.Columns.Add("SizeAdjustWeight", typeof(decimal));
            linesTable.Columns.Add("StoneSizeAdjust", typeof(decimal));
            linesTable.Columns.Add("EffectiveWeight", typeof(decimal));
            linesTable.Columns.Add("LaborFee", typeof(decimal));
            linesTable.Columns.Add("StoneFee", typeof(decimal));
            linesTable.Columns.Add("CraftFee", typeof(decimal));
            linesTable.Columns.Add("PurityPercent", typeof(decimal));
            linesTable.Columns.Add("ValueRetentionPct", typeof(decimal));
            linesTable.Columns.Add("BuybackDeduction", typeof(decimal));
            linesTable.Columns.Add("OriginalUnitPrice", typeof(decimal));
            linesTable.Columns.Add("UnitPrice", typeof(decimal));
            linesTable.Columns.Add("LineDiscount", typeof(decimal));
            linesTable.Columns.Add("TaxRate", typeof(decimal));
            linesTable.Columns.Add("TaxAmount", typeof(decimal));
            linesTable.Columns.Add("LineTotal", typeof(decimal));
            linesTable.Columns.Add("LineNotes", typeof(string));

            foreach (var c in calc.ComputedLines)
            {
                var s = c.Source;
                linesTable.Rows.Add(
                    c.LineNumber,
                    c.LineType,
                    string.IsNullOrWhiteSpace(s.WarehouseRef) ? req.WarehouseRef : s.WarehouseRef,
                    s.ProductRef ?? Guid.Empty,
                    s.VariantRef ?? Guid.Empty,
                    string.IsNullOrWhiteSpace(s.SkuCode) ? $"MANUAL-{c.LineNumber}" : s.SkuCode.Trim(),
                    string.IsNullOrWhiteSpace(s.ProductName) ? (c.LineType == "BUYBACK" ? "Hàng thu đổi" : "Hàng bán ra") : s.ProductName.Trim(),
                    string.IsNullOrWhiteSpace(s.UnitCode) ? "PCS" : s.UnitCode.Trim(),
                    (object?)s.CertificateNo ?? DBNull.Value,
                    (object?)s.ItemGroupName ?? DBNull.Value,
                    (object?)s.MaterialTypeName ?? DBNull.Value,
                    (object?)s.ModelCode ?? DBNull.Value,
                    s.Qty <= 0 ? 1m : s.Qty,
                    (object?)s.GrossWeight ?? DBNull.Value,
                    (object?)s.StoneWeight ?? DBNull.Value,
                    (object?)c.NetWeight ?? DBNull.Value,
                    (object?)s.SizeAdjustWeight ?? DBNull.Value,
                    (object?)s.StoneSizeAdjust ?? DBNull.Value,
                    (object?)c.EffectiveWeight ?? DBNull.Value,
                    s.LaborFee,
                    s.StoneFee,
                    s.CraftFee,
                    (object?)s.PurityPercent ?? DBNull.Value,
                    (object?)s.ValueRetentionPct ?? DBNull.Value,
                    s.BuybackDeduction,
                    s.UnitPrice,
                    s.UnitPrice,
                    s.LineDiscount,
                    s.TaxRate,
                    c.TaxAmount,
                    c.LineTotal,
                    (object?)s.LineNotes ?? DBNull.Value
                );
            }

            var payTable = new DataTable();
            payTable.Columns.Add("PaymentMethod", typeof(string));
            payTable.Columns.Add("PaymentDirection", typeof(string));
            payTable.Columns.Add("Amount", typeof(decimal));
            payTable.Columns.Add("TenderedAmount", typeof(decimal));
            payTable.Columns.Add("ProviderName", typeof(string));
            payTable.Columns.Add("ProviderTxnId", typeof(string));

            foreach (var p in req.Payments.Where(x => x.Amount > 0))
            {
                payTable.Rows.Add(
                    p.PaymentMethod.Trim().ToUpperInvariant(),
                    p.PaymentDirection.Trim().ToUpperInvariant(),
                    p.Amount,
                    (object?)p.TenderedAmount ?? DBNull.Value,
                    (object?)p.ProviderName ?? DBNull.Value,
                    (object?)p.ProviderTxnId ?? DBNull.Value
                );
            }

            var parameters = new DynamicParameters();
            parameters.Add("@OrderId", orderId);
            parameters.Add("@OrderNo", orderNo);
            parameters.Add("@IdempotencyKey", req.IdempotencyKey);
            parameters.Add("@OrganizationId", organizationId);
            parameters.Add("@TradingProfileCode", req.TradingProfileCode);
            parameters.Add("@TransactionType", calc.TransactionType);
            parameters.Add("@WarehouseRef", req.WarehouseRef);
            parameters.Add("@CustomerRef", req.CustomerRef ?? req.CustomerId?.ToString());
            parameters.Add("@CustomerName", req.CustomerName);
            parameters.Add("@CustomerPhone", req.CustomerPhone);
            parameters.Add("@SalespersonUserId", req.SalespersonUserId);
            parameters.Add("@SalespersonName", req.SalespersonName);
            parameters.Add("@PreOrderRefId", req.PreOrderRefId);
            parameters.Add("@PreOrderNoSnapshot", req.PreOrderNoSnapshot);
            parameters.Add("@RoundingMode", req.RoundingMode);
            parameters.Add("@SubTotal", calc.SaleSubTotal);
            parameters.Add("@BuybackTotal", calc.BuybackTotal);
            parameters.Add("@LineDiscountTotal", calc.LineDiscountTotal);
            parameters.Add("@OrderDiscountPct", req.OrderDiscountPct);
            parameters.Add("@OrderDiscountAmount", calc.EffectiveOrderDiscount);
            parameters.Add("@ExtraMaterialAmount", req.ExtraMaterialAmount);
            parameters.Add("@ExtraLaborAmount", req.ExtraLaborAmount);
            parameters.Add("@PrepaidAppliedAmount", req.PrepaidAppliedAmount);
            parameters.Add("@PreviousDebtSnapshot", req.PreviousDebtSnapshot);
            parameters.Add("@LoyaltyPointsRedeemed", req.LoyaltyPointsRedeemed);
            parameters.Add("@LoyaltyDiscountAmount", calc.LoyaltyDiscountAmount);
            parameters.Add("@TaxAmount", calc.TotalTaxAmount);
            parameters.Add("@GrandTotal", calc.GrandTotal);
            parameters.Add("@NetSettlementAmount", calc.NetSettlementAmount);
            parameters.Add("@DebtCreatedAmount", calc.DebtCreatedAmount);
            parameters.Add("@Notes", req.Notes);
            parameters.Add("@CreatedBy", createdBy);
            parameters.Add("@Lines", linesTable.AsTableValuedParameter("ord.tt_TradingOrderLine"));
            parameters.Add("@Payments", payTable.AsTableValuedParameter("ord.tt_SettlementPaymentItem"));

            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "ord.usp_TradingOrder_CreateAndSettle",
                parameters,
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetRecentTradingOrdersAsync(Guid organizationId, int top = 50)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "ord.usp_TradingOrder_GetRecent",
                new { OrganizationId = organizationId, Top = top },
                commandType: CommandType.StoredProcedure)).ToList();
        }
    }
}
