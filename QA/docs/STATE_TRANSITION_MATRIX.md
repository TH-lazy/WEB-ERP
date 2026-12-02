# ERP ELITE — State Transition Matrix (11 Entities)

> **Implementation**: `StateMachineTestingEngine` (`QA/src/ERP.QA.Application/AdvancedValidationServices.cs`)
> **API Endpoints**: `GET /api/qa/advanced/state-machines`, `POST /api/qa/advanced/state-machines/evaluate`
> **SQL Table**: `qat.StateTransitionMatrices`

## 1. Modeled ERP State Machines Summary
| # | Entity | Module | Source of Truth | Key States | Known State Defects |
|---|---|---|---|---|---|
| 1 | `SalesOrder` | ORDER | `OrderDomainRules.cs` + `ord.usp_Order_Return_Create` | DRAFT, PENDING, CONFIRMED, PROCESSING, SHIPPED, DELIVERED, COMPLETED, PARTIALLY_RETURNED, RETURNED, CANCELLED | **`BUG-ORD-01`**: Partial return forces `RETURNED` instead of `PARTIALLY_RETURNED` |
| 2 | `Payment` | ORDER | `PaymentController.cs` | UNPAID, PENDING_GATEWAY, AUTHORIZED, PAID, PARTIALLY_REFUNDED, REFUNDED, FAILED, VOIDED | Duplicate webhook idempotency required |
| 3 | `Shipment` | ORDER | `ShippingController.cs` | CREATED, PICKING, PACKED, IN_TRANSIT, DELIVERED, DELIVERY_FAILED, RETURNED_TO_SENDER, CANCELLED | Cancel after DELIVERED must reject |
| 4 | `Return` | ORDER | `ord.usp_Order_Return_Create` | REQUESTED, APPROVED, GOODS_RECEIVED, INSPECTED, COMPLETED, REJECTED, CANCELLED | **`BUG-ORD-01`** parent order premature close |
| 5 | `Refund` | ORDER | `OrderService` + `AccountingService` | PENDING, APPROVED, PROCESSING, COMPLETED, FAILED, CANCELLED | Double disbursement guard required |
| 6 | `PurchaseOrder` | PURCHASE | `PurchaseController.cs` | DRAFT, PENDING_APPROVAL, APPROVED, ORDERED, PARTIALLY_RECEIVED, RECEIVED, CLOSED, CANCELLED | **`BUG-PUR-02`**: No centralized server state guard |
| 7 | `GoodsReceipt` | PURCHASE | `PurchaseService` + `InventoryService` | DRAFT, INSPECTING, POSTED, REVERSED, CANCELLED | Double post prevents duplicate stock-in/AP |
| 8 | `WarehouseTransfer` | INVENTORY | `InventoryController.cs` | DRAFT, APPROVED, IN_TRANSIT, RECEIVED, CANCELLED | In-transit cancellation must restore source stock atomically |
| 9 | `ApprovalWorkflow` | PLATFORM | `ApprovalController.cs` | SUBMITTED, IN_REVIEW, APPROVED, REJECTED, ESCALATED, CANCELLED | Concurrent approve/reject conflict guard |
| 10 | `Subscription` | PLATFORM | `SubscriptionController.cs` | TRIAL, ACTIVE, PAST_DUE, SUSPENDED, CANCELLED, EXPIRED | Cancelled tenant cannot consume write quota |
| 11 | `UserSession` | IAM | `AuthController.cs` | UNAUTHENTICATED, ACTIVE, REFRESHED, REVOKED, EXPIRED, LOCKED | Revoked refresh token reuse triggers replay protection |

## 2. Transition Test Classes Covered
Every state machine explicitly validates:
- **Valid Transitions** (`ALLOW`)
- **Invalid / Terminal State Jumps** (`DENY`, e.g., `SalesOrder CANCELLED -> SHIPPED`, `PurchaseOrder DRAFT -> RECEIVED`)
- **Repeated / Idempotent Triggers** (`ConfirmOrder_Twice`, `DuplicateWebhookSuccess`, `PostGoodsReceipt_Twice`)
- **Concurrent Conflicting Transitions** (`ConcurrentCancelAndShip`, `ConcurrentApproveAndReject`)
- **Stale RowVersion Optimistic Concurrency** (`UpdateWithStaleRowVersion -> HTTP 409`)
- **Compensation & Recovery** (`PartialReturn`, `ReverseReceipt`, `CancelInTransit`, `RetryDisbursement`)
