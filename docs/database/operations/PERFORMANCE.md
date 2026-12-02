# Performance & Scalability Assessment — ERP ELITE

> **Lưu ý phương pháp luận:** Không có tải production, execution plan thực tế hay DMV wait statistics tại thời điểm khảo sát. Mọi phát hiện hiệu năng dưới đây được đánh dấu rõ là **`Static Analysis / Performance Risk Candidate`** kết hợp dữ liệu kích thước catalog runtime (`VERIFIED_RUNTIME`).

## 1. Phân bố Kích thước Dữ liệu Thực tế (Runtime Catalog)
| Database | Data (MB) | Log (MB) | Các bảng lớn nhất (Approx Rows) | Rủi ro Dung lượng (SQL Express 10GB Cap) |
|---|---:|---:|---|---|
| `Shop_CatalogDb` | 328.0 | 584.0 | `ProductAttributeMappings` (103,164), `ProductImages` (96,202), `ProductVariants` (74,294), `ProductVariantPricing` (74,294), `Products` (43,235) | **Medium–High** (Log 584 MB lớn hơn Data!) |
| `Shop_InventoryDb` | 200.0 | 456.0 | `CatalogVariantSnapshots` (74,294), `InventoryBalances` (55,675) | **Medium–High** (sẽ tăng nhanh khi có giao dịch thẻ kho) |
| 7 ERP DBs còn lại | 8.0/DB | 8.0/DB | Dưới 200 dòng/bảng (môi trường dev/seed) | Thấp hiện tại; tăng mạnh ở `OrderDb`, `AccountingDb`, `IdentityDb` khi vận hành thật |

## 2. Performance Risk Candidates (Static Analysis)
1. **Leading-Wildcard Search & 3 OUTER APPLY (`cat.usp_Product_GetAll`):** `SQL/Table/13_V6_MasterData_Business_Enrichment.sql:L645-L692` chạy `LIKE N'%' + tok.value + N'%'` kết hợp 3 `OUTER APPLY` cho cả tập dữ liệu và lặp lại trong câu `COUNT(*)` trên 43,235 sản phẩm vì `Meilisearch` đang tắt. → *Candidate Full Scan / CPU cao*.
2. **N+1 HTTP Calls trong Saga (`OrderAppService.CreateAsync` & `ShipAsync`):** Vòng lặp `foreach` gọi từng request HTTP `/reserve`, `/issue` và `/avg-cost` cho mỗi dòng hàng thay vì 1 batch endpoint TVP. → *Tăng latency tuyến tính theo số dòng đơn hàng*.
3. **Unpartitioned Growing Tables:** `InventoryTxnLines`, `SalesOrders`, `OutboxMessages`, `AuthorizationAuditLogs` chưa có Partitioning (`0 partitioned tables` xác minh từ `sys.dm_db_partition_stats`) hay Archiving.
4. **Connection Pool & Query Timeout:** Sử dụng mặc định `Microsoft.Data.SqlClient` (Max Pool Size 100, CommandTimeout 30s) — chưa cấu hình rõ ràng theo workload từng service.
5. **SQL Server Express Limits:** Giới hạn cứng **10 GB/database**, **1 GB Buffer Pool RAM** và **4 cores / 1 socket** — không phù hợp chạy Production Enterprise.
