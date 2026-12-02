# ADR-004: Allowlisted Runner Adapter Registry & Non-Arbitrary Execution

- **Status**: Accepted (2026-11-27)
- **Context**: Executing automated test runners (dotnet test, HTTP, SQL, Playwright, k6) from an API/Worker introduces severe RCE, command-injection, SSRF, and SQL-mutation risks if arbitrary commands or queries are accepted from callers or AI assistants.
- **Decision**: Every runner implements `IRunnerAdapter` and must be statically registered in `AllowlistedRunnerRegistry`. Process arguments are passed strictly via `ProcessStartInfo.ArgumentList` (no shell interpretation), paths are canonicalized inside repo/artifact roots, Scenario DSL actions are validated against a closed action whitelist, and SQL assertions allow strictly parameterized read-only `SELECT` templates.
- **Consequences**: Eliminates command injection, path traversal, and accidental DB mutations from test definitions or AI-generated drafts.
