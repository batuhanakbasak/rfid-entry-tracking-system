<#
.SYNOPSIS
    Creates / updates the RfidEntryTracking database on a SQL Server instance.

.DESCRIPTION
    - checks that sqlcmd exists and that the SQL Server instance can be reached,
    - creates the database if it does not exist (an existing database is never dropped),
    - applies schema/001 and every migration that is not yet recorded in dbo.SchemaVersions, in order,
    - creates the first administrator account ONLY if dbo.Admins is empty (an existing
      administrator and its password are never touched),
    - adds demo data only when -IncludeDemoData is given.

    The script is safe to run again: it only applies what is missing.

.PARAMETER Server
    SQL Server instance. Default: .\SQLEXPRESS

.PARAMETER Database
    Database name. Default: RfidEntryTracking (the name the application expects in App.config).
    Another name is only meant for trial runs; the application would then need a changed connection string.

.PARAMETER AdminUsername
.PARAMETER AdminPassword
    Credentials for the first administrator (password as SecureString, at least 8 characters).
    If omitted and no administrator exists, you are asked for them.

.PARAMETER UseDevAdmin
    Create the PUBLIC development account test_admin / TestAdmin123! instead (demo / development only).

.PARAMETER IncludeDemoData
    Also load database\seeds\002_demo_data.sql (fake "Demo ..." offices, staff, cards, visits).

.PARAMETER Yes
    Do not ask for confirmation before migrating an existing database.

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File database\setup_database.ps1

.EXAMPLE
    powershell -ExecutionPolicy Bypass -File database\setup_database.ps1 -Server ".\SQLEXPRESS" -UseDevAdmin -IncludeDemoData
#>
[CmdletBinding()]
param(
    [string]$Server = '.\SQLEXPRESS',
    [string]$Database = 'RfidEntryTracking',
    [string]$AdminUsername,
    [System.Security.SecureString]$AdminPassword,
    [switch]$UseDevAdmin,
    [switch]$IncludeDemoData,
    [switch]$Yes
)

$ErrorActionPreference = 'Stop'

$DefaultDatabase = 'RfidEntryTracking'
$Root = $PSScriptRoot
$Steps = @(
    @{ Version = 1; File = 'schema\001_initial_schema.sql';                 Name = '001 initial schema' },
    @{ Version = 2; File = 'migrations\002_attendance_leave_reason.sql';    Name = '002 attendance leave reason' },
    @{ Version = 3; File = 'migrations\003_attendance_manual_audit.sql';    Name = '003 manual close + audit' },
    @{ Version = 4; File = 'migrations\004_attendance_manual_entry.sql';    Name = '004 manual entry' }
)
$LatestVersion = ($Steps | ForEach-Object { $_.Version } | Measure-Object -Maximum).Maximum

class SetupException : System.Exception {
    SetupException([string]$message) : base($message) {}
}

function Stop-Setup([string]$message) {
    throw (New-Object SetupException($message))
}

function Write-Step([string]$text) { Write-Host ''; Write-Host "== $text" -ForegroundColor Cyan }
function Write-Ok([string]$text)   { Write-Host "   OK: $text" -ForegroundColor Green }
function Write-Note([string]$text) { Write-Host "   $text" }

# Runs sqlcmd and returns @{ ExitCode; Output } (output = text lines). Never throws on a SQL error.
function Invoke-Sqlcmd-Native([string[]]$arguments) {
    $previous = $ErrorActionPreference
    $ErrorActionPreference = 'Continue'
    try {
        $output = & sqlcmd @arguments 2>&1 | ForEach-Object { "$_" }
        $code = $LASTEXITCODE
    }
    finally { $ErrorActionPreference = $previous }
    return @{ ExitCode = $code; Output = @($output) }
}

function Invoke-Query([string]$db, [string]$query) {
    $result = Invoke-Sqlcmd-Native @('-S', $Server, '-d', $db, '-E', '-C', '-I', '-b', '-h', '-1', '-W', '-Q', "SET NOCOUNT ON; $query")
    return $result
}

function Get-Scalar([string]$db, [string]$query) {
    $result = Invoke-Query $db $query
    if ($result.ExitCode -ne 0) {
        Stop-Setup ("SQL query failed:`n" + ($result.Output -join "`n"))
    }
    $line = $result.Output | Where-Object { $_.Trim() -ne '' } | Select-Object -First 1
    if ($null -eq $line) { return '' }
    return $line.Trim()
}

