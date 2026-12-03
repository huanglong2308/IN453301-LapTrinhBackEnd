# Kiểm thử API bằng `curl` — EduHub mini

Các lệnh dưới đây giả định ứng dụng chạy tại `http://localhost:5000` và cơ sở dữ liệu đã được khởi tạo bằng `sql/01-schema.sql` cùng `sql/02-seed.sql`.

---

## 1. Xem danh sách đăng ký của một khoá học (`200 OK`)

```bash
curl -i http://localhost:5000/api/v1/courses/2/registrations
```

- **Mã trạng thái dự kiến:** `200 OK`
- **Mô tả:** Trả về mảng JSON các phiếu đăng ký của khoá học có `id = 2`.

---

## 2. Tạo đăng ký mới (`201 Created`)

```bash
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 3}'
```

- **Mã trạng thái dự kiến:** `201 Created` (kèm header `Location: /api/v1/registrations/7` và body JSON có `"status": "pending"`).
- **Kiểm thử lỗi trùng đăng ký (chạy lại lệnh trên lần thứ 2):**
  - **Mã trạng thái dự kiến:** `409 Conflict` (`Content-Type: application/problem+json`, định dạng RFC 9457 Problem Details).

---

## 3. Xác nhận đăng ký (`200 OK`)

```bash
curl -i -X PATCH http://localhost:5000/api/v1/registrations/2 \
  -H "Content-Type: application/json" \
  -d '{"status": "confirmed"}'
```

- **Mã trạng thái dự kiến:** `200 OK`
- **Mô tả:** Cập nhật trạng thái của phiếu đăng ký `id = 2` từ `pending` sang `confirmed` và trả về thông tin phiếu sau khi cập nhật.

---

## 4. Huỷ đăng ký (`204 No Content`)

```bash
curl -i -X DELETE http://localhost:5000/api/v1/registrations/6
```

- **Mã trạng thái dự kiến:** `204 No Content`
- **Mô tả:** Chuyển trạng thái phiếu đăng ký `id = 6` sang `cancelled` và không trả về body.

---

## 5. Một số lệnh kiểm thử lỗi bổ sung (tuỳ chọn)

```bash
# Khoá học không tồn tại -> Dự kiến: 404 Not Found (application/problem+json)
curl -i http://localhost:5000/api/v1/courses/999/registrations

# Thành viên không tồn tại khi tạo đăng ký -> Dự kiến: 404 Not Found (application/problem+json)
curl -i -X POST http://localhost:5000/api/v1/courses/2/registrations \
  -H "Content-Type: application/json" \
  -d '{"memberId": 999}'
```
