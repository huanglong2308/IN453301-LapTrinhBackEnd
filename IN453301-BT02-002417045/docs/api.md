# Thiết kế REST API — EduHub mini

## 2.1. Bảng thiết kế các endpoint cho `registrations`

Tất cả URI sử dụng danh từ số nhiều, không chứa động từ; tiền tố phiên bản là `/api/v1`.

| Chức năng | Method | URI | Request Body | Mã thành công | Các mã lỗi có thể gặp |
| :--- | :--- | :--- | :--- | :--- | :--- |
| Xem danh sách đăng ký của một khoá học | `GET` | `/api/v1/courses/{courseId}/registrations` | *(không có)* | `200 OK` | `400 Bad Request` (`courseId` không hợp lệ), `404 Not Found` (khoá học không tồn tại), `500 Internal Server Error` |
| Tạo đăng ký | `POST` | `/api/v1/courses/{courseId}/registrations` | `{ "memberId": 3 }` | `201 Created` | `400 Bad Request` (dữ liệu đầu vào không hợp lệ), `404 Not Found` (khoá học hoặc thành viên không tồn tại), `409 Conflict` (trùng đăng ký hoặc khoá học đã đủ sĩ số), `500 Internal Server Error` |
| Xác nhận đăng ký | `PATCH` | `/api/v1/registrations/{registrationId}` | `{ "status": "confirmed" }` | `200 OK` | `400 Bad Request` (trạng thái gửi lên không hợp lệ), `404 Not Found` (phiếu đăng ký không tồn tại), `409 Conflict` (không thể xác nhận phiếu đã huỷ hoặc khoá học đã đủ sĩ số), `500 Internal Server Error` |
| Huỷ đăng ký | `DELETE` | `/api/v1/registrations/{registrationId}` | *(không có)* | `204 No Content` | `400 Bad Request` (`registrationId` không hợp lệ), `404 Not Found` (phiếu đăng ký không tồn tại), `409 Conflict` (phiếu đã được huỷ trước đó), `500 Internal Server Error` |

> **Ghi chú:**
> - Với chức năng **Xác nhận đăng ký**, dùng `PATCH` lên tài nguyên `/api/v1/registrations/{registrationId}` với payload `{ "status": "confirmed" }` để giữ URI thuần danh từ, không dùng động từ như `/confirm`.
> - Với chức năng **Huỷ đăng ký**, dùng `DELETE` lên tài nguyên `/api/v1/registrations/{registrationId}` (hệ thống chuyển trạng thái phiếu sang `cancelled` — *soft cancel* — và trả về `204 No Content`).

---

## 2.2. JSON Request & Response mẫu cho chức năng tạo đăng ký

### Request mẫu

```http
POST /api/v1/courses/2/registrations HTTP/1.1
Host: localhost:5000
Content-Type: application/json

{
  "memberId": 3
}
```

### Response thành công (`201 Created`)

```http
HTTP/1.1 201 Created
Content-Type: application/json; charset=utf-8
Location: /api/v1/registrations/7

{
  "id": 7,
  "memberId": 3,
  "courseId": 2,
  "status": "pending"
}
```

### Response lỗi trùng đăng ký (`409 Conflict` — RFC 9457 Problem Details)

```http
HTTP/1.1 409 Conflict
Content-Type: application/problem+json; charset=utf-8

{
  "type": "https://eduhub.example.com/problems/duplicate-registration",
  "title": "Duplicate Registration",
  "status": 409,
  "detail": "Member 3 is already registered for course 2.",
  "instance": "/api/v1/courses/2/registrations"
}
```