# Runs a .sql file against the database. For a non-default database name the safety guard
# inside the scripts (IF DB_NAME() <> N'RfidEntryTracking') is pointed at that name in a temporary copy.
function Invoke-SqlFile([string]$db, [string]$path) {
    $fileToRun = $path
    $temp = $null
    if ($db -ne $DefaultDatabase) {
        $text = [System.IO.File]::ReadAllText($path)
        $text = $text.Replace("N'$DefaultDatabase'", "N'$db'")
        $temp = Join-Path ([System.IO.Path]::GetTempPath()) ('rfid_setup_' + [Guid]::NewGuid().ToString('N') + '.sql')
        [System.IO.File]::WriteAllText($temp, $text, [System.Text.Encoding]::UTF8)
        $fileToRun = $temp
    }
    try {
        return Invoke-Sqlcmd-Native @('-S', $Server, '-d', $db, '-E', '-C', '-I', '-b', '-i', $fileToRun)
    }
    finally {
        if ($temp -and (Test-Path $temp)) { Remove-Item $temp -Force }
    }
}

function Convert-ToHex([byte[]]$bytes) {
    return '0x' + (($bytes | ForEach-Object { $_.ToString('X2') }) -join '')
}

function Read-NewAdminCredentials {
    $name = $AdminUsername
    $secure = $AdminPassword

    if (-not $name -or -not $secure) {
        if (-not [Environment]::UserInteractive -or [Console]::IsInputRedirected) {
            return $null
        }
        Write-Note 'No administrator exists yet. Create the first one.'
        if (-not $name) {
            $name = Read-Host '   Administrator username (3-64 letters, digits, . _ -)'
        }
        if (-not $secure) {
            $first = Read-Host '   Password (at least 8 characters)' -AsSecureString
            $second = Read-Host '   Repeat password' -AsSecureString
            $a = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($first)
            $b = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($second)
            try {
                $same = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($a) -ceq [Runtime.InteropServices.Marshal]::PtrToStringBSTR($b)
            }
            finally {
                [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($a)
                [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($b)
            }
            if (-not $same) { Stop-Setup 'The two passwords do not match. Nothing was created; run the script again.' }
            $secure = $first
        }
    }
    return @{ Username = $name; Password = $secure }
}

function New-AdminInsertSql($username, [System.Security.SecureString]$password) {
    if ($username -notmatch '^[A-Za-z0-9_.-]{3,64}$') {
        Stop-Setup 'The username must be 3-64 characters: letters, digits, dot, underscore or hyphen.'
    }

    $bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($password)
    try {
        $plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr)
        if ($plain.Length -lt 8)   { Stop-Setup 'The password must be at least 8 characters.' }
        if ($plain.Length -gt 128) { Stop-Setup 'The password can be at most 128 characters.' }

        # Same scheme as the application: PBKDF2-SHA256, 600000 iterations, 16-byte salt, 32-byte hash.
        $salt = New-Object byte[] 16
        $rng = New-Object System.Security.Cryptography.RNGCryptoServiceProvider
        $rng.GetBytes($salt)
        $rng.Dispose()
        $kdf = New-Object System.Security.Cryptography.Rfc2898DeriveBytes($plain, $salt, 600000, [System.Security.Cryptography.HashAlgorithmName]::SHA256)
        try { $hash = $kdf.GetBytes(32) } finally { $kdf.Dispose() }
    }
    finally {
        [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr)
    }

    # Only the hash and salt go into the SQL text; the password itself never leaves this function.
    return "IF NOT EXISTS (SELECT 1 FROM dbo.Admins) " +
           "INSERT INTO dbo.Admins (FirstName, LastName, Username, PasswordHash, PasswordSalt, PasswordAlgorithm, PasswordWorkFactor) " +
           "VALUES (N'Administrator', N'Account', N'$username', $(Convert-ToHex $hash), $(Convert-ToHex $salt), 'PBKDF2-SHA256', 600000);"
}

try {
    Write-Host 'RfidEntryTracking database setup' -ForegroundColor White
    Write-Host "Server: $Server   Database: $Database"

    if ($Database -notmatch '^[A-Za-z0-9_]{1,100}$') {
        Stop-Setup 'The database name may only contain letters, digits and underscores.'
    }

    # ---- 1. sqlcmd and the SQL scripts --------------------------------------------------
    Write-Step '1. Checking requirements'
    if (-not (Get-Command sqlcmd -ErrorAction SilentlyContinue)) {
        Stop-Setup ("sqlcmd was not found. It is installed with SQL Server (Express) or can be downloaded as the " +
                    "'Microsoft ODBC Driver + sqlcmd command line utilities'. Install it, open a NEW terminal and run this script again.")
    }
    Write-Ok 'sqlcmd found'

    foreach ($step in $Steps) {
        $full = Join-Path $Root $step.File
        if (-not (Test-Path $full)) {
            Stop-Setup "Script file not found: $full`nRun this script from a complete copy of the repository (the 'database' folder with schema, migrations and seeds)."
        }
    }
    Write-Ok 'SQL script files found'

    # ---- 2. Connection ---------------------------------------------------------------------
    Write-Step '2. Connecting to SQL Server'
    $conn = Invoke-Query 'master' 'SELECT @@SERVERNAME'
    if ($conn.ExitCode -ne 0) {
        $detail = ($conn.Output -join "`n")
        $hint = "Check that: the SQL Server service is running (services.msc -> 'SQL Server ($($Server.Split('\')[-1]))'), " +
                "the instance name '$Server' is correct, and your Windows account may log in to the instance."
        if ($detail -match 'Unknown Option|Invalid argument|unrecognized') {
            $hint = "This sqlcmd is too old (it does not know the -C option). Install a current sqlcmd / ODBC driver."
        }
        Stop-Setup "Could not connect to '$Server'.`n$detail`n$hint"
    }
    Write-Ok ("connected to " + (Get-Scalar 'master' 'SELECT @@SERVERNAME'))

    # ---- 3. Database -----------------------------------------------------------------------
    Write-Step '3. Database'
    $exists = (Get-Scalar 'master' "SELECT CASE WHEN DB_ID(N'$Database') IS NULL THEN 0 ELSE 1 END") -eq '1'
    $applied = @()
    if ($exists) {
        Write-Ok "database '$Database' already exists - it is kept as it is"
        $hasVersions = (Get-Scalar $Database "SELECT CASE WHEN OBJECT_ID(N'dbo.SchemaVersions', N'U') IS NULL THEN 0 ELSE 1 END") -eq '1'
        if ($hasVersions) {
            $applied = @((Invoke-Query $Database 'SELECT Version FROM dbo.SchemaVersions ORDER BY Version').Output |
                Where-Object { $_.Trim() -match '^\d+$' } | ForEach-Object { [int]$_.Trim() })
        }
        else {
            $tables = [int](Get-Scalar $Database "SELECT COUNT(*) FROM sys.tables WHERE name <> N'sysdiagrams'")
            if ($tables -gt 0) {
                Stop-Setup ("Database '$Database' contains tables but no dbo.SchemaVersions table, so it was not created with these scripts. " +
                            "Nothing was changed. Use an empty database or a different name.")
            }
        }
    }
    else {
        $create = Invoke-Query 'master' "CREATE DATABASE [$Database] COLLATE Latin1_General_CI_AS"
        if ($create.ExitCode -ne 0) {
            Stop-Setup ("Could not create database '$Database'.`n" + ($create.Output -join "`n") +
                        "`nYour Windows account needs the 'dbcreator' server role (or create the database in SSMS and run this script again).")
        }
        Write-Ok "database '$Database' created"
    }

    # ---- 4. Schema and migrations ---------------------------------------------------------------
    Write-Step '4. Schema and migrations'
    if ($applied.Count -gt 0) { Write-Note ('Applied so far: ' + (($applied | Sort-Object) -join ', ')) }
    $pending = @($Steps | Where-Object { $applied -notcontains $_.Version })

    if ($pending.Count -eq 0) {
        Write-Ok "schema is up to date (version $LatestVersion)"
    }
    else {
        Write-Note ('Pending: ' + (($pending | ForEach-Object { $_.Name }) -join '; '))
        if ($exists -and -not $Yes) {
            Write-Host ''
            Write-Host '   This database already exists. Take a backup first, for example:' -ForegroundColor Yellow
            Write-Host "     sqlcmd -S $Server -E -C -Q ""BACKUP DATABASE [$Database] TO DISK = N'C:\Backup\$Database.bak' WITH COPY_ONLY, CHECKSUM, INIT""" -ForegroundColor Yellow
            $answer = $null
            try { $answer = Read-Host '   Apply the pending migrations now? (y/N)' } catch { }
            if (([string]$answer) -notmatch '^(y|yes)$') {
                Stop-Setup 'Cancelled. Nothing was changed. (Use -Yes to skip this question.)'
            }
        }

        foreach ($step in $pending) {
            Write-Note ("applying " + $step.Name + " ...")
            $run = Invoke-SqlFile $Database (Join-Path $Root $step.File)
            if ($run.ExitCode -ne 0) {
                Stop-Setup ("Applying '" + $step.File + "' failed:`n" + ($run.Output -join "`n") +
                            "`nNo data was deleted. The scripts can be run again safely: fix the problem above and start this script again.")
            }
            Write-Ok ($step.Name)
        }

        $latest = [int](Get-Scalar $Database 'SELECT ISNULL(MAX(Version), 0) FROM dbo.SchemaVersions')
        if ($latest -ne $LatestVersion) {
            Stop-Setup "After applying the scripts the schema version is $latest but $LatestVersion was expected. Check the output above."
        }
        Write-Ok "schema version is now $latest"
    }

    # ---- 5. First administrator ------------------------------------------------------------------
    Write-Step '5. Administrator account'
    $adminCount = [int](Get-Scalar $Database 'SELECT COUNT(*) FROM dbo.Admins')
    $adminPending = $false
    if ($adminCount -gt 0) {
        Write-Ok "an administrator already exists ($adminCount account(s)) - left unchanged"
    }
    elseif ($UseDevAdmin) {
        $seed = Invoke-SqlFile $Database (Join-Path $Root 'seeds\001_dev_admin.sql')
        if ($seed.ExitCode -ne 0) { Stop-Setup ("Creating the development administrator failed:`n" + ($seed.Output -join "`n")) }
        Write-Ok 'development administrator created: test_admin / TestAdmin123!'
        Write-Host '   WARNING: this password is public. Change it in the application (Dashboard > Change Password).' -ForegroundColor Yellow
    }
    else {
        $credentials = Read-NewAdminCredentials
        if ($null -eq $credentials) {
            $adminPending = $true
            Write-Host '   No administrator exists and no credentials were given (non-interactive run).' -ForegroundColor Yellow
            Write-Host '   Run again with -AdminUsername <name> -AdminPassword (Read-Host -AsSecureString), or with -UseDevAdmin for the public demo account.' -ForegroundColor Yellow
        }
        else {
            $insert = New-AdminInsertSql $credentials.Username $credentials.Password
            $result = Invoke-Query $Database $insert
            if ($result.ExitCode -ne 0) { Stop-Setup ("Creating the administrator failed:`n" + ($result.Output -join "`n")) }
            Write-Ok ("administrator '" + $credentials.Username + "' created")
        }
    }

    # ---- 6. Demo data (only on request) ---------------------------------------------------------
    if ($IncludeDemoData) {
        Write-Step '6. Demo data'
        $demo = Invoke-SqlFile $Database (Join-Path $Root 'seeds\002_demo_data.sql')
        if ($demo.ExitCode -ne 0) { Stop-Setup ("Loading the demo data failed:`n" + ($demo.Output -join "`n")) }
        Write-Ok 'demo data loaded (remove it later with database\seeds\003_demo_data_cleanup.sql)'
    }

    # ---- Done ---------------------------------------------------------------------------------------
    Write-Host ''
    if ($adminPending) {
        Write-Host 'Database is ready, but there is NO administrator yet - nobody can sign in.' -ForegroundColor Yellow
        exit 2
    }
    Write-Host 'Setup finished.' -ForegroundColor Green
    Write-Host "The application connects with the connection string 'RfidEntryTracking' in RfidEntryTracking.exe.config (default: Server=.\SQLEXPRESS;Database=RfidEntryTracking)."
    exit 0
}
catch [SetupException] {
    Write-Host ''
    Write-Host ('ERROR: ' + $_.Exception.Message) -ForegroundColor Red
    exit 1
}
catch {
    Write-Host ''
    Write-Host ('ERROR (unexpected): ' + $_.Exception.Message) -ForegroundColor Red
    Write-Host 'Nothing was deleted. The script can be run again.'
    exit 1
}
