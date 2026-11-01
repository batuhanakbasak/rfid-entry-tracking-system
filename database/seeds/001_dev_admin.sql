-- =====================================================================
-- 001_dev_admin.sql  --  DEVELOPMENT / TEST ONLY
--
-- Creates ONE application admin so the team can log in to the desktop app
-- while developing and testing features. This is an application account
-- (row in dbo.Admins), NOT a SQL Server login.
--
--   username: test_admin
--   password: TestAdmin123!      (fake, public on purpose)
--
-- Only the hash is stored. Algorithm: PBKDF2-SHA256, 600000 iterations,
-- 16-byte salt, 32-byte hash. The login code must verify the same way.
--
-- NEVER run this against a real / production database.
-- Requires 001_initial_schema.sql to be applied first.
-- Safe to run more than once (does nothing if test_admin already exists).
--   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 001_dev_admin.sql
-- =====================================================================

SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
GO

-- Safety guard: refuse to run in the wrong database.
IF DB_NAME() <> N'RfidEntryTracking'
BEGIN
    RAISERROR(N'Wrong database. Connect to RfidEntryTracking first.', 16, 1);
    SET NOEXEC ON;
END
GO

IF NOT EXISTS (SELECT 1 FROM dbo.Admins WHERE Username = N'test_admin')
BEGIN
    INSERT INTO dbo.Admins
        (FirstName, LastName, Username,
         PasswordHash, PasswordSalt, PasswordAlgorithm, PasswordWorkFactor)
    VALUES
        (N'Test', N'Admin', N'test_admin',
         0xB25E060DC21B5021D86A5BEF89A28EBA3E8781CF98A8F40DC435EBA62A41E8F2,
         0x0FA893B52EA3E857B62DA3F49C484A6B,
         'PBKDF2-SHA256', 600000);
END
GO

SET NOEXEC OFF;
GO
