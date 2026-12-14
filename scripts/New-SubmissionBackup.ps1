[CmdletBinding()]
param()
# This workstation's existing test database is the only permitted source.
# All writes after BACKUP target new, uniquely named restored copies.
$ErrorActionPreference='Stop'
$projectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$runId=[Guid]::NewGuid().ToString('N')
$outputRoot=Join-Path $projectRoot ('artifacts/submission/database-'+$runId)
[void][IO.Directory]::CreateDirectory($outputRoot)
$demoDb='GiveAidDB_Submission_'+$runId
$checkDb='GiveAidDB_RestoreCheck_'+$runId
$sourceDb='GiveAidDB_Tests_20261102_dc397007'
@{DemoDatabase=$demoDb;RestoreCheckDatabase=$checkDb;Status='Started'} | ConvertTo-Json | Set-Content (Join-Path $outputRoot 'run.json') -Encoding UTF8
$sql=New-Object Data.SqlClient.SqlConnection('Server=localhost;Database=master;Integrated Security=True;Encrypt=True;TrustServerCertificate=True')
function Query([string]$text) {
    $cmd=$sql.CreateCommand();$cmd.CommandTimeout=180;$cmd.CommandText=$text
    $table=New-Object Data.DataTable
    $reader=$cmd.ExecuteReader()
    try {$table.Load($reader)} finally {$reader.Dispose();$cmd.Dispose()}
    return ,$table
}
function Execute([string]$text) {
    $cmd=$sql.CreateCommand();$cmd.CommandTimeout=180;$cmd.CommandText=$text
    try {[void]$cmd.ExecuteNonQuery()} finally {$cmd.Dispose()}
}
function Literal([string]$value) {return "N'"+$value.Replace("'","''")+"'"}
function AssertSchema([string]$database) {
    if($database -notmatch '^GiveAidDB_(Tests_20261102_dc397007|Submission_[a-f0-9]{32}|RestoreCheck_[a-f0-9]{32})$'){throw 'Unexpected database name.'}
    Execute @"
USE [$database];
IF (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0 AND name<>'__EFMigrationsHistory')<>16
 OR (SELECT COUNT(*) FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE t.is_ms_shipped=0 AND t.name<>'__EFMigrationsHistory')<>184
 OR (SELECT COUNT(*) FROM dbo.__EFMigrationsHistory)<>2
 OR NOT EXISTS(SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId='20261103102147_GuestDonations')
 OR EXISTS(SELECT 1 FROM sys.foreign_keys WHERE is_disabled=1 OR is_not_trusted=1)
 OR EXISTS(SELECT 1 FROM sys.check_constraints WHERE is_disabled=1 OR is_not_trusted=1)
 OR EXISTS(SELECT 1 FROM sys.foreign_keys WHERE parent_object_id=OBJECT_ID('dbo.Partners') OR referenced_object_id=OBJECT_ID('dbo.Partners'))
 THROW 51000,'Submission schema guard failed.',1;
USE master;
"@
}
function Backup([string]$database,[string]$path) {
    if(Test-Path -LiteralPath $path){throw 'Refuse to overwrite an existing backup.'}
    Execute ("BACKUP DATABASE [$database] TO DISK="+(Literal $path)+" WITH COPY_ONLY,CHECKSUM;")
    Execute ('RESTORE VERIFYONLY FROM DISK='+(Literal $path)+' WITH CHECKSUM;')
}
function RestoreNew([string]$database,[string]$path,[string]$dataRoot,[string]$logRoot) {
    if($database -notmatch '^GiveAidDB_(Submission|RestoreCheck)_[a-f0-9]{32}$'){throw 'Unsafe restore name.'}
    if((Query ("SELECT name FROM sys.databases WHERE name="+(Literal $database))).Rows.Count -ne 0){throw 'Restore target already exists. No REPLACE is allowed.'}
    $files=Query ('RESTORE FILELISTONLY FROM DISK='+(Literal $path)+';')
    if($files.Rows.Count -ne 2 -or @($files.Rows | Where-Object Type -eq 'D').Count -ne 1 -or @($files.Rows | Where-Object Type -eq 'L').Count -ne 1){throw 'Expected exactly one data and one log file.'}
    $moves=foreach($row in $files.Rows){
        $fileRoot=if($row.Type -eq 'D'){$dataRoot}else{$logRoot}
        $suffix=if($row.Type -eq 'D'){'.mdf'}else{'.ldf'}
        $target=Join-Path $fileRoot ($database+$suffix)
        if(Test-Path -LiteralPath $target){throw 'Restore file already exists; preserve it.'}
        'MOVE '+(Literal $row.LogicalName)+' TO '+(Literal $target)
    }
    Execute ("RESTORE DATABASE [$database] FROM DISK="+(Literal $path)+' WITH '+($moves -join ',')+',CHECKSUM,RECOVERY;')
    Execute ("DBCC CHECKDB ([$database]) WITH NO_INFOMSGS,ALL_ERRORMSGS;")
    AssertSchema $database
}
try {
    $sql.Open()
    # Grant the SQL service access only to this newly created artifact folder.
    # User-owned inherited permissions remain intact; no server/global ACL changes.
    $service=(Query "SELECT service_account FROM sys.dm_server_services WHERE servicename='SQL Server (MSSQLSERVER)'").Rows[0].service_account
    if($service -ne 'NT Service\MSSQLSERVER'){throw 'Unexpected SQL service account; review folder access before proceeding.'}
    $acl=Get-Acl -LiteralPath $outputRoot
    $rule=New-Object Security.AccessControl.FileSystemAccessRule($service,'Modify','ContainerInherit,ObjectInherit','None','Allow')
    [void]$acl.AddAccessRule($rule)
    Set-Acl -LiteralPath $outputRoot -AclObject $acl
    AssertSchema $sourceDb
    # Reject any data that might belong to a person or a concurrent QA workflow.
    Execute @"
USE [$sourceDb];
IF EXISTS(SELECT 1 FROM dbo.Donations) OR EXISTS(SELECT 1 FROM dbo.PaymentTransactions)
 OR EXISTS(SELECT 1 FROM dbo.ProgrammeUpdates) OR EXISTS(SELECT 1 FROM dbo.GalleryImages)
 OR EXISTS(SELECT 1 FROM dbo.ProgrammeRegistrations) OR EXISTS(SELECT 1 FROM dbo.Invitations)
 OR EXISTS(SELECT 1 FROM dbo.SupportQueries) OR EXISTS(SELECT 1 FROM dbo.QueryReplies)
 OR EXISTS(SELECT 1 FROM dbo.Users WHERE Email NOT LIKE 'qa07-%@example.invalid')
 OR (SELECT COUNT(*) FROM dbo.Ngos)<>2 OR (SELECT COUNT(*) FROM dbo.Causes)<>9
 OR (SELECT COUNT(*) FROM dbo.Programmes)<>2 OR (SELECT COUNT(*) FROM dbo.ContentPages)<>10
 OR (SELECT COUNT(*) FROM dbo.SiteSettings)<>1 OR EXISTS(SELECT 1 FROM dbo.Partners) OR EXISTS(SELECT 1 FROM dbo.TeamMembers)
 THROW 51000,'Test source is not an idle synthetic/reference-only baseline. Stop without changes.',1;
USE master;
"@
    $paths=(Query "SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath')) BackupRoot,CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultDataPath')) DataRoot,CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultLogPath')) LogRoot").Rows[0]
    $sourceBackup=Join-Path $outputRoot 'GiveAid_Source.bak'
    $demoBackup=Join-Path $outputRoot 'GiveAid_Demo.bak'
    Backup $sourceDb $sourceBackup
    RestoreNew $demoDb $sourceBackup $paths.DataRoot $paths.LogRoot
    # Only the new restored copy is sanitized; the source test admins are retained.
    Execute @"
USE [$demoDb];
IF DB_NAME()<>'$demoDb' OR EXISTS(SELECT 1 FROM dbo.Donations)
 OR EXISTS(SELECT 1 FROM dbo.Users WHERE Email NOT LIKE 'qa07-%@example.invalid')
 THROW 51000,'Clone sanitation guard failed.',1;
DELETE FROM dbo.Users;
USE master;
"@
    $random=[Security.Cryptography.RandomNumberGenerator]::Create()
    $bytes=New-Object byte[] 48
    try {$random.GetBytes($bytes);$password=[Convert]::ToBase64String($bytes)} finally {$random.Dispose();[Array]::Clear($bytes,0,$bytes.Length)}
    $settings=@{ConnectionStrings__GiveAid="Server=localhost;Database=$demoDb;Integrated Security=True;Encrypt=True;TrustServerCertificate=True";Database__SeedReferenceData='false';Email__Enabled='false';BootstrapAdmin__Email='admin@giveaid-demo.example.invalid';BootstrapAdmin__FullName='GIVE-AID Demo Admin';BootstrapAdmin__Password=$password}
    $saved=@{}
    try {
        foreach($name in $settings.Keys){$saved[$name]=[Environment]::GetEnvironmentVariable($name,'Process');[Environment]::SetEnvironmentVariable($name,$settings[$name],'Process')}
        Push-Location -LiteralPath $projectRoot
        try {
            & dotnet run --project backend/GiveAid.Api --no-build --no-restore --no-launch-profile -- --bootstrap-admin --environment Development
            if($LASTEXITCODE -ne 0){throw 'Demo bootstrap failed; preserve the restored copy for review.'}
        } finally {Pop-Location}
    } finally {foreach($name in $settings.Keys){[Environment]::SetEnvironmentVariable($name,$saved[$name],'Process')}}
    Backup $demoDb $demoBackup
    RestoreNew $checkDb $demoBackup $paths.DataRoot $paths.LogRoot
    $counts=Query @"
SELECT '$demoDb' DatabaseName,(SELECT COUNT(*) FROM [$demoDb].dbo.Users) Users,(SELECT COUNT(*) FROM [$demoDb].dbo.Ngos) Ngos,(SELECT COUNT(*) FROM [$demoDb].dbo.Causes) Causes,(SELECT COUNT(*) FROM [$demoDb].dbo.Programmes) Programmes,(SELECT COUNT(*) FROM [$demoDb].dbo.Donations) Donations
UNION ALL SELECT '$checkDb',(SELECT COUNT(*) FROM [$checkDb].dbo.Users),(SELECT COUNT(*) FROM [$checkDb].dbo.Ngos),(SELECT COUNT(*) FROM [$checkDb].dbo.Causes),(SELECT COUNT(*) FROM [$checkDb].dbo.Programmes),(SELECT COUNT(*) FROM [$checkDb].dbo.Donations)
"@
    foreach($row in $counts.Rows){if($row.Users -ne 1 -or $row.Ngos -ne 2 -or $row.Causes -ne 9 -or $row.Programmes -ne 2 -or $row.Donations -ne 0){throw 'Restored demo counts differ from expected baseline.'}}
    $backupFile=Join-Path $outputRoot 'GiveAid_Demo.bak'
    # SQL writes into the scoped workspace artifact folder, already readable by its owner.
    if(-not (Test-Path -LiteralPath $backupFile)){throw 'Verified backup file is missing.'}
    $evidence=[ordered]@{CreatedAt=(Get-Date).ToString('o');SourceDatabase=$sourceDb;DemoDatabase=$demoDb;RestoreCheckDatabase=$checkDb;BackupFile=$backupFile;Sha256=(Get-FileHash -LiteralPath $backupFile -Algorithm SHA256).Hash;CopyOnly=$true;Checksum=$true;VerifyOnly=$true;FullRestore=$true;CheckDb=$true;BusinessTables=16;BusinessColumns=184;Users=1;Donations=0;UploadedFiles=0;ExistingDatabasesPreserved=$true}
    $evidence | ConvertTo-Json | Set-Content (Join-Path $outputRoot 'backup-verification.json') -Encoding UTF8
    @"
# Demo access — local/submission only

Use only with the included GiveAid_Demo.bak restored into a NEW database.
Email: admin@giveaid-demo.example.invalid
Password: $password
SQL uses Windows Authentication; there is no SQL password in this package.
Do not reuse this synthetic demo credential in production.
Guest checkout needs no account. Register a separate User through /register for account history.
JWT signing keys are not packaged; initialize your own local key as described in README.
"@ | Set-Content (Join-Path $outputRoot 'DEMO_ACCESS.local.md') -Encoding UTF8
    $password=$null
    Write-Output ('Verified demo backup: '+$backupFile)
    Write-Output ('Full restore + DBCC CHECKDB passed: '+$checkDb)
    Write-Output 'Existing development/test databases were not changed; restored copies are retained for review.'
} finally {$sql.Dispose()}
