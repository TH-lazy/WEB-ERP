# ERP ELITE — Financial & Accounting Validation Matrix (v3.0)

> **Independent Oracle Policy**: All financial calculations are verified by independent `decimal` formulas (`FinancialOracleEngine` + `AdvancedTestingTechniquesEngine`), NEVER reusing ERP service math.

## 1. Financial Invariant Matrix
| Check ID | Financial Rule | Independent Oracle Formula | ERP Status / Known Defect |
|---|---|---|---|
| `FIN-01` | Circular 200 Double-Entry GL | `SUM(Line.Debit) == SUM(Line.Credit) > 0` & `TotalDebit == TotalCredit` | Enforced via `RECON-ACC-GL-01` & `FinancialBalance` operator |
| `FIN-02` | Exact COGS vs 70% Fallback | `COGS == SUM(Qty * UnitCostSnapshot)`; `UnitCostSnapshot IS NOT NULL` | **FAILS ON Live Read-Only SQL** (`BUG-FIN-00`: 12/12 order lines NULL -> 70% fallback!) |
| `FIN-03` | Moving Weighted Average Cost (MWAC) | `NewAvg = (OldQty*OldAvg + InQty*InCost) / (OldQty + InQty)`; `InCost > 0` | **FAILS ON Live Read-Only SQL** (`BUG-FIN-05`: 11 stocked rows with `AvgCost = 0`) |
| `FIN-04` | VAT Rate Unit Consistency | `Taxable = MAX(0, Subtotal - Discount); VAT = ROUND(Taxable * Rate, 2)` | **CONFIRMED CONFLICT (`BUG-FIN-03`)**: Differential oracle catches 0.10 vs 10% (`-99%` VAT drift = `990,000 VND` on `10M` order!) |
| `FIN-05` | Sales Return Full Reversal | `DR 5212 + DR 3331 + CR 131/111` AND `DR 156 + CR 632` | **CONFIRMED CONFLICT (`BUG-ACC-02`)**: VAT & COGS legs omitted in return handler |
| `FIN-06` | Order Line Permutation Invariance | `Total(OrderLines) == Total(Reversed(OrderLines))` within `0.05 VND` | **PASS** (Metamorphic oracle with exact voucher allocation) |
| `FIN-07` | Property-Based Financial & Stock Conservation | 100 seeded trials: `GrandTotal >= 0`, `Discount <= Gross`, `QtyAvailable == QtyOnHand - QtyReserved` | **PASS** (100/100 trials in `AdvancedTestingTechniquesEngine`) |
| `FIN-08` | Negative Input Rejection | `Qty > 0`, `UnitPrice >= 0`, `Discount >= 0`, `TaxRate IN [0, 0.30]` | **`BUG-FIN-01`** regression candidate active |

## 2. Rounding & Tolerance Policy
- All monetary arithmetic uses C# `decimal` (`MidpointRounding.AwayFromZero`).
- Tolerance operator `WithinTolerance` defaults to `0.01 VND` for rounding reconciliation and `0.00` (exact) for Double-Entry `Debit == Credit`.
