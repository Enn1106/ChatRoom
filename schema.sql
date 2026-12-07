-- Chạy file này bằng SQL Server Management Studio (SSMS) hoặc Visual Studio (SQL Server Object Explorer).
-- Có thể chạy lại để bổ sung các cột/bảng mới; các bảng và dữ liệu đang có sẽ được giữ nguyên.
-- hoặc dòng lệnh:  sqlcmd -S localhost\SQLEXPRESS -E -i schema.sql
-- Tài khoản admin và phòng General được SERVER tự tạo ở lần chạy đầu tiên.

IF DB_ID(N'chatroom') IS NULL
    CREATE DATABASE chatroom;
GO

USE chatroom;
GO

IF OBJECT_ID(N'dbo.users', N'U') IS NULL
CREATE TABLE dbo.users (
    id            INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    username      NVARCHAR(32)  NOT NULL,
    password_hash VARCHAR(100)  NOT NULL,
    [role]        VARCHAR(10)   NOT NULL
                  CONSTRAINT df_users_role DEFAULT 'user'
                  CONSTRAINT ck_users_role CHECK ([role] IN ('user','moderator','admin')),
    is_banned     BIT           NOT NULL CONSTRAINT df_users_banned DEFAULT 0,
    banned_until  DATETIME2     NULL,       -- giờ UTC; NULL = ban vĩnh viễn nếu is_banned = 1
    muted_until   DATETIME2     NULL,       -- giờ UTC; NULL hoặc đã qua = không bị mute
    created_at    DATETIME2     NOT NULL,   -- giờ UTC
    CONSTRAINT uq_users_username UNIQUE (username)
);
GO

-- Migration cho database chatroom đã được tạo bằng phiên bản schema cũ.
IF COL_LENGTH(N'dbo.users', N'banned_until') IS NULL
    ALTER TABLE dbo.users ADD banned_until DATETIME2 NULL;
GO

IF OBJECT_ID(N'dbo.audit_log', N'U') IS NULL
CREATE TABLE dbo.audit_log (
    id              BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    actor_user_id   INT           NOT NULL,
    actor_username  NVARCHAR(32)  NOT NULL,
    action          VARCHAR(16)   NOT NULL,
    target_user_id  INT           NULL,
    target_username NVARCHAR(32)  NULL,
    details         NVARCHAR(500) NULL,
    created_at      DATETIME2     NOT NULL
                    CONSTRAINT df_audit_log_created_at DEFAULT SYSUTCDATETIME()
);
GO

IF OBJECT_ID(N'dbo.rooms', N'U') IS NULL
CREATE TABLE dbo.rooms (
    id          INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    name        NVARCHAR(32) NOT NULL,
    created_by  INT          NULL,
    created_at  DATETIME2    NOT NULL,      -- giờ UTC
    CONSTRAINT uq_rooms_name UNIQUE (name),
    CONSTRAINT fk_rooms_user FOREIGN KEY (created_by)
        REFERENCES dbo.users(id) ON DELETE SET NULL
);
GO

-- Lưu ý: khóa ngoại user_id để NO ACTION (không CASCADE) vì SQL Server không cho
-- hai đường CASCADE từ users tới messages (báo lỗi "multiple cascade paths").
IF OBJECT_ID(N'dbo.messages', N'U') IS NULL
CREATE TABLE dbo.messages (
    id       BIGINT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    room_id  INT           NOT NULL,
    user_id  INT           NOT NULL,
    content  NVARCHAR(MAX) NOT NULL,
    sent_at  DATETIME2     NOT NULL,        -- giờ UTC
    CONSTRAINT fk_messages_room FOREIGN KEY (room_id)
        REFERENCES dbo.rooms(id) ON DELETE CASCADE,
    CONSTRAINT fk_messages_user FOREIGN KEY (user_id)
        REFERENCES dbo.users(id)
);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.messages') AND name = N'idx_messages_room_time')
    CREATE INDEX idx_messages_room_time ON dbo.messages (room_id, sent_at);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.messages') AND name = N'idx_messages_room_id_id')
    CREATE INDEX idx_messages_room_id_id ON dbo.messages (room_id, id);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.audit_log') AND name = N'idx_audit_log_created_at')
    CREATE INDEX idx_audit_log_created_at ON dbo.audit_log (created_at DESC);
GO
