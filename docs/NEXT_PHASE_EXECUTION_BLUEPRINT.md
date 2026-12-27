# Bản Thiết Kế Lộ Trình Tiếp Theo (`V18.0 → V19.0 → V20.0+`) — ERP ELITE

> **Document ID**: `ERP-ROADMAP-002` · **Phiên bản**: `18.0.0` · **Trạng thái**: `Review`  
> **Tác giả**: `DEV-01` · **Người duyệt**: `Project Owner` · **Cập nhật**: `2026-12-16`  
> **Tham chiếu gốc**: [`ERP_ELITE_CLASSIC_CHALLENGES_AND_GAP_ANALYSIS.md`](ERP_ELITE_CLASSIC_CHALLENGES_AND_GAP_ANALYSIS.md) (`ERP-GAP-001`)

---

## 1. Mốc Đã Hoàn Thành (`V17.2` & `V18.0` — `IMPLEMENTED`)

- **Phase 1 (`V17.2` — Hardening & Transactional Integrity)**: AMQP RabbitMQ Event Bus (`RabbitMQ.Client 6.8.1`), Saga Crash Recovery & Orphan Reservation Sweeper, Bulk Reserve + Explicit Lot Issue, QuickStockIn Cost Layers, Purchase Returns & Server-Side Landed Cost Allocation, Approval Workflow Role Gate & PO GRN Guard, HRM Shifts Self-Scoping & IP Redaction, Customer Addresses CRUD + Handheld Real Offline Sync, Frontend UI Gating & Zero Mock Fallbacks.
- **Phase 2 (`V18.0` — Vietnam Ecosystem, Scale & Ops Readiness)**: E-Invoice NĐ 123 XMLDSig + Sandbox Adapter, VNPay/MoMo/VietQR & 3PL Shipping (GHN/GHTK/VTP), Redis Distributed Lock across 7 Background Workers, HybridCache Redis Pub/Sub L1 Invalidation & Distributed Per-Tenant Rate Limiting, OpenTelemetry W3C Tracing + Prometheus Histograms + SLO Alerts, Complete 11-Service Kubernetes Manifests + TLS + Edition-Aware SQL Backup/PITR, 7/7 `Shop_QaDb` SP Adapter + Isolated QA Compose Stack + CI SAST Gate, V18.0 Documentation Sync.

---

## 2. Lộ Trình Tiếp Theo (`PROPOSED` / Kế hoạch Phase 3–4)

```mermaid
flowchart LR
    V18["V18.0 Baseline (IMPLEMENTED)\nAMQP · Saga · E-Invoice · Payments/3PL · Scale · OTel · K8s"] --> V19["Phase 3: V19.0 Mid-Market Core\nFull VAS TT200 · 3-Way Match · Credit/Dunning · Multi-FX · DB Least-Privilege · ND13/GDPR"]
    V19 --> V20["Phase 4: V20.0+ Enterprise Suite\nFixed Assets · MRP/WIP · HRM Payroll · Std Costing · Controlling/Budget · Chaos/DR · Bank & Consolidation"]
```

| Phase | Target Release | Phạm vi (`ERP-GAP-001`) | Trạng thái tại mốc `V18.0` |
| :---: | :---: | :--- | :--- |
| **Phase 3** | `V19.0` | `GAP-P04` (VAS Full/911/CashFlow/Immutability), `GAP-N02` (3-Way Matching), `GAP-N03` (Credit Limit + AR/AP Aging + Dunning), `GAP-N04` (Multi-Currency FX), `GAP-P13` (Least-Privilege DB + MigrationHistory + Catalog Search), `GAP-N10` (Partitioning/Archiving + ND 13/GDPR PII) | `NOT_IMPLEMENTED` (kế hoạch thực thi ngay tiếp theo) |
| **Phase 4** | `V20.0+` | `GAP-N05` (Fixed Assets 211/214), `GAP-N06` (MRP/Work Orders/WIP 154), `GAP-N07` (HRM Core & VN Payroll), `GAP-N08` (Standard Costing PPV), `GAP-N09` (Controlling CostCenter/Project & Budget), `GAP-N13` (Chaos Engineering & DR Drill), `GAP-N14` (Bank Auto-Reconcile & Consolidation) | `NOT_IMPLEMENTED` (kế hoạch mở rộng tập đoàn) |
