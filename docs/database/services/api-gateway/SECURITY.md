# ApiGateway — 26-29. Multi-Tenancy, Security, Audit & Cache

- **26. Multi-Tenancy:** Chuyển tiếp nguyên trạng JWT `Authorization` và header `X-Organization-Id` xuống downstream.
- **27. Security:** Chèn 4 OWASP headers (`X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy`, `Permissions-Policy`), giới hạn CORS localhost/127.0.0.1, chặn `/events` (403) và Rate Limiting theo IP.
- **28. Audit:** Ghi nhận `X-Correlation-Id` và metrics qua `UseErpMetrics("api-gateway")`.
- **29. Cache:** Not Applicable (không lưu cache dữ liệu nghiệp vụ).
