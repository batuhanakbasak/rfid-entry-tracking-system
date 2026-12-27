-- =====================================================================
-- 002_demo_data.sql  --  DEMO / PRESENTATION ONLY
--
-- Adds realistic sample data so every screen has something to show:
--   3 demo offices, 8 demo staff, 8 demo cards, 6 days of attendance history
--   (verified card taps, one manual correction, two unverified AUTO_OUT visits)
--   and 3 people who are "inside" right now.
--
-- It NEVER deletes or changes existing rows. Everything it adds is recognisable:
--   offices : name starts with "Demo "
--   staff   : in a "Demo " office
--   cards   : UID starts with "DE" (e.g. DE000001)
-- Remove it again with 003_demo_data_cleanup.sql.
--
-- Safe to run more than once (does nothing if the demo data already exists).
-- Requires 001, 002 and 003 (migrations) to be applied. Never run on real data.
--   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 002_demo_data.sql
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

IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 3)
BEGIN
    RAISERROR(N'Apply migration 003_attendance_manual_audit.sql first.', 16, 1);
    SET NOEXEC ON;
END
GO

IF EXISTS (SELECT 1 FROM dbo.Offices WHERE Name = N'Demo Headquarters')
BEGIN
    PRINT N'Demo data already present - nothing to do.';
    SET NOEXEC ON;
END
GO

SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- ---- Offices -------------------------------------------------------
INSERT INTO dbo.Offices (Name) VALUES (N'Demo Headquarters'), (N'Demo Laboratory'), (N'Demo Library');

DECLARE @HQ  INT = (SELECT OfficeId FROM dbo.Offices WHERE Name = N'Demo Headquarters');
DECLARE @LAB INT = (SELECT OfficeId FROM dbo.Offices WHERE Name = N'Demo Laboratory');
DECLARE @LIB INT = (SELECT OfficeId FROM dbo.Offices WHERE Name = N'Demo Library');

-- ---- Devices (the app uses one USB reader row per office) ----------
INSERT INTO dbo.Devices (ChipId, OfficeId, Name)
SELECT v.ChipId, v.OfficeId, N'USB Reader'
FROM (VALUES ('USB-OFFICE-' + CAST(@HQ AS VARCHAR(10)), @HQ),
             ('USB-OFFICE-' + CAST(@LAB AS VARCHAR(10)), @LAB),
             ('USB-OFFICE-' + CAST(@LIB AS VARCHAR(10)), @LIB)) AS v(ChipId, OfficeId)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Devices d WHERE d.ChipId = v.ChipId);

-- ---- Staff and cards ------------------------------------------------
DECLARE @People TABLE (N INT, FirstName NVARCHAR(80), LastName NVARCHAR(80), OfficeId INT, Uid VARCHAR(20));
INSERT INTO @People VALUES
 (1, N'Ayse',   N'Yilmaz',  @HQ,  'DE000001'),
 (2, N'Mehmet', N'Kaya',    @HQ,  'DE000002'),
 (3, N'Zeynep', N'Demir',   @HQ,  'DE000003'),
 (4, N'Can',    N'Arslan',  @LAB, 'DE000004'),
 (5, N'Elif',   N'Sahin',   @LAB, 'DE000005'),
 (6, N'Burak',  N'Celik',   @LAB, 'DE000006'),
 (7, N'Selin',  N'Aydin',   @LIB, 'DE000007'),
 (8, N'Emre',   N'Koc',     @LIB, 'DE000008');

INSERT INTO dbo.Staff (FirstName, LastName, OfficeId)
SELECT FirstName, LastName, OfficeId FROM @People ORDER BY N;

INSERT INTO dbo.Cards (Uid, StaffId)
SELECT p.Uid, s.StaffId
FROM @People p
JOIN dbo.Staff s ON s.FirstName = p.FirstName AND s.LastName = p.LastName AND s.OfficeId = p.OfficeId;

-- ---- Attendance history: previous 6 days ----------------------------
-- Times are "local time" converted to UTC with the server's own offset.
DECLARE @OffsetMin INT = DATEDIFF(MINUTE, SYSUTCDATETIME(), SYSDATETIME());
DECLARE @LocalToday DATETIME2(3) = CAST(CAST(SYSDATETIME() AS DATE) AS DATETIME2(3));

;WITH Days AS (SELECT 1 AS D UNION ALL SELECT 2 UNION ALL SELECT 3 UNION ALL SELECT 4 UNION ALL SELECT 5 UNION ALL SELECT 6),
Visits AS (
    SELECT s.StaffId, s.OfficeId, p.N, d.D,
           -- arrival between 08:00 and 09:20, stay between 7h30 and 9h10: different for everyone
           DATEADD(MINUTE, 480 + ((p.N * 11 + d.D * 7) % 80), DATEADD(DAY, -d.D, @LocalToday)) AS LocalIn,
           450 + ((p.N * 13 + d.D * 17) % 100) AS StayMinutes
    FROM @People p
    JOIN dbo.Staff s ON s.FirstName = p.FirstName AND s.LastName = p.LastName AND s.OfficeId = p.OfficeId
    CROSS JOIN Days d
    WHERE DATENAME(WEEKDAY, DATEADD(DAY, -d.D, @LocalToday)) NOT IN (N'Saturday', N'Sunday', N'Cumartesi', N'Pazar')
)
INSERT INTO dbo.Attendance (StaffId, OfficeId, DeviceId, EnteredAtUtc, LeftAtUtc, LeftReason)
SELECT v.StaffId, v.OfficeId, dev.DeviceId,
       DATEADD(MINUTE, -@OffsetMin, v.LocalIn),
       DATEADD(MINUTE, -@OffsetMin, DATEADD(MINUTE, v.StayMinutes, v.LocalIn)),
       'scan'
