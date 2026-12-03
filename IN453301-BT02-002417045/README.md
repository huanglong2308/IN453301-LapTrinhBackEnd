# IN453301 — Bài tập 02: EduHub mini (PostgreSQL & REST API)

- **Họ và tên:** Bùi Huỳnh Nhãn
- **MSSV:** 002417045
- **Học phần:** Lập trình Back End (`IN4533`)
- **Lớp học phần:** `2026-HK1-IN453301-LT Back End` (`IN453301`)
- **Kho lưu trữ GitHub:** `https://github.com/huanglong2308/IN453301-LapTrinhBackEnd`

---

## Cấu trúc thư mục

```text
IN453301-BT02-002417045/
├── sql/
│   ├── 01-schema.sql      # Tạo bảng members, courses, registrations và các ràng buộc
│   ├── 02-seed.sql        # Dữ liệu mẫu (5 thành viên, 4 khoá học, 6 phiếu đăng ký)
│   └── 03-queries.sql     # 3 truy vấn JOIN / GROUP BY theo yêu cầu
├── docs/
│   ├── api.md             # Bảng thiết kế REST API và JSON mẫu (RFC 9457)
│   ├── requests.md        # Bộ lệnh curl kiểm thử API
│   └── images/            # Ảnh chụp màn hình kết nối PostgreSQL & gọi thử API
├── src/                   # ASP.NET Core Minimal API (.NET + Npgsql)
└── README.md
```

---

## 1. Cài đặt và kết nối PostgreSQL

> **Lưu ý khi nộp bài:** Chọn **một** trong các cách dưới đây để cài/khởi tạo PostgreSQL, ghi lại cách bạn đã thực hiện vào mục này, kết nối thành công bằng `psql` (hoặc pgAdmin / DBeaver) và lưu ảnh chụp màn hình vào `docs/images/`.

### Cách A: Cài đặt trực tiếp trên Windows
1. Tải bộ cài PostgreSQL tại <https://www.postgresql.org/download/windows/> và cài đặt (ghi nhớ mật khẩu tài khoản `postgres`, cổng mặc định `5432`).
2. Thêm thư mục `bin` (ví dụ `C:\Program Files\PostgreSQL\17\bin`) vào biến môi trường `PATH`.
3. Tạo database `eduhub` và kiểm tra kết nối:
   ```bash
   psql -U postgres -c "CREATE DATABASE eduhub;"
   psql -U postgres -d eduhub
   ```

### Cách B: Dùng Docker (nếu máy có Docker)
```bash
docker run --name eduhub-pg -e POSTGRES_PASSWORD=postgres -e POSTGRES_DB=eduhub -p 5432:5432 -d postgres:16
docker exec -it eduhub-pg psql -U postgres -d eduhub
```

### Cách C: Dịch vụ PostgreSQL trực tuyến (Neon / Supabase)
1. Tạo project miễn phí trên Neon (<https://neon.tech>) hoặc Supabase (<https://supabase.com>).
2. Lấy chuỗi kết nối PostgreSQL và kết nối thử bằng `psql "<CONNECTION_STRING>"`.

---

## 2. Khởi tạo cơ sở dữ liệu và chạy truy vấn SQL

Chạy lần lượt 3 tệp SQL từ thư mục gốc của bài tập:

```bash
psql -U postgres -d eduhub -f sql/01-schema.sql
psql -U postgres -d eduhub -f sql/02-seed.sql
psql -U postgres -d eduhub -f sql/03-queries.sql
```

*(Nếu dùng dịch vụ trực tuyến, thay `-U postgres -d eduhub` bằng chuỗi kết nối `"<CONNECTION_STRING>"`.)*

---

## 3. Chạy ASP.NET Core Minimal API và kiểm thử bằng `curl`

### Cấu hình chuỗi kết nối (không đưa mật khẩu lên GitHub)

Thiết lập biến môi trường trước khi chạy (thay `YOUR_PASSWORD` bằng mật khẩu PostgreSQL thực tế của bạn):

- **PowerShell:**
  ```powershell
  $env:ConnectionStrings__DefaultConnection = "Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=YOUR_PASSWORD"
  ```
- **Bash / macOS / Linux:**
  ```bash
  export ConnectionStrings__DefaultConnection="Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=YOUR_PASSWORD"
  ```

Hoặc dùng `dotnet user-secrets` trong thư mục `src/`:
```bash
dotnet user-secrets init --project src
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=eduhub;Username=postgres;Password=YOUR_PASSWORD" --project src
```

### Khởi chạy API

```bash
dotnet run --project src
```

API sẽ lắng nghe tại `http://localhost:5000`.

### Kiểm thử bằng `curl`

Thực hiện các lệnh trong [`docs/requests.md`](docs/requests.md) ở một cửa sổ terminal khác, sau đó chụp ảnh kết quả gọi thử lưu vào thư mục `docs/images/`.
