-- =====================================================================
-- 003_attendance_manual_audit.sql
-- Manual checkout / correction support. Backward compatible: only ADDS columns,
-- a table and widens one CHECK constraint. No data is deleted or changed.
--
--   Attendance.LeftReason  now also allows 'manual' (an admin closed or corrected the visit)
--   Attendance.Note        optional explanation written by the admin
--   Attendance.ClosedByAdminId  which admin did it
--   AttendanceAudit        one row per change: what it was before, what it is now, who, when.
--                          History is never overwritten silently.
--
-- Meaning of LeftReason after this migration:
--   'scan'   = staff tapped the card to leave          (verified time)
--   'manual' = an admin closed / corrected the visit   (verified time, see AttendanceAudit)
--   'auto'   = system closed it 24 h after entry       (NOT verified: needs review)
--   NULL     = visit still open
--
--   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 003_attendance_manual_audit.sql
-- Safe to run more than once. Requires 001 and 002.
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

IF COL_LENGTH(N'dbo.Attendance', N'Note') IS NULL
    ALTER TABLE dbo.Attendance ADD Note NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Attendance', N'ClosedByAdminId') IS NULL
    ALTER TABLE dbo.Attendance ADD ClosedByAdminId INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Attendance_ClosedByAdmin')
    ALTER TABLE dbo.Attendance ADD CONSTRAINT FK_Attendance_ClosedByAdmin
        FOREIGN KEY (ClosedByAdminId) REFERENCES dbo.Admins (AdminId);
GO

-- Widen the LeftReason rule: add 'manual'. Existing rows already satisfy the new rule.
IF EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Attendance_LeftReason')
    ALTER TABLE dbo.Attendance DROP CONSTRAINT CK_Attendance_LeftReason;
GO

ALTER TABLE dbo.Attendance ADD CONSTRAINT CK_Attendance_LeftReason CHECK (
    (LeftAtUtc IS NULL AND LeftReason IS NULL)
    OR (LeftAtUtc IS NOT NULL AND LeftReason IN ('scan', 'auto', 'manual')));
GO

IF OBJECT_ID(N'dbo.AttendanceAudit', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AttendanceAudit
    (
        AuditId       BIGINT IDENTITY(1,1) NOT NULL,
        AttendanceId  BIGINT        NOT NULL,
        ChangedAtUtc  DATETIME2(3)  NOT NULL
            CONSTRAINT DF_AttendanceAudit_ChangedAtUtc DEFAULT SYSUTCDATETIME(),
        AdminId       INT           NOT NULL,
        Action        VARCHAR(16)   NOT NULL,   -- manual_close | correct_auto
        OldLeftAtUtc  DATETIME2(3)  NULL,
        OldLeftReason VARCHAR(8)    NULL,
        NewLeftAtUtc  DATETIME2(3)  NOT NULL,
        NewLeftReason VARCHAR(8)    NOT NULL,
        Note          NVARCHAR(200) NULL,
        CONSTRAINT PK_AttendanceAudit PRIMARY KEY (AuditId),
        CONSTRAINT FK_AttendanceAudit_Attendance FOREIGN KEY (AttendanceId)
            REFERENCES dbo.Attendance (AttendanceId),
        CONSTRAINT FK_AttendanceAudit_Admins FOREIGN KEY (AdminId)
            REFERENCES dbo.Admins (AdminId),
        CONSTRAINT CK_AttendanceAudit_Action CHECK (Action IN ('manual_close', 'correct_auto'))
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = N'IX_AttendanceAudit_Attendance'
                 AND object_id = OBJECT_ID(N'dbo.AttendanceAudit'))
    CREATE INDEX IX_AttendanceAudit_Attendance ON dbo.AttendanceAudit (AttendanceId);
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 3)
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description)
    VALUES (3, N'Attendance manual close: LeftReason manual, Note, ClosedByAdminId, AttendanceAudit');
END
GO

SET NOEXEC OFF;
GO
