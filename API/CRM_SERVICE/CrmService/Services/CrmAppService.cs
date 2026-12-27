using CrmService.Models;
using CrmService.Repositories;
using ERP.BuildingBlocks.Common;
using ERP.BuildingBlocks.Exceptions;
using ERP.BuildingBlocks.Validation;
using Microsoft.Data.SqlClient;

namespace CrmService.Services
{
    public class CrmAppService
    {
        private readonly CrmRepository _repo;

        public CrmAppService(CrmRepository repo) => _repo = repo;

        private static readonly HashSet<string> ValidLoyaltyTxnTypes = new(StringComparer.OrdinalIgnoreCase)
        {
            "EARN", "REDEEM", "ADJUST"
        };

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

        private static async Task ExecSqlAsync(Func<Task> action)
        {
            try
            {
                await action();
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public Task<IEnumerable<dynamic>> GetCustomerGroupsAsync(bool includeInactive = false) =>
            ExecSqlAsync(() => _repo.GetCustomerGroupsAsync(includeInactive));

        public Task<Guid> CreateCustomerGroupAsync(CreateCustomerGroupRequest req)
        {
            req.GroupCode = MasterDataValidator.ValidateCode(req.GroupCode, "Mã danh mục khách hàng");
            if (string.IsNullOrWhiteSpace(req.GroupName))
                throw new BusinessException("Tên danh mục khách hàng không được để trống.");
            if (req.DiscountPercent < 0 || req.DiscountPercent > 100)
                throw new BusinessException("Tỷ lệ chiết khấu (DiscountPercent) phải nằm trong khoảng 0..100.");
            return ExecSqlAsync(() => _repo.CreateCustomerGroupAsync(Guid.NewGuid(), req));
        }

        public Task UpdateCustomerGroupAsync(Guid groupId, UpdateCustomerGroupRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.GroupName))
                throw new BusinessException("Tên danh mục khách hàng không được để trống.");
            if (req.DiscountPercent < 0 || req.DiscountPercent > 100)
                throw new BusinessException("Tỷ lệ chiết khấu (DiscountPercent) phải nằm trong khoảng 0..100.");
            return ExecSqlAsync(() => _repo.UpdateCustomerGroupAsync(groupId, req));
        }

        public Task<PagedResult<dynamic>> GetCustomersPagedAsync(string? search, Guid? groupId = null, Guid? organizationId = null, string? customerType = null, int page = 1, int pageSize = 50)
        {
            var (validPage, validPageSize) = PaginationGuard.ValidateAndClamp(page, pageSize, 200);
            return ExecSqlAsync(() => _repo.GetCustomersPagedAsync(search, groupId, organizationId, customerType, validPage, validPageSize));
        }

        public Task<dynamic?> LookupCustomerByIdentityAsync(Guid organizationId, string? identityNo, string? phone)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại khi tra cứu CCCD/SĐT.");
            if (string.IsNullOrWhiteSpace(identityNo) && string.IsNullOrWhiteSpace(phone))
                throw new BusinessException("Vui lòng cung cấp số CCCD/CMND hoặc số điện thoại.");
            return ExecSqlAsync(() => _repo.LookupByIdentityAsync(organizationId, identityNo, phone));
        }

        public Task<(Guid CustomerId, string CustomerCode)> CreateCustomerAsync(CreateCustomerRequest req, Guid? organizationId = null)
        {
            req.CustomerCode = MasterDataValidator.ValidateOptionalCode(req.CustomerCode, "Mã khách hàng");
            if (string.IsNullOrWhiteSpace(req.FullName))
                throw new BusinessException("Họ tên khách hàng không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            if (req.CreditLimit < 0) throw new BusinessException("Hạn mức công nợ không được âm.");
            return ExecSqlAsync(() => _repo.CreateCustomerAsync(Guid.NewGuid(), req, organizationId));
        }

        public Task<(Guid CustomerId, string CustomerCode, bool IsCreated)> SyncStorefrontCustomerAsync(SyncStorefrontCustomerRequest req)
        {
            if (req.OrganizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId khi đồng bộ khách hàng Storefront.");
            if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Phone))
                throw new BusinessException("Họ tên và số điện thoại là bắt buộc.");
            return ExecSqlAsync(() => _repo.UpsertFromStorefrontAsync(req));
        }

