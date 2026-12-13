# ADR-003: Dual Persistence Strategy (`Shop_QaDb` 100% Stored Procedures + Local File Fallback)

- **Status**: Accepted (2026-11-27)
- **Context**: Project engineering standards mandate 100% Stored Procedures (Zero Inline T-SQL) for SQL Server data access. At the same time, during local/CI audit phases when Docker is offline and protected shared SQL Server must not be mutated without approval, the QA MVP still needs real end-to-end stateful persistence (never hardcoded/mocked KPIs).
- **Decision**: Provide full rerunnable DDL & 100% Stored Procedures for `Shop_QaDb` (`QA/sql/`) + `SqlQaRepository` (Dapper + `CommandType.StoredProcedure` only), alongside `JsonFileQaRepository` storing live state under `QA/artifacts/qa-state.json` when `QaStorage:Provider = JsonFile`.
- **Consequences**: Zero violations of project SQL standards, zero unauthorized mutations to protected shared SQL instance, and 100% real persistence out of the box with 1-config switch to SQL Server `Shop_QaDb`.
