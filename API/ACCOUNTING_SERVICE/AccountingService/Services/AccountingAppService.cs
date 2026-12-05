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

        public static void ValidateDoubleEntryBalance(IReadOnlyList<JournalLineInput> lines)
        {
            if (lines == null || lines.Count < 2)
                throw new BusinessException("Bút toán kép phải có ít nhất 2 dòng định khoản (Nợ & Có).");

            decimal sumDebit = 0;
            decimal sumCredit = 0;
            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line.AccountCode))
                    throw new BusinessException("Mã tài khoản không được để trống.");
                if (line.DebitAmount < 0 || line.CreditAmount < 0 || (line.DebitAmount == 0 && line.CreditAmount == 0))
                    throw new BusinessException($"Dòng tài khoản {line.AccountCode} phải có số tiền Nợ hoặc Có > 0.");
                sumDebit += line.DebitAmount;
                sumCredit += line.CreditAmount;
            }

            if (sumDebit <= 0 || sumDebit != sumCredit)
                throw new BusinessException($"Bút toán không cân đối: Tổng Nợ ({sumDebit:N0}) khác Tổng Có ({sumCredit:N0}).");
        }

        public async Task<dynamic?> PostJournalAsync(Guid organizationId, PostJournalRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.Description))
                throw new BusinessException("Diễn giải bút toán là bắt buộc.");

            ValidateDoubleEntryBalance(req.Lines);

            try
            {
                return await _repo.PostJournalAsync(organizationId, req);
            }
            catch (SqlException ex) when (ex.Number == 50001 || ex.Number == 50002)
            {
                throw new BusinessException(ex.Message);
            }
        }

        public async Task<PagedResult<object>> GetJournalsPagedAsync(Guid? organizationId, string? sourceType, int page, int pageSize)
        {
            var (items, total) = await _repo.GetJournalsPagedAsync(organizationId, sourceType, page, pageSize);
            return new PagedResult<object> { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
        }

        public Task<dynamic?> HandleOrderPaidEventAsync(AccountingOrderPaidEvent evt) =>
            _repo.HandleOrderPaidEventAsync(evt);

        public Task<dynamic?> HandleOrderShippedEventAsync(AccountingOrderShippedEvent evt) =>
            _repo.HandleOrderShippedEventAsync(evt);

        public Task<dynamic?> HandleGrnReceivedEventAsync(AccountingGrnReceivedEvent evt) =>
            _repo.HandleGrnReceivedEventAsync(evt);

        public Task<dynamic?> HandleOrderReturnedEventAsync(AccountingOrderReturnedEvent evt) =>
            _repo.HandleOrderReturnedEventAsync(evt);

        public Task<IReadOnlyList<dynamic>> GetTrialBalanceAsync(Guid? organizationId, int days) =>
            _repo.GetTrialBalanceAsync(organizationId, days);

        public Task<dynamic?> GetIncomeStatementAsync(Guid? organizationId, int days) =>
            _repo.GetIncomeStatementAsync(organizationId, days);

        public Task<IReadOnlyList<dynamic>> GetDashboardPnlTrendAsync(Guid? organizationId, int days) =>
            _repo.GetDashboardPnlTrendAsync(organizationId, days);
    }
}
