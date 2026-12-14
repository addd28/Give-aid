[CmdletBinding()]
param([switch]$BootstrapAdmin)

$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../backend/GiveAid.Api'))
[xml]$project = Get-Content -Raw -Encoding utf8 -LiteralPath (Join-Path $projectPath 'GiveAid.Api.csproj')
$secretsId = [string]$project.Project.PropertyGroup.UserSecretsId
$secretsPath = Join-Path $env:APPDATA "Microsoft/UserSecrets/$secretsId/secrets.json"
$existingKey = $null
if (Test-Path -LiteralPath $secretsPath) {
    $config = Get-Content -Raw -Encoding utf8 -LiteralPath $secretsPath | ConvertFrom-Json
    $existingKey = $config.'Jwt:SigningKey'
    if (-not $existingKey -and $config.Jwt) { $existingKey = $config.Jwt.SigningKey }
}
if ([string]::IsNullOrWhiteSpace($existingKey)) {
    $keyBytes = New-Object byte[] 64
    $random = [Security.Cryptography.RandomNumberGenerator]::Create()
    try {
        $random.GetBytes($keyBytes)
        # Bulk stdin keeps the generated secret out of command arguments and output.
        $payload = @{ 'Jwt:SigningKey' = [Convert]::ToBase64String($keyBytes) } | ConvertTo-Json -Compress
        $payload | & dotnet user-secrets set --project $projectPath | Out-Null
        if ($LASTEXITCODE -ne 0) { throw 'Khong luu duoc khoa JWT vao user-secrets.' }
    } finally { $random.Dispose(); [Array]::Clear($keyBytes, 0, $keyBytes.Length); $payload = $null }
    Write-Output 'Da tao khoa JWT development trong user-secrets. Giu nguyen connection string.'
} elseif ([Text.Encoding]::UTF8.GetByteCount($existingKey) -lt 32) {
    throw 'Jwt:SigningKey hien co qua ngan. Script khong tu ghi de; can secret it nhat 32 byte.'
} else { Write-Output 'Giu nguyen khoa JWT development da co.' }
$existingKey = $null

if ($BootstrapAdmin) {
    $adminEmail = Read-Host 'Email quan tri vien'
    $adminName = Read-Host 'Ten quan tri vien'
    $securePassword = Read-Host 'Mat khau moi (12-128 ky tu)' -AsSecureString
    $names = @('BootstrapAdmin__Email', 'BootstrapAdmin__FullName', 'BootstrapAdmin__Password', 'DOTNET_ENVIRONMENT', 'ASPNETCORE_ENVIRONMENT')
    $previous = @{}
    foreach ($name in $names) { $previous[$name] = [Environment]::GetEnvironmentVariable($name, 'Process') }
    $passwordPointer = [IntPtr]::Zero
    try {
        $passwordPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($securePassword)
        $env:BootstrapAdmin__Email = $adminEmail
        $env:BootstrapAdmin__FullName = $adminName
        $env:BootstrapAdmin__Password = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($passwordPointer)
        $env:DOTNET_ENVIRONMENT = 'Development'; $env:ASPNETCORE_ENVIRONMENT = 'Development'
        & dotnet run --project $projectPath --no-launch-profile -- --bootstrap-admin
        if ($LASTEXITCODE -ne 0) { throw 'Bootstrap admin chua thanh cong. Khong tu nang quyen hoac ghi de tai khoan da co.' }
    } finally {
        foreach ($name in $names) { [Environment]::SetEnvironmentVariable($name, $previous[$name], 'Process') }
        if ($passwordPointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($passwordPointer) }
        $securePassword.Dispose()
    }
}
