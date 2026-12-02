# ADR-001: Modular Monolith Control Plane + Independent Execution Workers

- **Status**: Accepted (2026-11-27)
- **Context**: The QA platform covers 24 capabilities across catalog discovery, test management, orchestration, defects, evidence, and quality gates. Splitting into 10+ microservices prematurely would add deployment/debugging friction and operational overhead without immediate scaling benefit.
- **Decision**: Implement `ERP.QA.Api` as a cleanly layered Modular Monolith (`Domain`, `Contracts`, `Application`, `RunnerAdapters`, `Infrastructure`, `Api`) backed by bounded schemas in `Shop_QaDb`, paired with an independent `ERP.QA.Worker` executable for isolated/scalable runner execution.
- **Consequences**: Fast vertical slice delivery, single deployment unit for MVP, zero coupling to ERP production runtime, and clean seams to extract dedicated workers (e.g., Playwright/k6 nodes) when load justifies it.
