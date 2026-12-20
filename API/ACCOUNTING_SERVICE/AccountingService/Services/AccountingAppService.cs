using AccountingService.Models;
using AccountingService.Repositories;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using Microsoft.Data.SqlClient;

namespace AccountingService.Services
{
    public class AccountingAppService
    {
        private readonly AccountingRepository _repo;

        public AccountingAppService(AccountingRepository repo) => _repo = repo;

        public Task<IReadOnlyList<dynamic>> GetChartOfAccountsAsync() => _repo.GetChartOfAccountsAsync();

        private const decimal MaxAccountingAmount = 999_999_999_999_999.99m;

        public static void ValidateDoubleEntryBalance(IReadOnlyList<JournalLineInput> lines)
        {
            if (lines == null || lines.Count < 2)
                throw new BusinessException("Bút toán kép phải có ít nhất 2 dòng định khoản (Nợ & Có).");

            decimal sumDebit = 0;
            decimal sumCredit = 0;
            foreach (var line in lines)
            {
                if (line is null)
                    throw new BusinessException("Dòng định khoản không được null.");
                if (string.IsNullOrWhiteSpace(line.AccountCode))
                    throw new BusinessException("Mã tài khoản không được để trống.");
                if (line.AccountCode.Trim().Length > 20)
                    throw new BusinessException($"Mã tài khoản '{line.AccountCode}' vượt quá 20 ký tự.");
                if (line.DebitAmount < 0 || line.CreditAmount < 0 || (line.DebitAmount == 0 && line.CreditAmount == 0))
                    throw new BusinessException($"Dòng tài khoản {line.AccountCode} phải có số tiền Nợ hoặc Có > 0.");
                if (line.DebitAmount > 0 && line.CreditAmount > 0)
                    throw new BusinessException($"Dòng tài khoản {line.AccountCode} phải ghi nhận độc lập bên Nợ hoặc bên Có (không đồng thời cả hai > 0).");
                if (line.DebitAmount > MaxAccountingAmount || line.CreditAmount > MaxAccountingAmount)
                    throw new BusinessException($"Số tiền trên dòng tài khoản {line.AccountCode} vượt quá giới hạn kế toán DECIMAL(18,2).");
                try
                {
                    sumDebit += line.DebitAmount;
                    sumCredit += line.CreditAmount;
                }
                catch (OverflowException)
                {
                    throw new BusinessException("Tổng phát sinh Nợ/Có vượt quá giới hạn tính toán.");
                }
                if (sumDebit > MaxAccountingAmount || sumCredit > MaxAccountingAmount)
                    throw new BusinessException("Tổng phát sinh Nợ/Có vượt quá giới hạn kế toán DECIMAL(18,2).");
            }

            if (sumDebit <= 0 || sumDebit != sumCredit)
                throw new BusinessException($"Bút toán không cân đối: Tổng Nợ ({sumDebit:N0}) khác Tổng Có ({sumCredit:N0}).");
        }

        private static void ValidateDaysRange(int days)
        {
            if (days < 1 || days > 3650)
                throw new BusinessException("Tham số số ngày báo cáo 'days' phải nằm trong khoảng 1..3650.");
        }

