# Kịch bản kiểm thử quyền ChatRoom

## Thiết lập

Trước khi chạy phiên bản server này, mở `schema.sql` trong SSMS, kết nối `localhost\SQLEXPRESS` bằng Windows Authentication và chạy toàn bộ script trên database `chatroom`. Script thêm `banned_until` và `audit_log` cho database cũ, không xóa dữ liệu hiện có.

Chạy các ca trên database thử nghiệm, không dùng tài khoản thật của nhóm làm mục tiêu kiểm thử. Tạo các tài khoản riêng cho `user`, `moderator` và `admin`; tạo một tài khoản `user` khác làm mục tiêu để kiểm tra thao tác quản trị. Dùng một phòng thử nghiệm riêng ngoài `General` khi kiểm tra xóa phòng. Có thể dùng `BAN|user|1` để ban một phút; `BAN|user` vẫn là ban vĩnh viễn.

Quy ước mã phản hồi:

- `OK|...`: lệnh được chấp nhận.
- `ERR|200|...`: không đủ quyền hoặc không được phép quản lý mục tiêu.
- `ERR|...`: sai định dạng, không tìm thấy mục tiêu/phòng, hoặc điều kiện nghiệp vụ không đạt.
- `PONG`: phản hồi `PING`.

## Ma trận quyền

| Lệnh / nhóm lệnh | User: kết quả mong đợi | Moderator: kết quả mong đợi | Admin: kết quả mong đợi | Kết quả thật |
|---|---|---|---|---|
| `PING` | `PONG` (kể cả chưa đăng nhập) | `PONG` | `PONG` | Chưa chạy |
| `REGISTER`, `LOGIN` | Chỉ dùng khi chưa đăng nhập; dữ liệu hợp lệ được chấp nhận | Tương tự | Tương tự | Chưa chạy |
| `LOGOUT` | `OK`, kết nối đóng | `OK`, kết nối đóng | `OK`, kết nối đóng | Chưa chạy |
| `MSG`, `JOIN`, `LEAVE`, `ROOMS`, `USERS`, `HISTORY` | Được phép khi thỏa điều kiện phòng; `MSG` bị từ chối nếu đang mute | Tương tự | Tương tự | Chưa chạy |
| `CREATEROOM`, `DELROOM` | `ERR 200` | `ERR 200` | Được phép với tên/phòng hợp lệ; không được xóa `General` | Chưa chạy |
| `KICK`, `MUTE`, `UNMUTE` | `ERR 200` | Được phép với mục tiêu cấp thấp hơn | Được phép với mục tiêu cấp thấp hơn | Chưa chạy |
| `BAN`, `UNBAN`, `SETROLE` | `ERR 200` | `ERR 200` | Được phép với mục tiêu cấp thấp hơn | Chưa chạy |
| Quản lý tài khoản cùng cấp/cấp cao hơn hoặc tự quản lý | Bị từ chối | Bị từ chối | Bị từ chối; chỉ được quản lý tài khoản cấp thấp hơn | Chưa chạy; báo Long để đồng bộ quy tắc `BAN`/`SETROLE` |

## Ca kiểm thử quản trị và DB

| Ca | Kết quả thật để ghi |
|---|---|
| A1 | **Đạt:** tài khoản `user` gửi 8 lệnh quản trị đều nhận `ERR\|200\|Bạn không đủ quyền`; dữ liệu test không bị thay đổi. |
| A2 | **Đạt:** `moderator` thực hiện được `MUTE`, `UNMUTE`, `KICK` lên user cấp thấp hơn. Lần `KICK` đầu trả `ERR\|400` vì user offline; chạy lại khi user online thì thành công. Audit đã ghi đủ 3 thao tác. |
| A3 | **Đạt:** `moderator` gửi `CREATEROOM`, `DELROOM`, `BAN`, `UNBAN`, `SETROLE` đều nhận `ERR\|200`. |
| A4 | **Đạt:** admin tạo và xóa `permission_admin_0712` thành công; truy vấn xác nhận phòng đã bị xóa. Admin xóa `General` bị từ chối. |
| A5 | **Đạt:** admin `MUTE`/`UNMUTE` thành công; audit có bản ghi. Tài khoản test sau đó không còn mute. |
| A6 | **Đạt:** Thử ban có thời hạn 2 phút và đăng nhập thành công sau khi hết hạn. |
| A7 | **Đạt:** ban vĩnh viễn thành công; đăng nhập khi đang ban bị từ chối. Unban thành công và tài khoản đăng nhập lại được; audit có `BAN`/`UNBAN`. |
| A8 | **Đạt:** `SETROLE` từ `user` sang `moderator`, rồi trả về `user`, đều nhận `OK`; audit ghi cả hai lần. Role cuối trong DB là `user`. |
| A9 | **Đạt:** admin tự `SETROLE` hoặc tự `BAN` đều nhận `ERR\|200`; xóa phòng mặc định `General` cũng bị chặn. |
| D1 | **Đạt:** trang đầu có 3 tin, trang cũ hơn có 2 tin; không trùng tin và thứ tự ID đúng. |
| D2 | **Đạt:** xóa ID tồn tại trả true; xóa lại cùng ID trả false. |
| D3 | **Đạt:** audit ghi các thao tác quản trị; SSMS đã xác nhận các dòng `KICK`, `MUTE`, `UNMUTE`, `BAN`, `UNBAN`, `SETROLE`. |
| D4 | **Đạt:** backup thành công, `RESTORE VERIFYONLY` báo file backup hợp lệ. File: `C:\SQLBackups\chatroom_20261207_072737.bak`. |

## Ghi nhận lần chạy

Đã thực hiện các ca A1–A9 và D1–D4 trên database thử nghiệm `chatroom`; kết quả thực tế được ghi ở các hàng tương ứng. Những lệnh trong ma trận quyền chưa được thử riêng vẫn giữ trạng thái “Chưa chạy”.

Để xem các thao tác moderation đã ghi vào bảng audit:

```sql
SELECT TOP (100) created_at, actor_username, action, target_username, details
FROM dbo.audit_log
ORDER BY id DESC;
```
