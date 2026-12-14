param([Parameter(Mandatory=$true)][ValidateSet('Test','Development','RunTests')][string]$Mode)
$ErrorActionPreference='Stop'
$projectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$auditRoot=Join-Path $projectRoot 'artifacts/guest-donations'
[IO.Directory]::CreateDirectory($auditRoot) | Out-Null
$secretFile=Join-Path $env:APPDATA 'Microsoft/UserSecrets/giveaid-api-development/secrets.json'
$secrets=Get-Content -LiteralPath $secretFile -Raw -Encoding UTF8 | ConvertFrom-Json
$builder=New-Object Data.SqlClient.SqlConnectionStringBuilder
$builder.set_ConnectionString([string]$secrets.'ConnectionStrings:GiveAid')
if($builder.get_DataSource() -ne 'localhost' -or $builder.get_InitialCatalog() -ne 'GiveAidDB_Development' -or -not $builder.get_IntegratedSecurity()){throw 'Unexpected development target; stop without changes.'}
if($Mode -ne 'Development'){$builder.set_InitialCatalog('GiveAidDB_Tests_20261102_dc397007')}
$connection=New-Object Data.SqlClient.SqlConnection($builder.get_ConnectionString())
$legacy=$false
try {
    $connection.Open()
    $guard=$connection.CreateCommand()
    $guard.CommandText="IF (SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped=0 AND name<>'__EFMigrationsHistory')<>16 OR NOT EXISTS(SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId='20261102131249_InitialCreate') THROW 51000,'Expected existing Code First database not found.',1;"
    [void]$guard.ExecuteNonQuery()
    if($Mode -eq 'Test'){
        $check=$connection.CreateCommand();$check.CommandText="SELECT COUNT(*) FROM sys.columns WHERE object_id=OBJECT_ID('dbo.Donations') AND name='DonorName'"
        if([int]$check.ExecuteScalar() -eq 0){
            $prepare=$connection.CreateCommand();$prepare.CommandText=@'
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF EXISTS(SELECT 1 FROM dbo.Users WHERE Email='guest-migration-test@example.invalid') THROW 51000,'Legacy fixture already exists; preserve for review.',1;
INSERT dbo.Users(FullName,Email,NormalizedEmail,PasswordHash) VALUES(N'Legacy donor before guest','guest-migration-test@example.invalid','GUEST-MIGRATION-TEST@EXAMPLE.INVALID','test-fixture-not-for-login');
DECLARE @user int=SCOPE_IDENTITY(), @now datetime2(3)=SYSUTCDATETIME();
INSERT dbo.Donations(DonationCode,UserId,GeneralCauseId,Amount,Status,IdempotencyKey,RequestHash,PaidAtUtc,CreatedAtUtc)
SELECT 'guest-migration-fixture',@user,MIN(Id),13.37,2,'guest-migration-fixture',REPLICATE('A',64),@now,@now FROM dbo.Causes;
DECLARE @donation bigint=SCOPE_IDENTITY();
INSERT dbo.PaymentTransactions(DonationId,Amount,Status,IdempotencyKey,ProviderReference,CompletedAtUtc,CreatedAtUtc) VALUES(@donation,13.37,3,'guest-migration-payment','guest-migration-reference',@now,@now);
COMMIT;
'@
            [void]$prepare.ExecuteNonQuery();$legacy=$true
        }
    }
} finally {$connection.Dispose()}
$envNames=@('DOTNET_ENVIRONMENT','Database__SeedReferenceData','ConnectionStrings__GiveAid','GIVEAID_SQLSERVER_TEST_CONNECTION')
$saved=@{};foreach($name in $envNames){$saved[$name]=[Environment]::GetEnvironmentVariable($name,'Process')}
try {
    Set-Location -LiteralPath $projectRoot
    $env:DOTNET_ENVIRONMENT='Development';$env:Database__SeedReferenceData='false';$env:ConnectionStrings__GiveAid=$builder.get_ConnectionString()
    if($Mode -eq 'RunTests'){
        $env:GIVEAID_SQLSERVER_TEST_CONNECTION=$builder.get_ConnectionString()
        & dotnet test --project tests/GiveAid.Api.Tests/GiveAid.Api.Tests.csproj --no-build --no-restore --no-progress 2>&1 | Tee-Object -FilePath (Join-Path $auditRoot 'backend-tests.log')
    } else {
        & dotnet ef database update --project backend/GiveAid.Api --no-build 2>&1 | Tee-Object -FilePath (Join-Path $auditRoot ($Mode+'-migration.log'))
    }
    if($LASTEXITCODE -ne 0){throw 'Database operation failed; no reset or retry init.'}
} finally {foreach($name in $envNames){[Environment]::SetEnvironmentVariable($name,$saved[$name],'Process')}}
if($legacy){
    $connection=New-Object Data.SqlClient.SqlConnection($builder.get_ConnectionString())
    try {
        $connection.Open();$verify=$connection.CreateCommand();$verify.CommandText=@'
IF NOT EXISTS(SELECT 1 FROM dbo.Donations d JOIN dbo.Users u ON u.Id=d.UserId
 WHERE d.DonationCode='guest-migration-fixture' AND d.DonorName=u.FullName AND d.DonorEmail=u.Email
 AND d.Amount=13.37 AND d.Status=2 AND d.PaidAtUtc IS NOT NULL AND d.GuestAccessTokenHash IS NULL
 AND d.IdempotencyKey='guest-migration-fixture' AND d.RequestHash=REPLICATE('A',64)
 AND EXISTS(SELECT 1 FROM dbo.PaymentTransactions p WHERE p.DonationId=d.Id AND p.Amount=13.37 AND p.Status=3))
 THROW 51000,'Legacy donor backfill or financial history was not preserved.',1;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
DELETE dbo.PaymentTransactions WHERE DonationId IN(SELECT Id FROM dbo.Donations WHERE DonationCode='guest-migration-fixture' AND UserId IN(SELECT Id FROM dbo.Users WHERE Email='guest-migration-test@example.invalid'));
DELETE dbo.Donations WHERE DonationCode='guest-migration-fixture' AND UserId IN(SELECT Id FROM dbo.Users WHERE Email='guest-migration-test@example.invalid');
DELETE dbo.Users WHERE Email='guest-migration-test@example.invalid';
COMMIT;
'@
        [void]$verify.ExecuteNonQuery()
        'PASS: legacy Paid donation, donor backfill, idempotency and payment history preserved; removed only migration fixtures.' | Tee-Object -FilePath (Join-Path $auditRoot 'legacy-migration-check.log')
    } finally {$connection.Dispose()}
}