        private static async Task<T> ExecSqlAsync<T>(Func<Task<T>> action)
        {
            try
            {
                return await action();
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic?> PostJournalAsync(Guid organizationId, PostJournalRequest req)
        {
            if (req == null)
                throw new BusinessException("Dữ liệu bút toán không được null.");
            if (string.IsNullOrWhiteSpace(req.Description))
                throw new BusinessException("Diễn giải bút toán là bắt buộc.");
            if (req.Description.Length > 500)
                throw new BusinessException("Diễn giải bút toán không được vượt quá 500 ký tự.");

            ValidateDoubleEntryBalance(req.Lines);

            return await ExecSqlAsync(() => _repo.PostJournalAsync(organizationId, req));
        }

        public async Task<PagedResult<object>> GetJournalsPagedAsync(Guid? organizationId, string? sourceType, int page, int pageSize)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            var (items, total) = await ExecSqlAsync(() => _repo.GetJournalsPagedAsync(organizationId, sourceType, validPage, validPageSize));
            return new PagedResult<object> { Items = items, TotalCount = total, Page = validPage, PageSize = validPageSize };
        }

        public Task<dynamic?> HandleOrderPaidEventAsync(AccountingOrderPaidEvent evt)
        {
            if (evt == null || evt.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId của sự kiện OrderPaid không hợp lệ.");
            if (evt.GrandTotal < 0 || evt.PaidAmount < 0 || evt.TaxAmount < 0 || evt.TaxAmount >= evt.GrandTotal && evt.GrandTotal > 0)
                throw new BusinessException("Dữ liệu doanh thu/thuế của sự kiện OrderPaid không hợp lệ.");
            return ExecSqlAsync(() => _repo.HandleOrderPaidEventAsync(evt));
        }

        public Task<dynamic?> HandleOrderShippedEventAsync(AccountingOrderShippedEvent evt)
        {
            if (evt == null || evt.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId của sự kiện OrderShipped không hợp lệ.");
            return ExecSqlAsync(() => _repo.HandleOrderShippedEventAsync(evt));
        }

        public Task<dynamic?> HandleGrnReceivedEventAsync(AccountingGrnReceivedEvent evt)
        {
            if (evt == null || evt.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId của sự kiện GrnReceived không hợp lệ.");
            return ExecSqlAsync(() => _repo.HandleGrnReceivedEventAsync(evt));
        }

        public Task<dynamic?> HandleOrderReturnedEventAsync(AccountingOrderReturnedEvent evt)
        {
            if (evt == null || evt.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId của sự kiện OrderReturned không hợp lệ.");
            if (evt.RefundAmount < 0 || evt.ReturnTaxAmount < 0)
                throw new BusinessException("Dữ liệu hoàn tiền/thuế của sự kiện OrderReturned không hợp lệ.");
            return ExecSqlAsync(() => _repo.HandleOrderReturnedEventAsync(evt));
        }

        public Task<dynamic?> HandlePurchaseReturnEventAsync(AccountingPurchaseReturnEvent evt)
        {
            if (evt == null || evt.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId của sự kiện PurchaseReturn không hợp lệ.");
            if (evt.InventoryAmount < 0 || evt.VatAmount < 0)
                throw new BusinessException("Số tiền trả hàng NCC không hợp lệ.");
            return ExecSqlAsync(() => _repo.HandlePurchaseReturnEventAsync(evt));
        }

        public Task<dynamic?> HandleLandedCostEventAsync(AccountingLandedCostEvent evt)
        {
            if (evt == null || evt.OrganizationId == Guid.Empty)
                throw new BusinessException("OrganizationId của sự kiện LandedCost không hợp lệ.");
            if (evt.TotalCostAmount <= 0)
                throw new BusinessException("Tổng chi phí Landed Cost phải lớn hơn 0.");
            return ExecSqlAsync(() => _repo.HandleLandedCostEventAsync(evt));
        }

        public Task<IReadOnlyList<dynamic>> GetTrialBalanceAsync(Guid? organizationId, int days)
        {
            ValidateDaysRange(days);
            return ExecSqlAsync(() => _repo.GetTrialBalanceAsync(organizationId, days));
        }

        public Task<dynamic?> GetIncomeStatementAsync(Guid? organizationId, int days)
        {
            ValidateDaysRange(days);
            return ExecSqlAsync(() => _repo.GetIncomeStatementAsync(organizationId, days));
        }

        public Task<IReadOnlyList<dynamic>> GetDashboardPnlTrendAsync(Guid? organizationId, int days)
        {
            ValidateDaysRange(days);
            return ExecSqlAsync(() => _repo.GetDashboardPnlTrendAsync(organizationId, days));
        }
    }
}
