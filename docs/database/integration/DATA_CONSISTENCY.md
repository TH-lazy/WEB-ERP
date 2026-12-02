# Data Consistency Matrix — ERP ELITE

| Data / Operation | Source of Truth | Consistency Model | Transaction Boundary | Failure Scenario | Recovery Method (AS-IS) | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| Tạo đơn & Giữ chỗ tồn kho | OrderService + InventoryService | Eventual (Sync HTTP Saga) | Local TX riêng mỗi DB | Lỗi SQL OrderDb sau khi Reserve thành công | Best-effort HTTP /release (rủi ro kẹt reserve nếu crash) | OrderAppService.cs:L92-L148 |
| Thanh toán → Điểm Loyalty & Công nợ AR | OrderService → CrmService | Eventual (Outbox → HTTP Bridge) | Non-atomic Dual-Write + Inbox | CrmService offline hoặc lỗi 500 khi OutboxRelay gọi | HIỆN TẠI: Outbox vẫn mark Processed (MẤT SỰ KIỆN!) | OrderBackgroundWorkers.cs:L100-L161 |
| Thanh toán → Bút toán Sổ cái TT200 (GL) | OrderService → AccountingService | Eventual (Outbox → HTTP Bridge) | Non-atomic Dual-Write + Inbox | AccountingService offline hoặc exception | HIỆN TẠI: nuốt lỗi trong catch{}, mark Processed (MẤT BÚT TOÁN GL!) | OrderBackgroundWorkers.cs:L114-L125 |
| Xuất kho → Exact COGS Snapshot | InventoryService → OrderService | Eventual / Best-effort | HTTP GET /avg-cost sau Shipment | Lỗi mạng hoặc đơn cũ chưa ship | Fallback 0.72 * UnitPrice (13/13 dòng hiện tại đang fallback!) | OrderAppService.cs:L281-L294; Runtime audit |
| Nhập kho PO → Công nợ phải trả NCC (AP) | InventoryService → PurchaseService | Partial Sync (No Compensate) | HTTP POST /record-receipt trước local TX | Local InventoryDb fail sau khi PurchaseService OK | CHƯA CÓ cơ chế bù trừ (cần đối soát thủ công) | InventoryBalanceService.cs:L140-L166 |
| Thu hồi phiên / Đổi quyền IAM | IdentityService → 8 Services | Broken Eventual (IMemoryCache) | Local Outbox + Local MemoryCache | User bị khóa vẫn gọi Order/Inventory bằng JWT cũ | CHƯA CÓ Redis chung -> độ trễ tối đa 15 phút hết hạn JWT | IdentityOutboxWorker.cs; Program.cs |
| Ghi sổ kế toán kép (TT200) | AccountingService | Strong (ACID Local TX) | 1 Stored Procedure acc.usp_Journal_Post | Bút toán lệch Nợ/Có hoặc sai AccountCode | Rollback tức thời (THROW 50001/50002); 0 lệch tại runtime | 07_V6_AccountingDb_Level4.sql:L192-L198 |
