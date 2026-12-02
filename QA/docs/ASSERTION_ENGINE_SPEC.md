# ERP ELITE — Advanced Assertion Engine Specification (v3.0)

> **Implementation**: `QA/src/ERP.QA.Domain/Services/AdvancedAssertionAndPayloadEngines.cs`
> **API Endpoints**: `POST /api/qa/advanced/assertions/evaluate`, `GET /api/qa/advanced/assertions`
> **SQL Table & SP**: `qae.AssertionResults`, `qae.usp_AssertionResult_Record`

## 1. Strict Verdict Semantics (`ComputeOverallVerdict`)
1. **Empty assertion list** -> `BLOCKED` (`NO ASSERTION — NO VALIDATION`).
2. **ANY mandatory assertion `FAIL`** -> Overall Verdict = `FAIL` (even if `V01_HTTP` is `200 PASS`!).
3. **ANY mandatory assertion `NOT_RUN` / `BLOCKED` / `SKIPPED`** -> Overall Verdict = `BLOCKED`.
4. **ANY mandatory assertion `ERROR`** -> Overall Verdict = `ERROR`.
5. **ALL mandatory assertions `PASS`** -> Overall Verdict = `PASS`.

## 2. All 33 Supported Assertion Operators (`AssertionOperator`)
| # | Operator | Semantics |
|---|---|---|
| 1 | `Equals` | Case-insensitive string or exact decimal equality |
| 2 | `NotEquals` | Inverse of `Equals` |
| 3 | `GreaterThan` | `actual > expected` (decimal) |
| 4 | `GreaterThanOrEqual` | `actual >= expected` |
| 5 | `LessThan` | `actual < expected` |
| 6 | `LessThanOrEqual` | `actual <= expected` |
| 7 | `Between` | `expected <= actual <= secondaryExpected` |
| 8 | `Contains` | Substring match (case-insensitive) |
| 9 | `NotContains` | Substring absence |
| 10 | `IsNull` | `actual == null` |
| 11 | `NotNull` | `actual != null` |
| 12 | `IsEmpty` | Null, whitespace, or 0-item collection |
| 13 | `NotEmpty` | Non-null, non-blank, non-empty collection |
| 14 | `MatchesRegex` | Timeout-bounded regex (`200ms` ReDoS guard) |
| 15 | `JsonPathEquals` | Dot-path JSON extraction & comparison |
| 16 | `SchemaValid` | Verifies JSON object contains all required keys |
| 17 | `RowCount` | Exact SQL row count match |
| 18 | `Exists` | Boolean true or count > 0 |
| 19 | `NotExists` | Boolean false or count == 0 |
| 20 | `NoDuplicate` | Count == 0 or distinct set cardinality equals list count |
| 21 | `NoOrphan` | Orphan count == 0 |
| 22 | `SumEquals` | Decimal sum matches expected within `0.01` |
| 23 | `SetEquals` | Unordered set equality (case-insensitive) |
| 24 | `BeforeAfterDelta` | `(after - before) == expectedDelta` |
| 25 | `WithinTolerance` | `Abs(actual - expected) <= tolerance` (default `0.01`) |
| 26 | `EventuallyEquals` | Polled via `EvaluateEventuallyAsync(timeout, pollInterval)` — zero fixed sleep |
| 27 | `StateTransitionValid` | Entity transition validity flag |
| 28 | `EventOccurred` | Event flag true or event count >= 1 |
| 29 | `EventEffectOnce` | Idempotent event application count == 1 |
| 30 | `FinancialBalance` | TT200 double-entry `Debit == Credit >= 0` (tuple, `dr:cr` string, or `JournalLineCheck[]`) |
| 31 | `InventoryConservation` | `QtyOnHand >= 0 && QtyReserved >= 0 && QtyReserved <= QtyOnHand && QtyAvailable == QtyOnHand - QtyReserved` |
| 32 | `TenantIsolation` | Boolean true or leaked cross-tenant row count == 0 |
| 33 | `NoUnexpectedSideEffects` | Side-effect count == 0 |

## 3. Recorded Assertion Schema (`DetailedAssertionResult`)
Every evaluated assertion stores: `AssertionId`, `TestRunId`, `TestCaseId`, `ValidationCategory`, `Target`, `Operator`, `ExpectedValue`, `ActualValue`, `Status`, `IsMandatory`, `DurationMs`, `EvidenceReference`, `FailureMessage`, `EvaluatedAtUtc`.
