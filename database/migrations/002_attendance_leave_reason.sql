-- =====================================================================
-- 002_attendance_leave_reason.sql
-- Adds dbo.Attendance.LeftReason so automatic checkouts can be told apart
-- from checkouts made by tapping a card.
--   'scan' = staff tapped the card to leave
--   'auto' = system closed the visit 24 hours after entry
--   NULL   = visit still open
--
--   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 002_attendance_leave_reason.sql
-- Safe to run more than once. Requires 001_initial_schema.sql.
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

IF COL_LENGTH(N'dbo.Attendance', N'LeftReason') IS NULL
BEGIN
    ALTER TABLE dbo.Attendance ADD LeftReason VARCHAR(8) NULL;
END
GO

-- Visits closed before this migration were closed by a card tap.
UPDATE dbo.Attendance SET LeftReason = 'scan'
WHERE LeftAtUtc IS NOT NULL AND LeftReason IS NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Attendance_LeftReason')
BEGIN
    ALTER TABLE dbo.Attendance ADD CONSTRAINT CK_Attendance_LeftReason CHECK (
        (LeftAtUtc IS NULL AND LeftReason IS NULL)
        OR (LeftAtUtc IS NOT NULL AND LeftReason IN ('scan', 'auto')));
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 2)
BEGIN
    INSERT INTO dbo.SchemaVersions (Version, Description)
    VALUES (2, N'Attendance.LeftReason: scan / auto checkout');
END
GO

SET NOEXEC OFF;
GO