FROM Visits v
JOIN dbo.Devices dev ON dev.ChipId = 'USB-OFFICE-' + CAST(v.OfficeId AS VARCHAR(10));

-- ---- Two unverified AUTO_OUT visits (forgot to tap out) -------------
-- Replace the 'scan' visit of that day, because the auto visit covers 24 hours.
DECLARE @Forgot TABLE (N INT, D INT);
INSERT INTO @Forgot VALUES (2, 3), (5, 2);   -- Mehmet 3 days ago, Elif 2 days ago

DELETE a
FROM dbo.Attendance a
JOIN dbo.Staff s ON s.StaffId = a.StaffId
JOIN @People p ON p.FirstName = s.FirstName AND p.LastName = s.LastName AND p.OfficeId = s.OfficeId
JOIN @Forgot f ON f.N = p.N
WHERE CAST(DATEADD(MINUTE, @OffsetMin, a.EnteredAtUtc) AS DATE) = CAST(DATEADD(DAY, -f.D, @LocalToday) AS DATE)
  AND a.LeftReason = 'scan';

INSERT INTO dbo.Attendance (StaffId, OfficeId, DeviceId, EnteredAtUtc, LeftAtUtc, LeftReason)
SELECT s.StaffId, s.OfficeId, dev.DeviceId,
       DATEADD(MINUTE, -@OffsetMin, DATEADD(MINUTE, 515, DATEADD(DAY, -f.D, @LocalToday))),
       DATEADD(HOUR, 24, DATEADD(MINUTE, -@OffsetMin, DATEADD(MINUTE, 515, DATEADD(DAY, -f.D, @LocalToday)))),
       'auto'
FROM @Forgot f
JOIN @People p ON p.N = f.N
JOIN dbo.Staff s ON s.FirstName = p.FirstName AND s.LastName = p.LastName AND s.OfficeId = p.OfficeId
JOIN dbo.Devices dev ON dev.ChipId = 'USB-OFFICE-' + CAST(s.OfficeId AS VARCHAR(10));

-- ---- One manual correction (with audit trail) ------------------------
-- Zeynep forgot to tap out 4 days ago; the admin set the real exit time.
DECLARE @AdminId INT = (SELECT TOP 1 AdminId FROM dbo.Admins ORDER BY AdminId);
IF @AdminId IS NOT NULL
BEGIN
    DECLARE @Fix BIGINT, @FixIn DATETIME2(3);
    SELECT TOP 1 @Fix = a.AttendanceId, @FixIn = a.EnteredAtUtc
    FROM dbo.Attendance a
    JOIN dbo.Staff s ON s.StaffId = a.StaffId AND s.FirstName = N'Zeynep' AND s.LastName = N'Demir'
    WHERE a.LeftReason = 'scan'
    ORDER BY a.EnteredAtUtc DESC;

    IF @Fix IS NOT NULL
    BEGIN
        DECLARE @OldLeft DATETIME2(3) = (SELECT LeftAtUtc FROM dbo.Attendance WHERE AttendanceId = @Fix);
        DECLARE @NewLeft DATETIME2(3) = DATEADD(MINUTE, 495, @FixIn);   -- 8h15 after entry
        UPDATE dbo.Attendance
        SET LeftAtUtc = @NewLeft, LeftReason = 'manual',
            Note = N'Forgot to tap out; exit time confirmed with the supervisor.',
            ClosedByAdminId = @AdminId
        WHERE AttendanceId = @Fix;
        INSERT INTO dbo.AttendanceAudit (AttendanceId, AdminId, Action, OldLeftAtUtc, OldLeftReason, NewLeftAtUtc, NewLeftReason, Note)
        VALUES (@Fix, @AdminId, 'correct_auto', @OldLeft, 'scan', @NewLeft, 'manual',
                N'Forgot to tap out; exit time confirmed with the supervisor.');
    END
END

-- ---- Three people inside right now ----------------------------------
-- Entered 1h20, 3h05 and 5h40 ago (at least the start of today is not required).
DECLARE @Inside TABLE (N INT, MinutesAgo INT);
INSERT INTO @Inside VALUES (1, 80), (4, 185), (7, 340);

INSERT INTO dbo.Attendance (StaffId, OfficeId, DeviceId, EnteredAtUtc)
SELECT s.StaffId, s.OfficeId, dev.DeviceId, DATEADD(MINUTE, -i.MinutesAgo, SYSUTCDATETIME())
FROM @Inside i
JOIN @People p ON p.N = i.N
JOIN dbo.Staff s ON s.FirstName = p.FirstName AND s.LastName = p.LastName AND s.OfficeId = p.OfficeId
JOIN dbo.Devices dev ON dev.ChipId = 'USB-OFFICE-' + CAST(s.OfficeId AS VARCHAR(10))
WHERE NOT EXISTS (SELECT 1 FROM dbo.Attendance a WHERE a.StaffId = s.StaffId AND a.LeftAtUtc IS NULL);

COMMIT TRANSACTION;
PRINT N'Demo data added.';
GO

SET NOEXEC OFF;
GO