        public Task UpdateCustomerAsync(Guid customerId, UpdateCustomerRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.FullName))
                throw new BusinessException("Họ tên khách hàng không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            if (req.CreditLimit < 0) throw new BusinessException("Hạn mức công nợ không được âm.");
            return ExecSqlAsync(() => _repo.UpdateCustomerAsync(customerId, req));
        }

        public Task<dynamic> AdjustLoyaltyAsync(Guid customerId, AdjustLoyaltyRequest req)
        {
            if (req.PointsDelta == 0) throw new BusinessException("PointsDelta phải khác 0.");
            if (string.IsNullOrWhiteSpace(req.TxnType))
                req.TxnType = "ADJUST";
            return ExecSqlAsync(() => _repo.AdjustLoyaltyAsync(customerId, req));
        }

        public Task<IEnumerable<dynamic>> GetDebtsAsync(string? status = null) =>
            ExecSqlAsync(() => _repo.GetDebtsAsync(status));

        public Task<dynamic> PayDebtAsync(Guid debtId, decimal payAmount)
        {
            if (payAmount <= 0) throw new BusinessException("Số tiền thanh toán công nợ phải lớn hơn 0.");
            return ExecSqlAsync(() => _repo.PayDebtAsync(debtId, payAmount));
        }

        public Task<object> GetEcosystemWalletAsync(Guid ecosystemId, string customerIdentityRef)
        {
            if (ecosystemId == Guid.Empty || string.IsNullOrWhiteSpace(customerIdentityRef))
                throw new BusinessException("EcosystemId và CustomerIdentityRef không được để trống.");
            return ExecSqlAsync(() => _repo.GetEcosystemWalletAsync(ecosystemId, customerIdentityRef));
        }

        public Task<dynamic> TransactEcosystemLoyaltyAsync(EcosystemLoyaltyTransactRequest req)
        {
            if (req.EcosystemId == Guid.Empty || string.IsNullOrWhiteSpace(req.CustomerIdentityRef) || req.SourceOrganizationId == Guid.Empty)
                throw new BusinessException("Thiếu EcosystemId, CustomerIdentityRef hoặc SourceOrganizationId.");
            if (string.IsNullOrWhiteSpace(req.SourceOrganizationCode))
                throw new BusinessException("SourceOrganizationCode không được để trống.");
            if (string.IsNullOrWhiteSpace(req.TxnType) || !ValidLoyaltyTxnTypes.Contains(req.TxnType.Trim()))
                throw new BusinessException("TxnType phải thuộc tập EARN, REDEEM hoặc ADJUST.");
            req.TxnType = req.TxnType.Trim().ToUpperInvariant();
            if (req.PointsDelta == 0)
                throw new BusinessException("PointsDelta phải khác 0.");
            return ExecSqlAsync(() => _repo.TransactEcosystemLoyaltyAsync(req));
        }

        public Task<IEnumerable<dynamic>> GetEcosystemSettlementAsync(Guid ecosystemId)
        {
            if (ecosystemId == Guid.Empty)
                throw new BusinessException("EcosystemId không được để trống.");
            return ExecSqlAsync(() => _repo.GetEcosystemSettlementAsync(ecosystemId));
        }

        public Task<IReadOnlyList<dynamic>> GetMyAddressesAsync(Guid organizationId, string customerIdentityRef)
        {
            if (organizationId == Guid.Empty || string.IsNullOrWhiteSpace(customerIdentityRef))
                throw new BusinessException("Thiếu OrganizationId hoặc thông tin định danh khách hàng.");
            return ExecSqlAsync(() => _repo.GetCustomerAddressesAsync(organizationId, customerIdentityRef));
        }

        public Task<dynamic?> UpsertMyAddressAsync(Guid organizationId, string customerIdentityRef, UpsertCustomerAddressRequest req)
        {
            if (organizationId == Guid.Empty || string.IsNullOrWhiteSpace(customerIdentityRef))
                throw new BusinessException("Thiếu OrganizationId hoặc thông tin định danh khách hàng.");
            if (string.IsNullOrWhiteSpace(req.AddressLine))
                throw new BusinessException("Địa chỉ nhận hàng không được để trống.");
            if (string.IsNullOrWhiteSpace(req.RecipientName))
                req.RecipientName = customerIdentityRef;
            return ExecSqlAsync(() => _repo.UpsertCustomerAddressAsync(organizationId, customerIdentityRef, req));
        }

        public Task<int> DeleteMyAddressAsync(Guid organizationId, string customerIdentityRef, Guid addressId)
        {
            if (organizationId == Guid.Empty || string.IsNullOrWhiteSpace(customerIdentityRef))
                throw new BusinessException("Thiếu OrganizationId hoặc thông tin định danh khách hàng.");
            return ExecSqlAsync(() => _repo.DeleteCustomerAddressAsync(organizationId, customerIdentityRef, addressId));
        }

        public async Task<dynamic> HandleOrderPaidEventAsync(OrderPaidEventRequest req)
        {
            if (req == null || req.MessageId == Guid.Empty)
                throw new BusinessException("MessageId của sự kiện OrderPaid là bắt buộc để đảm bảo idempotency.");
            if (string.IsNullOrWhiteSpace(req.OrderNo))
                throw new BusinessException("OrderNo của sự kiện OrderPaid không được để trống.");
            try
            {
                return await _repo.HandleOrderPaidEventAsync(req);
            }
            catch (SqlException ex) when (ex.Number == 2627 && ex.Message.Contains("InboxMessages", StringComparison.OrdinalIgnoreCase))
            {
                return new { AlreadyProcessed = true, EarnedPoints = 0, MessageId = req.MessageId };
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }

        public async Task<dynamic> HandleOrderReturnedEventAsync(OrderReturnedEventRequest req)
        {
            if (req == null || req.MessageId == Guid.Empty)
                throw new BusinessException("MessageId của sự kiện OrderReturned là bắt buộc để đảm bảo idempotency.");
            try
            {
                return await _repo.HandleOrderReturnedEventAsync(req);
            }
            catch (SqlException ex) when (ex.Number == 2627 && ex.Message.Contains("InboxMessages", StringComparison.OrdinalIgnoreCase))
            {
                return new { AlreadyProcessed = true, ClawbackPoints = 0, MessageId = req.MessageId };
            }
            catch (SqlException ex)
            {
                if (SqlErrorMapper.TryMap(ex.Number, ex.Message, ex) is { } mapped) throw mapped;
                throw;
            }
        }
    }
}
