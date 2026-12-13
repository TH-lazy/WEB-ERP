# ADR-002: Fail-Closed Environment Guard Based on Actual Targets & Fingerprints

- **Status**: Accepted (2026-11-27)
- **Context**: Relying solely on an environment name string (e.g., someone labeling a production connection string as `"QA"`) risks catastrophic data corruption, oversell damage, or outage during load/security/chaos/destructive tests.
- **Decision**: Implement `EnvironmentGuard` in `ERP.QA.Domain` enforcing fail-closed validation on actual base URLs, SQL Server host/database targets, verified fingerprints, explicit `AllowedTestTypes`, and user execution permissions. Any unverified target or production pattern (`prod`, `production`, `live`, or protected shared `Shop_*` DB for writes) is hard-rejected before any runner initializes.
- **Consequences**: Prevents accidental destructive runs against real databases; requires explicit verification & allowlisting of isolated QA targets.
