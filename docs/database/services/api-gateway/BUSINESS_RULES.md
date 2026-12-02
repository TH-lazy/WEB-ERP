# ApiGateway — 16. Business Rules & 17. State Machine

## 16. Business Rules (Edge Gateway Rules)
1. **Internal Route Blocking (`ApiGateway/Program.cs:L103-L110`):** Chặn tuyệt đối mọi request từ bên ngoài có đường dẫn bắt đầu bằng `/api/events`, chứa `/events/` hoặc kết thúc bằng `/events` bằng HTTP `403 Forbidden` (`ERR_INTERNAL_ROUTE_BLOCKED`).
2. **Sliding Window Rate Limiting (`Program.cs:L24-L56`):** 180 req/phút/IP cho API chung; 20 req/phút/IP cho `/api/auth/login` (HTTP `429 Too Many Requests`).
3. **Request Body OOM Guard (`Program.cs:L123-L129`):** Giới hạn kích thước body tối đa 15 MB (`413 Payload Too Large`).
4. **Passive Health Circuit (`Program.cs:L132-L194`):** Tự động đánh dấu node downstream không khỏe trong 20 giây khi lỗi mạng và failover Round-Robin sang node kế tiếp.

## 17. State Machine
_Not Applicable — Stateless Reverse Proxy (chỉ có trạng thái bộ nhớ tạm Healthy/Unhealthy 20s cho từng destination node)._
