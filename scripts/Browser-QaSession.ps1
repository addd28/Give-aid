param(
    [Parameter(Mandatory=$true)][ValidateSet('StartApi','Prepare','Cleanup')][string]$Mode,
    [string]$SessionFile,
    [switch]$EnableLocalEmail
)
$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$artifactRoot = [IO.Path]::GetFullPath((Join-Path $projectRoot 'artifacts\phase07-browser'))
if (-not $SessionFile) { $SessionFile = Join-Path $artifactRoot 'session.json' }
$SessionFile = [IO.Path]::GetFullPath($SessionFile)
if (-not $SessionFile.StartsWith($artifactRoot + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'QA session metadata must stay inside artifacts/phase07-browser.'
}
[IO.Directory]::CreateDirectory((Split-Path -Parent $SessionFile)) | Out-Null
if (-not (Test-Path -LiteralPath $SessionFile)) {
    if ($Mode -ne 'StartApi') { throw 'StartApi must create the QA session first.' }
    $tag = 'qa07-' + [Guid]::NewGuid().ToString('N')
    [ordered]@{Tag=$tag;Database='GiveAidDB_Tests_20261102_dc397007';ApiUrl='http://localhost:5087';FrontendUrl='http://localhost:5174';
        AdminEmail=($tag+'-admin@example.invalid');UserEmail=($tag+'-user@example.invalid');OtherEmail=($tag+'-other@example.invalid');
        StorageRoot=(Join-Path (Split-Path -Parent $SessionFile) 'uploads');GuestDonationIds=@();CleanedUp=$false} |
        ConvertTo-Json | Set-Content -LiteralPath $SessionFile -Encoding UTF8
}
$session = Get-Content -LiteralPath $SessionFile -Encoding UTF8 -Raw | ConvertFrom-Json
if ($session.Tag -notmatch '^qa07-[a-f0-9]{32}$' -or $session.Database -ne 'GiveAidDB_Tests_20261102_dc397007' -or
    $session.ApiUrl -ne 'http://localhost:5087' -or $session.FrontendUrl -ne 'http://localhost:5174' -or $session.CleanedUp) {
    throw 'Invalid or already cleaned QA session. Use a new session file.'
}
foreach ($role in @('Admin','User','Other')) {
    $field = $role+'Email'
    if ($session.$field -ne ($session.Tag+'-'+$role.ToLowerInvariant()+'@example.invalid')) { throw 'Unexpected QA email.' }
}
$storageRoot = [IO.Path]::GetFullPath($session.StorageRoot)
if ($storageRoot -ne [IO.Path]::GetFullPath((Join-Path (Split-Path -Parent $SessionFile) 'uploads'))) { throw 'Unexpected QA storage root.' }
$secretFile = Join-Path $env:APPDATA 'Microsoft\UserSecrets\giveaid-api-development\secrets.json'
$secrets = Get-Content -LiteralPath $secretFile -Encoding UTF8 -Raw | ConvertFrom-Json
$sqlConfig = New-Object Data.SqlClient.SqlConnectionStringBuilder
$sqlConfig.set_ConnectionString([string]$secrets.'ConnectionStrings:GiveAid')
if ($sqlConfig.get_DataSource() -ne 'localhost' -or $sqlConfig.get_InitialCatalog() -ne 'GiveAidDB_Development' -or -not $sqlConfig.get_IntegratedSecurity()) {
    throw 'Unexpected development connection. Stop without changing it.'
}
$sqlConfig.set_InitialCatalog($session.Database)
$connection = New-Object Data.SqlClient.SqlConnection
$connection.set_ConnectionString($sqlConfig.get_ConnectionString())
try {
    $connection.Open()
    $guard = $connection.CreateCommand()
    $guard.CommandText = "IF DB_NAME() <> N'GiveAidDB_Tests_20261102_dc397007' OR (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0 AND name<>'__EFMigrationsHistory')<>16 OR NOT EXISTS(SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId='20261103102147_GuestDonations') OR (SELECT COUNT(*) FROM sys.columns c JOIN sys.tables t ON t.object_id=c.object_id WHERE t.is_ms_shipped=0 AND t.name<>'__EFMigrationsHistory')<>184 THROW 51000,'Existing guest QA database guard failed.',1;"
    [void]$guard.ExecuteNonQuery()
    if ($Mode -eq 'Cleanup') {
        $transaction = $connection.BeginTransaction()
        try {
            $command = $connection.CreateCommand(); $command.Transaction = $transaction
            $command.CommandText = @'
DECLARE @users TABLE(Id int PRIMARY KEY);
INSERT @users SELECT Id FROM dbo.Users WHERE Email IN (@admin,@user,@other);
DECLARE @programmes TABLE(Id int PRIMARY KEY);
INSERT @programmes SELECT Id FROM dbo.Programmes WHERE Slug LIKE @prefix;
DECLARE @causes TABLE(Id int PRIMARY KEY);
INSERT @causes SELECT Id FROM dbo.Causes WHERE Slug LIKE @prefix;
DECLARE @updates TABLE(Id int PRIMARY KEY);
INSERT @updates SELECT Id FROM dbo.ProgrammeUpdates WHERE ProgrammeId IN (SELECT Id FROM @programmes) OR CreatedByUserId IN (SELECT Id FROM @users);
DECLARE @guestDonations TABLE(Id bigint PRIMARY KEY);
INSERT @guestDonations SELECT CONVERT(bigint,value) FROM OPENJSON(@guestIds);
IF EXISTS(SELECT 1 FROM @guestDonations g LEFT JOIN dbo.Donations d ON d.Id=g.Id
 WHERE d.Id IS NULL OR d.UserId IS NOT NULL OR d.DonorEmail<>@guest
 OR (NOT EXISTS(SELECT 1 FROM @programmes p WHERE p.Id=d.ProgrammeId) AND NOT EXISTS(SELECT 1 FROM @causes c WHERE c.Id=d.GeneralCauseId)))
 THROW 51001,'Guest donation ID does not belong to this QA fixture. Preserve it for review.',1;
DECLARE @donations TABLE(Id bigint PRIMARY KEY);
INSERT @donations SELECT Id FROM dbo.Donations WHERE UserId IN(SELECT Id FROM @users) OR Id IN(SELECT Id FROM @guestDonations);
IF EXISTS(SELECT 1 FROM dbo.Donations WHERE (ProgrammeId IN(SELECT Id FROM @programmes) OR GeneralCauseId IN(SELECT Id FROM @causes)) AND Id NOT IN(SELECT Id FROM @donations))
 OR EXISTS(SELECT 1 FROM dbo.ProgrammeRegistrations WHERE ProgrammeId IN(SELECT Id FROM @programmes) AND UserId NOT IN(SELECT Id FROM @users))
 OR EXISTS(SELECT 1 FROM dbo.Invitations WHERE ProgrammeId IN(SELECT Id FROM @programmes) AND SenderUserId NOT IN(SELECT Id FROM @users))
 OR EXISTS(SELECT 1 FROM dbo.ProgrammeUpdates WHERE ProgrammeId IN(SELECT Id FROM @programmes) AND CreatedByUserId NOT IN(SELECT Id FROM @users))
 OR EXISTS(SELECT 1 FROM dbo.Programmes WHERE Slug NOT LIKE @prefix AND (CauseId IN(SELECT Id FROM @causes) OR NgoId IN(SELECT Id FROM dbo.Ngos WHERE Slug LIKE @prefix)))
 OR EXISTS(SELECT 1 FROM dbo.ContentPages WHERE UpdatedByUserId IN(SELECT Id FROM @users) AND Slug NOT LIKE @prefix)
 THROW 51001,'Unexpected references outside the QA scope. Cleanup rolled back.',1;
DELETE FROM dbo.QueryReplies WHERE QueryId IN(SELECT Id FROM dbo.SupportQueries WHERE UserId IN(SELECT Id FROM @users));
DELETE FROM dbo.SupportQueries WHERE UserId IN(SELECT Id FROM @users);
DELETE FROM dbo.Invitations WHERE SenderUserId IN(SELECT Id FROM @users);
DELETE FROM dbo.ProgrammeRegistrations WHERE UserId IN(SELECT Id FROM @users);
DELETE FROM dbo.GalleryImages WHERE ProgrammeId IN(SELECT Id FROM @programmes) OR ProgrammeUpdateId IN(SELECT Id FROM @updates);
DELETE FROM dbo.ProgrammeUpdates WHERE Id IN(SELECT Id FROM @updates);
DELETE FROM dbo.PaymentTransactions WHERE DonationId IN(SELECT Id FROM @donations);
DELETE FROM dbo.Donations WHERE Id IN(SELECT Id FROM @donations);
DELETE FROM dbo.ContentPages WHERE Slug LIKE @prefix;
DELETE FROM dbo.Programmes WHERE Id IN(SELECT Id FROM @programmes);
DELETE FROM dbo.Causes WHERE Id IN(SELECT Id FROM @causes);
DELETE FROM dbo.Ngos WHERE Slug LIKE @prefix;
DELETE FROM dbo.Partners WHERE Name=@partner;
DELETE FROM dbo.TeamMembers WHERE FullName=@team;
DELETE FROM dbo.Users WHERE Id IN(SELECT Id FROM @users);
'@
            foreach ($pair in @(@('@prefix',($session.Tag+'-%')),@('@admin',$session.AdminEmail),@('@user',$session.UserEmail),@('@other',$session.OtherEmail),@('@partner',($session.Tag+'-partner')),@('@team',($session.Tag+'-team')))) {
                $parameter = $command.Parameters.Add($pair[0],[Data.SqlDbType]::NVarChar,254); $parameter.Value=$pair[1]
            }
            $guestIds=@()
            if($session.PSObject.Properties.Name -contains 'GuestDonationIds'){$guestIds=@($session.GuestDonationIds)}
            foreach($guestId in $guestIds){if([string]$guestId -notmatch '^[1-9][0-9]{0,18}$'){throw 'Invalid recorded guest donation ID.'}}
            $guestParameter=$command.Parameters.Add('@guest',[Data.SqlDbType]::NVarChar,254);$guestParameter.Value=$session.Tag+'-guest@example.invalid'
            $idsParameter=$command.Parameters.Add('@guestIds',[Data.SqlDbType]::NVarChar,-1);$idsParameter.Value=ConvertTo-Json -InputObject $guestIds -Compress
            [void]$command.ExecuteNonQuery(); $transaction.Commit()
        } catch { $transaction.Rollback(); throw } finally { $transaction.Dispose() }
        if (Test-Path -LiteralPath $storageRoot) {
            foreach ($file in Get-ChildItem -LiteralPath $storageRoot -File) {
                if ($file.Name -notmatch '^[a-f0-9]{32}\.(png|jpg)$' -or -not $file.FullName.StartsWith($storageRoot+[IO.Path]::DirectorySeparatorChar,[StringComparison]::OrdinalIgnoreCase)) {
                    throw 'Unexpected test storage file; preserve it for review.'
                }
                Remove-Item -LiteralPath $file.FullName
            }
        }
        $session.CleanedUp=$true; $session | ConvertTo-Json | Set-Content -LiteralPath $SessionFile -Encoding UTF8
        Write-Output ('Removed only this QA session: '+$session.Tag)
        exit 0
    }
} finally { $connection.Dispose() }
# Synthetic credential for guarded test DB accounts only; never a development/demo password.
$testPassword = 'Only-for-test-accounts-2026!'
if ($Mode -eq 'Prepare') {
    foreach ($role in @('User','Other')) {
        $email = $session.($role+'Email')
        $body = @{fullName=('QA07 '+$role);email=$email;password=$testPassword} | ConvertTo-Json
        $auth = Invoke-RestMethod -Uri ($session.ApiUrl+'/api/auth/register') -Method Post -ContentType 'application/json' -Body $body
        if ($auth.user.email -ne $email) { throw 'Unexpected registered QA user.' }
    }
    Write-Output ('QA users prepared for '+$session.Tag)
    exit 0
}
$settings = @{ConnectionStrings__GiveAid=$sqlConfig.get_ConnectionString();Jwt__SigningKey='';Email__Enabled=$EnableLocalEmail.ToString();
    Email__Host='127.0.0.1';Email__Port='1028';Database__SeedReferenceData='false';Storage__RootPath=$storageRoot;
    Cors__AllowedOrigins__0=$session.FrontendUrl;Cors__AllowedOrigins__1='http://127.0.0.1:5174';
    BootstrapAdmin__FullName='QA07 Admin';BootstrapAdmin__Email=$session.AdminEmail;BootstrapAdmin__Password=$testPassword}
$bytes=New-Object byte[] 32; $random=[Security.Cryptography.RandomNumberGenerator]::Create(); $random.GetBytes($bytes); $random.Dispose()
$settings.Jwt__SigningKey=[Convert]::ToBase64String($bytes)
$saved=@{}
try {
    foreach($key in $settings.Keys){$saved[$key]=[Environment]::GetEnvironmentVariable($key,'Process');[Environment]::SetEnvironmentVariable($key,$settings[$key],'Process')}
    Set-Location -LiteralPath $projectRoot
    & dotnet run --project backend/GiveAid.Api --no-build --no-restore --no-launch-profile -- --bootstrap-admin --environment Development
    if($LASTEXITCODE -ne 0){throw 'QA admin bootstrap failed.'}
    foreach($key in @('BootstrapAdmin__FullName','BootstrapAdmin__Email','BootstrapAdmin__Password')){[Environment]::SetEnvironmentVariable($key,$null,'Process')}
    Write-Output ('QA API target: '+$session.Database+'; session '+$session.Tag)
    & dotnet run --project backend/GiveAid.Api --no-build --no-restore --no-launch-profile -- --urls $session.ApiUrl --environment Development
    exit $LASTEXITCODE
} finally {foreach($key in $settings.Keys){[Environment]::SetEnvironmentVariable($key,$saved[$key],'Process')}}
