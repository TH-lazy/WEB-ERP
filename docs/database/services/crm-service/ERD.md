# CrmService — 12. Entity Relationship Diagram (ERD)

> Sơ đồ dưới đây chỉ biểu diễn **Khóa ngoại vật lý (Physical Foreign Keys)** nội bộ của `Shop_CrmDb`. Các tham chiếu logic xuyên service KHÔNG được vẽ thành FK vật lý (xem mục 21 tại [INTEGRATION.md](./INTEGRATION.md)).

```mermaid
erDiagram
    crm_CustomerDebts {
        uniqueidentifier DebtId PK
        uniqueidentifier CustomerId FK
        varchar RefOrderNo
        decimal OriginalAmount
        decimal PaidAmount
        varchar Status
    }
    crm_CustomerGroups {
        uniqueidentifier GroupId PK
        varchar GroupCode
        nvarchar GroupName
        decimal DiscountPercent
        int MinPoints
        bit IsActive
    }
    crm_Customers {
        uniqueidentifier CustomerId PK
        varchar CustomerCode
        nvarchar FullName
        varchar Phone
        varchar Email
        uniqueidentifier GroupId FK
        bit IsActive
        uniqueidentifier OrganizationId
    }
    crm_EcosystemLoyaltyLedger {
        bigint LedgerId PK
        uniqueidentifier WalletId FK
        uniqueidentifier EcosystemId
        uniqueidentifier SourceOrganizationId
        varchar SourceOrganizationCode
    }
    crm_EcosystemLoyaltyWallets {
        uniqueidentifier WalletId PK
        uniqueidentifier EcosystemId
        varchar CustomerIdentityRef
        nvarchar CustomerName
        varchar Phone
    }
    crm_LoyaltyTxns {
        uniqueidentifier LoyaltyTxnId PK
        uniqueidentifier WalletId FK
        varchar TxnType
        int PointsDelta
        varchar RefOrderNo
    }
    crm_LoyaltyWallets {
        uniqueidentifier WalletId PK
        uniqueidentifier CustomerId FK
        int PointBalance
        int LifetimePoints
        datetime2 UpdatedAtUtc
    }
    msg_InboxMessages {
        uniqueidentifier MessageId PK
        varchar EventName
        datetime2 ProcessedAtUtc
    }
    crm_Customers ||--}| crm_CustomerDebts : "CustomerId"
    crm_CustomerGroups ||--o{ crm_Customers : "GroupId"
    crm_EcosystemLoyaltyWallets ||--}| crm_EcosystemLoyaltyLedger : "WalletId"
    crm_LoyaltyWallets ||--}| crm_LoyaltyTxns : "WalletId"
    crm_Customers ||--}| crm_LoyaltyWallets : "CustomerId"
```

## Danh sách Quan hệ Khóa ngoại Vật lý (5 quan hệ)

| Source Table | Source Columns | Target Table | Target Columns | Cardinality | Optional | Kind | Delete Behavior |
| --- | --- | --- | --- | --- | --- | --- | --- |
| crm.CustomerDebts | CustomerId | crm.Customers | CustomerId | 1..N : 1 | No | Physical FK | NO_ACTION |
| crm.Customers | GroupId | crm.CustomerGroups | GroupId | 0..N : 1 | Yes | Physical FK | NO_ACTION |
| crm.EcosystemLoyaltyLedger | WalletId | crm.EcosystemLoyaltyWallets | WalletId | 1..N : 1 | No | Physical FK | NO_ACTION |
| crm.LoyaltyTxns | WalletId | crm.LoyaltyWallets | WalletId | 1..N : 1 | No | Physical FK | NO_ACTION |
| crm.LoyaltyWallets | CustomerId | crm.Customers | CustomerId | 1..N : 1 | No | Physical FK | NO_ACTION |
