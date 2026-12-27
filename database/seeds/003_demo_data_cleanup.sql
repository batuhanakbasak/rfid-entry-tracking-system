-- =====================================================================
-- 003_demo_data_cleanup.sql  --  removes ONLY what 002_demo_data.sql added
--
-- Demo rows are recognised by: offices named "Demo ...", their staff, and
-- cards whose UID starts with "DE". Real offices, staff, cards and visits
-- are not touched. Safe to run more than once.
--   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 003_demo_data_cleanup.sql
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

SET XACT_ABORT ON;
BEGIN TRANSACTION;

DECLARE @DemoOffices TABLE (OfficeId INT PRIMARY KEY);
INSERT INTO @DemoOffices SELECT OfficeId FROM dbo.Offices WHERE Name LIKE N'Demo %';

DECLARE @DemoStaff TABLE (StaffId INT PRIMARY KEY);
INSERT INTO @DemoStaff SELECT StaffId FROM dbo.Staff WHERE OfficeId IN (SELECT OfficeId FROM @DemoOffices);

IF OBJECT_ID(N'dbo.AttendanceAudit', N'U') IS NOT NULL
    DELETE FROM dbo.AttendanceAudit
    WHERE AttendanceId IN (SELECT AttendanceId FROM dbo.Attendance WHERE StaffId IN (SELECT StaffId FROM @DemoStaff));

DELETE FROM dbo.Attendance WHERE StaffId IN (SELECT StaffId FROM @DemoStaff);
DELETE FROM dbo.Cards      WHERE StaffId IN (SELECT StaffId FROM @DemoStaff) AND Uid LIKE 'DE%';
DELETE FROM dbo.Staff      WHERE StaffId IN (SELECT StaffId FROM @DemoStaff);
DELETE FROM dbo.Devices    WHERE OfficeId IN (SELECT OfficeId FROM @DemoOffices);
DELETE FROM dbo.Offices    WHERE OfficeId IN (SELECT OfficeId FROM @DemoOffices);

COMMIT TRANSACTION;
PRINT N'Demo data removed.';
GO

SET NOEXEC OFF;
GO
