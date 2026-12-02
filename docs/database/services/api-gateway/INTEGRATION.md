# ApiGateway — 21-25. Integration, API Dependencies, Events, Transactions & Concurrency

## 21. Cross-Service References & 22. API Data Dependencies
Điều tuyến HTTP tới 9 cụm Microservices theo `API/API_GATEWAY/ApiGateway/appsettings.json` (`Identity`, `Settings`, `Product`, `Order`, `Purchase`, `Crm`, `Inventory`, `Platform`, `Accounting`), luôn chuyển tiếp header `X-Correlation-Id` và gắn `X-Upstream-Node`.

## 23. Events · 24. Transactions · 25. Concurrency
- **23. Events:** Not Applicable (chặn route `/events` từ bên ngoài).
- **24. Transactions:** Not Applicable (Stateless proxy).
- **25. Concurrency:** Sử dụng `ConcurrentDictionary` cho `roundRobinCounters` và `unhealthyNodes`.
