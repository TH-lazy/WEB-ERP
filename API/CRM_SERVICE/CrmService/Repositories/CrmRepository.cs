using System.Data;
using Dapper;
using ERP.BuildingBlocks.Common;
using CrmService.Data;
using CrmService.Models;

namespace CrmService.Repositories
{
    public class CrmRepository
    {
        private readonly CrmDbContext _db;

        public CrmRepository(CrmDbContext db) => _db = db;

        public async Task<IEnumerable<dynamic>> GetCustomerGroupsAsync(bool includeInactive = false)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "crm.usp_CustomerGroup_GetAll",
                new { IncludeInactive = includeInactive },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<Guid> CreateCustomerGroupAsync(Guid groupId, CreateCustomerGroupRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<Guid>(
                "crm.usp_CustomerGroup_Create",
                new { GroupId = groupId, req.GroupCode, req.GroupName, req.DiscountPercent, req.MinPoints },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpdateCustomerGroupAsync(Guid groupId, UpdateCustomerGroupRequest req)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "crm.usp_CustomerGroup_Update",
                new { GroupId = groupId, req.GroupName, req.DiscountPercent, req.MinPoints, req.IsActive },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<PagedResult<dynamic>> GetCustomersPagedAsync(string? search, Guid? groupId, Guid? organizationId, string? customerType, int page, int pageSize)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "crm.usp_Customer_GetPaged",
                new
                {
                    Search = string.IsNullOrWhiteSpace(search) ? null : search.Trim(),
                    GroupId = groupId,
                    OrganizationId = organizationId,
                    CustomerType = string.IsNullOrWhiteSpace(customerType) ? null : customerType.Trim(),
                    Page = page,
                    PageSize = pageSize
                },
                commandType: CommandType.StoredProcedure);

            var items = (await multi.ReadAsync<dynamic>()).ToList();
            var total = await multi.ReadFirstOrDefaultAsync<int>();
            return new PagedResult<dynamic>
            {
                Items = items,
                Page = page < 1 ? 1 : page,
                PageSize = pageSize is < 1 or > 200 ? 50 : pageSize,
                TotalCount = total
            };
        }

