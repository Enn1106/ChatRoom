-- CHẠY FILE NÀY MỘT LẦN trên database ĐÃ CÓ SẴN (đã chạy schema.sql trước đó) để thêm chỗ lưu ảnh.
-- Cách chạy: mở SSMS, kết nối vào SQL Server, mở file này, nhấn Execute (F5).
-- Chạy nhiều lần cũng không sao (script tự kiểm tra cột đã có chưa). Dữ liệu cũ được giữ nguyên.
-- Phải chạy xong TRƯỚC khi chạy lại server, nếu không server sẽ báo lỗi khi lưu tin nhắn.

USE chatroom;
GO

IF COL_LENGTH('dbo.messages', 'image') IS NULL
    ALTER TABLE dbo.messages ADD [image] VARBINARY(MAX) NULL;
GO

-- Kiểm tra: phải thấy một dòng tên cột "image"
SELECT COLUMN_NAME, DATA_TYPE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'messages' AND COLUMN_NAME = 'image';
GO
