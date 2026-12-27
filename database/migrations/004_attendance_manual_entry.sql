-- =====================================================================
-- 004_attendance_manual_entry.sql
-- Manual entry support (an admin records a visit the person forgot to tap in for).
-- Backward compatible: only ADDS a column and loosens two audit columns. No data is changed.
--
--   Attendance.EnteredManually   1 = the entry was recorded by an admin, 0 = card tap (default)
--   AttendanceAudit.Action       also allows 'manual_entry'
--   AttendanceAudit.NewEnteredAtUtc  the entry time an admin recorded
--   AttendanceAudit.NewLeftAtUtc / NewLeftReason  may be NULL (a manual entry without an exit)
--
--   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 004_attendance_manual_entry.sql
-- Safe to run more than once. Requires 001, 002 and 003.
-- =====================================================================

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

IF DB_NAME() <> N'RfidEntryTracking'
BEGIN
    RAISERROR(N'Wrong database. Connect to RfidEntryTracking first.', 16, 1);
    SET NOEXEC ON;
END
GO

IF OBJECT_ID(N'dbo.AttendanceAudit', N'U') IS NULL
BEGIN
    RAISERROR(N'Apply migration 003 first.', 16, 1);
    SET NOEXEC ON;
END
GO

IF COL_LENGTH(N'dbo.Attendance', N'EnteredManually') IS NULL
    ALTER TABLE dbo.Attendance ADD EnteredManually BIT NOT NULL
        CONSTRAINT DF_Attendance_EnteredManually DEFAULT 0;
GO

IF COL_LENGTH(N'dbo.AttendanceAudit', N'NewEnteredAtUtc') IS NULL
    ALTER TABLE dbo.AttendanceAudit ADD NewEnteredAtUtc DATETIME2(3) NULL;
GO

ALTER TABLE dbo.AttendanceAudit ALTER COLUMN NewLeftAtUtc DATETIME2(3) NULL;
GO
ALTER TABLE dbo.AttendanceAudit ALTER COLUMN NewLeftReason VARCHAR(8) NULL;
GO

IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_AttendanceAudit_Action')
    ALTER TABLE dbo.AttendanceAudit DROP CONSTRAINT CK_AttendanceAudit_Action;
GO

ALTER TABLE dbo.AttendanceAudit ADD CONSTRAINT CK_AttendanceAudit_Action
    CHECK (Action IN ('manual_close', 'correct_auto', 'manual_entry'));
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 4)
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description)
    VALUES (4, N'Attendance manual entry: EnteredManually, audit action manual_entry');
END
GO

SET NOEXEC OFF;
GO
