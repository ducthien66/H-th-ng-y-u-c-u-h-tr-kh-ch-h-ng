# Đề tài 07 - Hệ thống hỗ trợ yêu cầu khách hàng (.NET 10)

Hệ thống tiếp nhận, phân loại/gán xử lý tự động và gửi thông báo trạng thái theo thời gian thực cho yêu cầu hỗ trợ khách hàng, xây dựng trên **.NET 10 (C#)**, **RabbitMQ**, **EF Core (SQLite)** và **SignalR**.

## Kiến trúc hệ thống

```text
Client -> Support API -> RabbitMQ -> Assignment Worker -> Database (SQLite)
   ^                                        |
   | SignalR                                | Event (ticket.changed)
   +------ Notification Service <-----------+
```

## Cấu trúc Solution

- `src/Support.Contracts`: Enum (`TicketStatus`, `TicketPriority`), DTOs, Integration Events (`TicketCreatedEvent`, `TicketChangedEvent`, `TicketNotificationMessage`), hằng số RabbitMQ topology.
- `src/Support.Infrastructure`: EF Core `SupportDbContext` (`Tickets`, `TicketHistories`), rule engine phân loại/gán nhóm (`TicketAssignmentRuleEngine`), RabbitMQ publisher & base consumer (`RabbitMQ.Client`).
- `src/Support.Api`: REST API + OpenAPI/Swagger UI (`/swagger`) + giao diện web demo (`/`).
- `src/Support.AssignmentWorker`: Worker lắng nghe `ticket.created`, áp dụng quy tắc gán nhóm/nhân viên xử lý, cập nhật `Assigned`, ghi lịch sử và phát sự kiện `ticket.changed`.
- `src/Support.NotificationService`: SignalR Hub (`/hubs/notifications`) lắng nghe `ticket.changed` và đẩy thông báo realtime (`TicketUpdated`) tới client theo `user:{userId}`, `ticket:{ticketId}` và `all-tickets`.
- `tests/Support.Tests`: Bộ test xUnit kiểm tra rule engine, chuyển đổi trạng thái, API endpoints, lưu lịch sử, worker xử lý và SignalR notification realtime.

## API chính

- `POST /tickets`: Tạo yêu cầu hỗ trợ mới (`New`) và đẩy vào RabbitMQ.
- `GET /tickets`: Tra cứu danh sách yêu cầu (hỗ trợ lọc `status`, `priority`, `assignedGroup`, phân trang `page`, `pageSize`).
- `GET /tickets/{id}`: Xem chi tiết yêu cầu kèm lịch sử thay đổi (`histories`).
- `PATCH /tickets/{id}/status`: Cập nhật trạng thái (`New` -> `Assigned` / `InProgress` / `Resolved`), ghi lịch sử và phát sự kiện thay đổi.
- `GET /users/{userId}/tickets`: Tra cứu danh sách yêu cầu của một người dùng.

## Chạy nhanh

### Cách 1: Docker Compose (đầy đủ RabbitMQ + 3 service)

```bash
docker compose up --build
```

- Web Demo UI: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- SignalR Hub: `http://localhost:8081/hubs/notifications`
- RabbitMQ Management: `http://localhost:15672` (`guest` / `guest`)

### Cách 2: Chạy trực tiếp bằng .NET 10 CLI

Khởi động RabbitMQ (hoặc dùng `docker compose up -d rabbitmq`), sau đó chạy 3 terminal:

```bash
dotnet run --project src/Support.Api
dotnet run --project src/Support.AssignmentWorker
dotnet run --project src/Support.NotificationService
```

- Web Demo UI: `http://localhost:5100`
- SignalR Hub: `http://localhost:5200/hubs/notifications`

### Chạy test

```bash
dotnet test
```