        public async Task<(Guid CustomerId, string CustomerCode)> CreateCustomerAsync(Guid customerId, CreateCustomerRequest req, Guid? organizationId = null)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "crm.usp_Customer_Create",
                new
                {
                    CustomerId = customerId,
                    CustomerCode = string.IsNullOrWhiteSpace(req.CustomerCode) ? null : req.CustomerCode.Trim(),
                    req.FullName,
                    req.Phone,
                    req.Email,
                    req.IdentityNo,
                    req.OldIdentityNo,
                    req.DateOfBirth,
                    req.Gender,
                    req.PermanentAddress,
                    req.IdentityIssuedDate,
                    req.IdentityIssuedPlace,
                    req.CustomerType,
                    req.CompanyName,
                    req.TaxCode,
                    req.InvoiceEmail,
                    req.CreditLimit,
                    req.LoyaltyTier,
                    req.PreferenceNotes,
                    req.GroupId,
                    OrganizationId = organizationId ?? req.OrganizationId,
                    req.AddressLine,
                    req.Notes
                },
                commandType: CommandType.StoredProcedure);
            return ((Guid)row.CustomerId, (string)(row.CustomerCode ?? req.CustomerCode ?? string.Empty));
        }

        public async Task<(Guid CustomerId, string CustomerCode, bool IsCreated)> UpsertFromStorefrontAsync(SyncStorefrontCustomerRequest req)
        {
            using var conn = _db.CreateConnection();
            var row = await conn.QueryFirstAsync<dynamic>(
                "crm.usp_Customer_UpsertFromStorefront",
                new
                {
                    req.OrganizationId,
                    req.FullName,
                    req.Phone,
                    req.Email,
                    req.Username,
                    req.AddressLine
                },
                commandType: CommandType.StoredProcedure);
            return ((Guid)row.CustomerId, (string)(row.CustomerCode ?? string.Empty), (bool)(row.IsCreated ?? false));
        }

        public async Task<dynamic?> LookupByIdentityAsync(Guid organizationId, string? identityNo, string? phone)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "crm.usp_Customer_GetByIdentityNo",
                new
                {
                    OrganizationId = organizationId,
                    IdentityNo = string.IsNullOrWhiteSpace(identityNo) ? null : identityNo.Trim(),
                    Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim()
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task UpdateCustomerAsync(Guid customerId, UpdateCustomerRequest req)
        {
            using var conn = _db.CreateConnection();
            await conn.ExecuteAsync(
                "crm.usp_Customer_Update",
                new
                {
                    CustomerId = customerId,
                    req.FullName,
                    req.Phone,
                    req.Email,
                    req.IdentityNo,
                    req.OldIdentityNo,
                    req.DateOfBirth,
                    req.Gender,
                    req.PermanentAddress,
                    req.IdentityIssuedDate,
                    req.IdentityIssuedPlace,
                    req.CustomerType,
                    req.CompanyName,
                    req.TaxCode,
                    req.InvoiceEmail,
                    req.CreditLimit,
                    req.LoyaltyTier,
                    req.PreferenceNotes,
                    req.GroupId,
                    req.AddressLine,
                    req.Notes,
                    req.IsActive
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> AdjustLoyaltyAsync(Guid customerId, AdjustLoyaltyRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "crm.usp_Loyalty_AdjustPoints",
                new { CustomerId = customerId, req.TxnType, req.PointsDelta, req.RefOrderNo, req.Notes },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetDebtsAsync(string? status = null)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "crm.usp_CustomerDebt_GetAll",
                new { Status = string.IsNullOrWhiteSpace(status) ? null : status.Trim() },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> PayDebtAsync(Guid debtId, decimal payAmount)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "crm.usp_CustomerDebt_Pay",
                new { DebtId = debtId, PayAmount = payAmount },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<object> GetEcosystemWalletAsync(Guid ecosystemId, string customerIdentityRef)
        {
            using var conn = _db.CreateConnection();
            using var multi = await conn.QueryMultipleAsync(
                "crm.usp_EcosystemLoyalty_GetWallet",
                new { EcosystemId = ecosystemId, CustomerIdentityRef = customerIdentityRef.Trim() },
                commandType: CommandType.StoredProcedure);

            var wallet = await multi.ReadFirstOrDefaultAsync<dynamic>();
            var transactions = (await multi.ReadAsync<dynamic>()).ToList();
            return new { wallet, transactions };
        }

        public async Task<dynamic> TransactEcosystemLoyaltyAsync(EcosystemLoyaltyTransactRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "crm.usp_EcosystemLoyalty_Transact",
                new
                {
                    req.EcosystemId,
                    CustomerIdentityRef = req.CustomerIdentityRef.Trim(),
                    CustomerName = string.IsNullOrWhiteSpace(req.CustomerName) ? req.CustomerIdentityRef.Trim() : req.CustomerName.Trim(),
                    req.SourceOrganizationId,
                    req.SourceOrganizationCode,
                    req.TxnType,
                    req.PointsDelta,
                    req.OrderRef,
                    req.Notes
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IEnumerable<dynamic>> GetEcosystemSettlementAsync(Guid ecosystemId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryAsync<dynamic>(
                "crm.usp_EcosystemLoyalty_GetSettlement",
                new { EcosystemId = ecosystemId },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> HandleOrderPaidEventAsync(OrderPaidEventRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "crm.usp_Event_HandleOrderPaid",
                new
                {
                    req.MessageId,
                    req.OrderNo,
                    req.OrganizationId,
                    req.OrganizationCode,
                    req.EcosystemId,
                    req.CustomerIdentityRef,
                    req.CustomerName,
                    req.GrandTotal,
                    req.PaidAmount
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<dynamic> HandleOrderReturnedEventAsync(OrderReturnedEventRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstAsync<dynamic>(
                "crm.usp_Event_HandleOrderReturned",
                new
                {
                    req.MessageId,
                    req.ReturnNo,
                    req.OrderNo,
                    req.OrganizationId,
                    req.OrganizationCode,
                    req.EcosystemId,
                    req.CustomerIdentityRef,
                    req.RefundAmount
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<IReadOnlyList<dynamic>> GetCustomerAddressesAsync(Guid organizationId, string customerIdentityRef)
        {
            using var conn = _db.CreateConnection();
            return (await conn.QueryAsync<dynamic>(
                "crm.usp_CustomerAddress_GetByCustomer",
                new { OrganizationId = organizationId, CustomerIdentityRef = customerIdentityRef.Trim() },
                commandType: CommandType.StoredProcedure)).ToList();
        }

        public async Task<dynamic?> UpsertCustomerAddressAsync(Guid organizationId, string customerIdentityRef, UpsertCustomerAddressRequest req)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<dynamic>(
                "crm.usp_CustomerAddress_Upsert",
                new
                {
                    OrganizationId = organizationId,
                    req.AddressId,
                    CustomerIdentityRef = customerIdentityRef.Trim(),
                    req.Label,
                    req.RecipientName,
                    req.Phone,
                    req.AddressLine,
                    req.Ward,
                    req.District,
                    req.City,
                    req.IsDefault
                },
                commandType: CommandType.StoredProcedure);
        }

        public async Task<int> DeleteCustomerAddressAsync(Guid organizationId, string customerIdentityRef, Guid addressId)
        {
            using var conn = _db.CreateConnection();
            return await conn.QueryFirstOrDefaultAsync<int>(
                "crm.usp_CustomerAddress_Delete",
                new { OrganizationId = organizationId, CustomerIdentityRef = customerIdentityRef.Trim(), AddressId = addressId },
                commandType: CommandType.StoredProcedure);
        }
    }
}
