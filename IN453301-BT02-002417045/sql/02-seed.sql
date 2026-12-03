-- sql/02-seed.sql
-- Dữ liệu mẫu: 5 thành viên (có thành viên chưa đăng ký), 4 khoá học, 6 phiếu đăng ký (đủ 3 trạng thái)

INSERT INTO members (full_name, email) VALUES
    ('Nguyễn Văn An', 'an.nguyen@example.com'),
    ('Trần Thị Bình', 'binh.tran@example.com'),
    ('Lê Minh Châu', 'chau.le@example.com'),
    ('Phạm Quốc Dũng', 'dung.pham@example.com'),
    ('Võ Hoàng Em', 'em.vo@example.com');

INSERT INTO courses (title, capacity) VALUES
    ('Nhập môn Lập trình Back End', 40),
    ('Cơ sở dữ liệu PostgreSQL', 35),
    ('Thiết kế RESTful API', 30),
    ('Kiểm thử phần mềm cơ bản', 25);

INSERT INTO registrations (member_id, course_id, status) VALUES
    (1, 1, 'confirmed'),
    (1, 2, 'pending'),
    (2, 1, 'confirmed'),
    (2, 3, 'cancelled'),
    (3, 1, 'confirmed'),
    (4, 2, 'pending');
