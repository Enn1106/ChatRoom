-- Run in SSMS while connected to the Database Engine.
-- Create C:\SQLBackups first, and grant the SQL Server service account write access to it.
-- The script creates a timestamped COPY_ONLY backup and verifies the resulting backup set.

DECLARE @Timestamp CHAR(15) =
    CONVERT(CHAR(8), GETDATE(), 112) + '_' + REPLACE(CONVERT(CHAR(8), GETDATE(), 108), ':', '');
DECLARE @BackupFile NVARCHAR(4000) = N'C:\SQLBackups\chatroom_' + @Timestamp + N'.bak';

BACKUP DATABASE [chatroom]
TO DISK = @BackupFile
WITH COPY_ONLY, CHECKSUM, STATS = 10;

RESTORE VERIFYONLY
FROM DISK = @BackupFile
WITH CHECKSUM;

PRINT N'Backup verified: ' + @BackupFile;
