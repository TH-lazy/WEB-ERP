# TEST AUTHORING GUIDE — Writing Deterministic, Non-Fake Tests

## 1. Mandatory Quality Rules for Test Authors
1. **No Mock-Only Self-Tautologies**: Unit tests must invoke real production classes/methods; never re-implement the formula inside the test and assert `expected == expected`.
2. **Independent Expected Results**: Financial and business oracles must derive expected outcomes from accounting/business rules independently of the SUT implementation.
3. **Real Evidence**: Every automated run must attach verifiable machine output (`.trx`, HTTP transcript, SQL result snapshot, or oracle audit JSON).
4. **Traceability**: Every test case must specify `ModuleName`, `RequirementCode`, `Priority` (`P0`-`P3`), `RiskLevel`, and `ExpectedOutcome`.

## 2. Supported MVP Runner Adapter Configurations

### A. `xunit-dotnet`
Runs `dotnet test` on an allowlisted `.csproj` inside the workspace and parses the generated `.trx` XML.
```json
{
  "projectPath": "QA/automation/dotnet/ERP.QaAuditTests/ERP.QaAuditTests.csproj",
  "filter": ""
}
```
*Security*: Rejects `..` traversal, shell metacharacters (`;`, `&`, `|`, `` ` ``, `$`), and non-`.csproj` targets.

### B. `http-api-probe`
Executes read-only HTTP probe assertions against an allowlisted localhost/QA target URL.
```json
{
  "path": "/health",
  "method": "GET",
  "expectedStatus": 200,
  "requiredHeader": "X-Content-Type-Options",
  "bodyContains": "healthy"
}
```

### C. `financial-oracle`
Executes independent financial accuracy checks using `decimal` midpoint-away-from-zero rules:
- `gl_balance_check` — Verifies balanced double-entry ledger (`Sum(Debit) == Sum(Credit)`).
- `mwac_negative_cogs_check` — Verifies MWAC exact COGS computation and detects zero/null `UnitCostSnapshot` drift.
- `vat_voucher_proration_check` — Verifies proportional voucher discount allocation and VAT rounding.

### D. `sql-readonly-assertion`
Executes **allowlisted read-only SQL templates only** (zero arbitrary user SQL):
- `gl_unbalanced_journals` — Checks `Shop_AccountingDb.acc.JournalEntries` for unbalanced entries.
- `inventory_zero_avgcost_with_stock` — Checks `Shop_InventoryDb` for stocked rows with `AvgCost = 0`.
- `outbox_pending_backlog` — Counts stuck `Pending` messages in `Shop_InventoryDb.msg.OutboxMessages`.
- `order_null_unit_cost_snapshot` — Counts order lines missing `UnitCostSnapshot`.

## 3. Versioning & Immutability
Creating or updating a test case writes an immutable `TestCaseVersionRecord` snapshot so historical Test Runs always know the exact definition executed at that point in time.
