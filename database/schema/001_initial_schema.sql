-- =====================================================================
  -- 001_initial_schema.sql
  -- Initial schema for RfidEntryTracking (SQL Server 2022 Express, 16.x)
  --
  -- Assumes the database RfidEntryTracking ALREADY EXISTS.
  -- Run it while connected to that database, for example:
  --   sqlcmd -S <server> -d RfidEntryTracking -I -b -i 001_initial_schema.sql
  -- Safe to run more than once (every object is created only if missing).
  -- =====================================================================

SET QUOTED_IDENTIFIER ON;   -- required by the filtered index below
SET ANSI_NULLS ON;
GO

  -- Safety guard: refuse to create tables in the wrong database (e.g. master).
IF DB_NAME() <> N'RfidEntryTracking'
BEGIN
    RAISERROR(N'Wrong database. Connect to RfidEntryTracking first.', 16, 1);
    SET NOEXEC ON;
END
GO

  -- ---------------------------------------------------------------------
  -- SchemaVersions: records which scripts were applied to this database
  -- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SchemaVersions
    (
        Version      INT           NOT NULL,
        Description  NVARCHAR(200) NOT NULL,
        AppliedAtUtc DATETIME2(3)  NOT NULL
            CONSTRAINT DF_SchemaVersions_AppliedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_SchemaVersions PRIMARY KEY (Version)
    );
END
GO

  -- ---------------------------------------------------------------------
  -- Offices
  -- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Offices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Offices
    (
        OfficeId INT IDENTITY(1,1) NOT NULL,
        Name     NVARCHAR(120)     NOT NULL,
        Status   VARCHAR(8)        NOT NULL
            CONSTRAINT DF_Offices_Status DEFAULT 'active',
        CONSTRAINT PK_Offices        PRIMARY KEY (OfficeId),
        CONSTRAINT UQ_Offices_Name   UNIQUE (Name),
        CONSTRAINT CK_Offices_Status CHECK (Status IN ('active', 'inactive'))
    );
END
GO

-- ---------------------------------------------------------------------
-- Staff: the people whose entries/exits are tracked (they only tap a card)
-- Each staff member belongs to exactly one office.
  -- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Staff', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Staff
    (
        StaffId   INT IDENTITY(1,1) NOT NULL,
        FirstName NVARCHAR(80)      NOT NULL,
        LastName  NVARCHAR(80)      NOT NULL,
        OfficeId  INT               NOT NULL,
        Status    VARCHAR(8)        NOT NULL
            CONSTRAINT DF_Staff_Status DEFAULT 'active',
        CONSTRAINT PK_Staff        PRIMARY KEY (StaffId),
        CONSTRAINT FK_Staff_Offices FOREIGN KEY (OfficeId)
            REFERENCES dbo.Offices (OfficeId),
        CONSTRAINT CK_Staff_Status CHECK (Status IN ('active', 'inactive'))
    );
END
GO

  -- ---------------------------------------------------------------------
  -- Cards: a staff member can own several cards; a card has one owner
  -- Uid is uppercase hex without spaces, 8 / 14 / 20 characters (4/7/10 bytes)
  -- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Cards', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Cards
    (
        CardId        INT IDENTITY(1,1) NOT NULL,
        Uid           VARCHAR(20)       NOT NULL,
        StaffId       INT               NOT NULL,
        Status        VARCHAR(8)        NOT NULL
            CONSTRAINT DF_Cards_Status DEFAULT 'active',
        AssignedAtUtc DATETIME2(3)      NOT NULL
            CONSTRAINT DF_Cards_AssignedAtUtc DEFAULT SYSUTCDATETIME(),
        CONSTRAINT PK_Cards         PRIMARY KEY (CardId),
        CONSTRAINT UQ_Cards_Uid     UNIQUE (Uid),
        CONSTRAINT FK_Cards_Staff   FOREIGN KEY (StaffId)
            REFERENCES dbo.Staff (StaffId),
        CONSTRAINT CK_Cards_Status  CHECK (Status IN ('active', 'inactive')),
        CONSTRAINT CK_Cards_Uid     CHECK (
            LEN(Uid) IN (8, 14, 20)
            AND Uid COLLATE Latin1_General_BIN2 NOT LIKE '%[^0-9A-F]%')
    );
END
GO

-- ---------------------------------------------------------------------
-- Devices: one row per physical reader; ChipId comes from the ESP8266
-- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Devices', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Devices
    (
        DeviceId INT IDENTITY(1,1) NOT NULL,
        ChipId   VARCHAR(32)       NOT NULL,
        OfficeId INT               NOT NULL,
        Name     NVARCHAR(80)      NOT NULL,
        Status   VARCHAR(8)        NOT NULL
            CONSTRAINT DF_Devices_Status DEFAULT 'active',
        CONSTRAINT PK_Devices          PRIMARY KEY (DeviceId),
        CONSTRAINT UQ_Devices_ChipId   UNIQUE (ChipId),
        CONSTRAINT FK_Devices_Offices  FOREIGN KEY (OfficeId)
            REFERENCES dbo.Offices (OfficeId),
        CONSTRAINT CK_Devices_Status   CHECK (Status IN ('active', 'inactive'))
    );
