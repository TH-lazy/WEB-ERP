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

        private static Exception MapSqlException(SqlException ex) => ex.Number switch
        {
            50001 => new NotFoundException(ex.Message),
            50003 => new BusinessException(ex.Message, ErrorCodes.Conflict, ex),
            >= 50000 and <= 50099 => new BusinessException(ex.Message, ErrorCodes.ValidationError, ex),
            _ => ex
        };

        public Task<IEnumerable<dynamic>> GetCustomerGroupsAsync(bool includeInactive = false) =>
            _repo.GetCustomerGroupsAsync(includeInactive);

        public async Task<Guid> CreateCustomerGroupAsync(CreateCustomerGroupRequest req)
        {
            req.GroupCode = MasterDataValidator.ValidateCode(req.GroupCode, "Mã danh mục khách hàng");
            if (string.IsNullOrWhiteSpace(req.GroupName))
                throw new BusinessException("Tên danh mục khách hàng không được để trống.");
            try { return await _repo.CreateCustomerGroupAsync(Guid.NewGuid(), req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task UpdateCustomerGroupAsync(Guid groupId, UpdateCustomerGroupRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.GroupName))
                throw new BusinessException("Tên danh mục khách hàng không được để trống.");
            try { await _repo.UpdateCustomerGroupAsync(groupId, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<PagedResult<dynamic>> GetCustomersPagedAsync(string? search, Guid? groupId = null, Guid? organizationId = null, string? customerType = null, int page = 1, int pageSize = 50) =>
            _repo.GetCustomersPagedAsync(search, groupId, organizationId, customerType, page, pageSize);

        public async Task<dynamic?> LookupCustomerByIdentityAsync(Guid organizationId, string? identityNo, string? phone)
        {
            if (organizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId cửa hàng hiện tại khi tra cứu CCCD/SĐT.");
            if (string.IsNullOrWhiteSpace(identityNo) && string.IsNullOrWhiteSpace(phone))
                throw new BusinessException("Vui lòng cung cấp số CCCD/CMND hoặc số điện thoại.");
            try { return await _repo.LookupByIdentityAsync(organizationId, identityNo, phone); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task<(Guid CustomerId, string CustomerCode)> CreateCustomerAsync(CreateCustomerRequest req, Guid? organizationId = null)
        {
            req.CustomerCode = MasterDataValidator.ValidateOptionalCode(req.CustomerCode, "Mã khách hàng");
            if (string.IsNullOrWhiteSpace(req.FullName))
                throw new BusinessException("Họ tên khách hàng không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            if (req.CreditLimit < 0) throw new BusinessException("Hạn mức công nợ không được âm.");
            try { return await _repo.CreateCustomerAsync(Guid.NewGuid(), req, organizationId); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task<(Guid CustomerId, string CustomerCode, bool IsCreated)> SyncStorefrontCustomerAsync(SyncStorefrontCustomerRequest req)
        {
            if (req.OrganizationId == Guid.Empty)
                throw new BusinessException("Thiếu OrganizationId khi đồng bộ khách hàng Storefront.");
            if (string.IsNullOrWhiteSpace(req.FullName) || string.IsNullOrWhiteSpace(req.Phone))
                throw new BusinessException("Họ tên và số điện thoại là bắt buộc.");
            try { return await _repo.UpsertFromStorefrontAsync(req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task UpdateCustomerAsync(Guid customerId, UpdateCustomerRequest req)
        {
            if (string.IsNullOrWhiteSpace(req.FullName))
                throw new BusinessException("Họ tên khách hàng không được để trống.");
            MasterDataValidator.ValidateOptionalTaxCode(req.TaxCode);
            if (req.CreditLimit < 0) throw new BusinessException("Hạn mức công nợ không được âm.");
            try { await _repo.UpdateCustomerAsync(customerId, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task<dynamic> AdjustLoyaltyAsync(Guid customerId, AdjustLoyaltyRequest req)
        {
            if (req.PointsDelta == 0) throw new BusinessException("PointsDelta phải khác 0.");
            try { return await _repo.AdjustLoyaltyAsync(customerId, req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<IEnumerable<dynamic>> GetDebtsAsync(string? status = null) => _repo.GetDebtsAsync(status);

        public async Task<dynamic> PayDebtAsync(Guid debtId, decimal payAmount)
        {
            if (payAmount <= 0) throw new BusinessException("Số tiền thanh toán công nợ phải lớn hơn 0.");
            try { return await _repo.PayDebtAsync(debtId, payAmount); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<object> GetEcosystemWalletAsync(Guid ecosystemId, string customerIdentityRef)
        {
            if (ecosystemId == Guid.Empty || string.IsNullOrWhiteSpace(customerIdentityRef))
                throw new BusinessException("EcosystemId và CustomerIdentityRef không được để trống.");
            return _repo.GetEcosystemWalletAsync(ecosystemId, customerIdentityRef);
        }

        public async Task<dynamic> TransactEcosystemLoyaltyAsync(EcosystemLoyaltyTransactRequest req)
        {
            if (req.EcosystemId == Guid.Empty || string.IsNullOrWhiteSpace(req.CustomerIdentityRef) || req.SourceOrganizationId == Guid.Empty)
                throw new BusinessException("Thiếu EcosystemId, CustomerIdentityRef hoặc SourceOrganizationId.");
            if (req.PointsDelta == 0)
                throw new BusinessException("PointsDelta phải khác 0.");
            try { return await _repo.TransactEcosystemLoyaltyAsync(req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public Task<IEnumerable<dynamic>> GetEcosystemSettlementAsync(Guid ecosystemId)
        {
            if (ecosystemId == Guid.Empty)
                throw new BusinessException("EcosystemId không được để trống.");
            return _repo.GetEcosystemSettlementAsync(ecosystemId);
        }

        public async Task<dynamic> HandleOrderPaidEventAsync(OrderPaidEventRequest req)
        {
            if (req.MessageId == Guid.Empty) req.MessageId = Guid.NewGuid();
            try { return await _repo.HandleOrderPaidEventAsync(req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }

        public async Task<dynamic> HandleOrderReturnedEventAsync(OrderReturnedEventRequest req)
        {
            if (req.MessageId == Guid.Empty) req.MessageId = Guid.NewGuid();
            try { return await _repo.HandleOrderReturnedEventAsync(req); }
            catch (SqlException ex) { throw MapSqlException(ex); }
        }
    }
}
