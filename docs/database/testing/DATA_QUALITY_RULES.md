# Data Quality Rules & Read-Only Verification Queries

Tất cả truy vấn dưới đây sử dụng chế độ **CHỈ ĐỌC (`SELECT` + `READ UNCOMMITTED`)**, tương thích Microsoft SQL Server 2019/2022, không ghi/sửa dữ liệu.

```sql
-- DQ-001: Kiểm tra dòng đơn hàng thiếu Exact COGS (Runtime hiện tại: 13/13)
SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED;
SELECT COUNT(*) AS LinesMissingExactCogs
FROM Shop_OrderDb.ord.SalesOrderLines
WHERE UnitCostSnapshot IS NULL;

-- DQ-002: Kiểm tra tồn kho > 0 nhưng AvgCost = 0 (Runtime hiện tại: 11/55,675)
SELECT COUNT(*) AS ZeroCostWithStock
FROM Shop_InventoryDb.inv.InventoryBalances
WHERE QtyOnHand > 0 AND AvgCost = 0;

-- DQ-003: Kiểm tra cân đối Sổ cái kép TT200 (Runtime hiện tại: 0 lệch)
SELECT COUNT(*) AS UnbalancedJournals
FROM Shop_AccountingDb.acc.JournalEntries
WHERE TotalDebit <> TotalCredit;

-- DQ-004: Kiểm tra bất biến tồn kho chống bán âm (Runtime hiện tại: 0 vi phạm)
SELECT COUNT(*) AS BrokenStockInvariants
FROM Shop_InventoryDb.inv.InventoryBalances
WHERE QtyOnHand < 0 OR QtyReserved < 0 OR QtyReserved > QtyOnHand OR QtyAvailable < 0;

-- DQ-005: Kiểm tra Outbox tồn đọng chưa có Worker xử lý (Runtime hiện tại: 19 Pending)
SELECT 'Shop_InventoryDb' AS DbName, Status, COUNT(*) AS Cnt FROM Shop_InventoryDb.msg.OutboxMessages GROUP BY Status
UNION ALL
SELECT 'Shop_OrderDb', Status, COUNT(*) FROM Shop_OrderDb.msg.OutboxMessages GROUP BY Status
UNION ALL
SELECT 'Shop_IdentityDb', Status, COUNT(*) FROM Shop_IdentityDb.msg.OutboxMessages GROUP BY Status;

-- DQ-006: Kiểm tra định dạng băm mật khẩu PBKDF2 (Runtime hiện tại: 19/19 đạt chuẩn)
SELECT COUNT(*) AS NonPbkdf2Users
FROM Shop_IdentityDb.iam.Users
WHERE PasswordHash NOT LIKE 'PBKDF2$%';

-- DQ-007: Kiểm tra lỗ hổng Fail-Open RLS khi SESSION_CONTEXT = NULL (Runtime hiện tại: 43,235 dòng lộ!)
SELECT COUNT(*) AS ExposedRowsWithNullContext
FROM Shop_CatalogDb.cat.Products;
```