END
GO

  -- ---------------------------------------------------------------------
  -- Attendance: one row per visit. LeftAtUtc IS NULL means "inside right now".
  -- OfficeId is copied from the staff member at entry time, so history stays
  -- correct if the staff member is moved to another office later.
  -- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Attendance', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Attendance
    (
        AttendanceId BIGINT IDENTITY(1,1) NOT NULL,
        StaffId      INT                  NOT NULL,
        OfficeId     INT                  NOT NULL,
        DeviceId     INT                  NOT NULL,
        EnteredAtUtc DATETIME2(3)         NOT NULL
            CONSTRAINT DF_Attendance_EnteredAtUtc DEFAULT SYSUTCDATETIME(),
        LeftAtUtc    DATETIME2(3)         NULL,
        CONSTRAINT PK_Attendance         PRIMARY KEY (AttendanceId),
        CONSTRAINT FK_Attendance_Staff   FOREIGN KEY (StaffId)
            REFERENCES dbo.Staff (StaffId),
        CONSTRAINT FK_Attendance_Offices FOREIGN KEY (OfficeId)
            REFERENCES dbo.Offices (OfficeId),
        CONSTRAINT FK_Attendance_Devices FOREIGN KEY (DeviceId)
            REFERENCES dbo.Devices (DeviceId),
        CONSTRAINT CK_Attendance_Times   CHECK (
        LeftAtUtc IS NULL OR LeftAtUtc >= EnteredAtUtc)
    );
END
GO

  -- A staff member can have at most ONE open visit (LeftAtUtc IS NULL).
IF NOT EXISTS (SELECT 1 FROM sys.indexes
                WHERE name = N'UX_Attendance_OpenStaff'
                AND object_id = OBJECT_ID(N'dbo.Attendance'))
BEGIN
    CREATE UNIQUE INDEX UX_Attendance_OpenStaff
        ON dbo.Attendance (StaffId)
        WHERE LeftAtUtc IS NULL;
END
GO

-- Speeds up per-office / per-period reports.
IF NOT EXISTS (SELECT 1 FROM sys.indexes
                WHERE name = N'IX_Attendance_Office_Entered'
                AND object_id = OBJECT_ID(N'dbo.Attendance'))
BEGIN
    CREATE INDEX IX_Attendance_Office_Entered
        ON dbo.Attendance (OfficeId, EnteredAtUtc)
        INCLUDE (StaffId, LeftAtUtc);
END
GO

  -- ---------------------------------------------------------------------
  -- Admins: people who log in to the desktop app with a password.
  -- The password itself is NEVER stored, only hash + salt (computed by the app).
  -- ---------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Admins', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Admins
    (
        AdminId            INT IDENTITY(1,1) NOT NULL,
        FirstName          NVARCHAR(80)      NOT NULL,
        LastName           NVARCHAR(80)      NOT NULL,
        Username           NVARCHAR(64)      NOT NULL,
        PasswordHash       VARBINARY(256)    NOT NULL,
        PasswordSalt       VARBINARY(64)     NOT NULL,
        PasswordAlgorithm  VARCHAR(32)       NOT NULL,
        PasswordWorkFactor INT               NOT NULL,
        Status             VARCHAR(8)        NOT NULL
            CONSTRAINT DF_Admins_Status DEFAULT 'active',
        CreatedAtUtc       DATETIME2(3)      NOT NULL
            CONSTRAINT DF_Admins_CreatedAtUtc DEFAULT SYSUTCDATETIME(),
          CONSTRAINT PK_Admins          PRIMARY KEY (AdminId),
          CONSTRAINT UQ_Admins_Username UNIQUE (Username),
          CONSTRAINT CK_Admins_Status   CHECK (Status IN ('active', 'inactive')),
          CONSTRAINT CK_Admins_WorkFactor CHECK (PasswordWorkFactor > 0)
      );
  END
  GO

  -- ---------------------------------------------------------------------
  -- Record that this script has been applied
  -- ---------------------------------------------------------------------
  IF NOT EXISTS (SELECT 1 FROM dbo.SchemaVersions WHERE Version = 1)
  BEGIN
      INSERT INTO dbo.SchemaVersions (Version, Description)
      VALUES (1, N'Initial schema: Offices, Staff, Cards, Devices, Attendance, Admins');
  END
  GO

  SET NOEXEC OFF;   -- re-enable execution if the guard above switched it off
  GO