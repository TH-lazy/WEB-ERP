# ApiGateway — 34-39. Data Quality, Testing, Risks, Recommendations & References

- **34. Data Quality:** Not Applicable (không lưu trữ dữ liệu bền vững).
- **35. Database Testing:** Kiểm thử qua `ERP-API-GW-HEALTH` và `ERP-SEC-GW-001` (OWASP headers + chặn `/events`).
- **36. Risks & Technical Debt:** Cấu hình CORS hiện cố định `localhost`/`127.0.0.1`; Rate Limiter nằm in-memory nên không chia sẻ trạng thái khi scale nhiều node Gateway.
- **37. Improvement Recommendations:** Đưa cấu hình CORS domain vào `appsettings`/Env cho Production; chuyển Rate Limiting sang Redis khi chạy nhiều replica Gateway.
- **38. Source Code References:** `API/API_GATEWAY/ApiGateway/Program.cs`, `API/API_GATEWAY/ApiGateway/appsettings.json`.
- **39. Verification Status:** `VERIFIED_SOURCE`.
