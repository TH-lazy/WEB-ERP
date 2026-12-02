# ApiGateway — Service & Database Overview (`SVC-GATEWAY`)

## 1. Service Overview
- **Service ID:** `SVC-GATEWAY` | **Port:** `:5100` | **Project:** `API/API_GATEWAY/ApiGateway/ApiGateway.csproj`
- **Công nghệ:** .NET 8 / Custom Reverse Proxy + Round-Robin LB + SlidingWindowRateLimiter | **Trạng thái xác minh:** `VERIFIED_SOURCE`

## 2. Business Responsibility
Cổng vào duy nhất (port 5100) điều tuyến tới 9 cụm Microservices theo URL prefix, cân bằng tải Round-Robin kèm Passive Health Circuit (20s), giới hạn tốc độ theo IP (180 req/phút chung, 20 req/phút login), chèn OWASP headers, giới hạn body 15MB và chặn tuyệt đối truy cập bên ngoài vào /api/events & */events/* (HTTP 403).

## 3. Bounded Context
Edge Routing, Rate Limiting, Security Headers & Internal Event Route Isolation

## 4. Database Overview · 5. Provider · 6. DbContext · 7. Schema Inventory · 8. Table Inventory
_Not Applicable — `ApiGateway` là dịch vụ Stateless Reverse Proxy, không sở hữu cơ sở dữ liệu quan hệ._
