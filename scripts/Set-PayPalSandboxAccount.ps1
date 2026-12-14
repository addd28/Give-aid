[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)]
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_-]{0,63}$')]
    [string]$ConfigurationKey,
    [string]$CredentialFile,
    [switch]$CardFieldsConfirmed
)

$ErrorActionPreference = 'Stop'
$projectPath = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../backend/GiveAid.Api'))
[xml]$project = Get-Content -LiteralPath (Join-Path $projectPath 'GiveAid.Api.csproj') -Raw -Encoding UTF8
$secretsId = [string]$project.Project.PropertyGroup.UserSecretsId
if ([string]::IsNullOrWhiteSpace($secretsId)) { throw 'Backend has no UserSecretsId.' }
$secretsPath = Join-Path $env:APPDATA "Microsoft/UserSecrets/$secretsId/secrets.json"
$prefix = "PayPal:Accounts:$ConfigurationKey"
$secureSecret = $null
$secretPointer = [IntPtr]::Zero
$credential = $null
$payload = $null

try {
    if ($CredentialFile) {
        $credential = Get-Content -LiteralPath $CredentialFile -Raw -Encoding UTF8 | ConvertFrom-Json
        $clientId = [string]$credential.clientId
        $clientSecret = [string]$credential.clientSecret
        $merchantId = [string]$credential.merchantId
    } else {
        $clientId = Read-Host 'Sandbox Client ID'
        $merchantId = Read-Host 'Sandbox Merchant ID (Account ID)'
        $secureSecret = Read-Host 'Sandbox Client Secret (hidden)' -AsSecureString
        $secretPointer = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secureSecret)
        $clientSecret = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($secretPointer)
    }
    $clientId = $clientId.Trim()
    $merchantId = $merchantId.Trim()
    if ($clientId -notmatch '^[A-Za-z0-9_-]{20,256}$' -or $clientSecret -notmatch '^[A-Za-z0-9_-]{20,256}$' -or
        $merchantId -notmatch '^[A-Za-z0-9]{5,128}$' -or $clientId -match '(?i)placeholder|example' -or $clientSecret -match '(?i)placeholder|example') {
        throw 'Use actual Sandbox app credentials and the matching Sandbox Merchant ID, not email or placeholders.'
    }

    if (Test-Path -LiteralPath $secretsPath) {
        $existing = Get-Content -LiteralPath $secretsPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $oldMerchant = [string]$existing."${prefix}:MerchantId"
        $oldClient = [string]$existing."${prefix}:ClientId"
        if ($existing.PayPal -and $existing.PayPal.Accounts) {
            $nestedAccount = $existing.PayPal.Accounts.$ConfigurationKey
            if (-not $oldMerchant) { $oldMerchant = [string]$nestedAccount.MerchantId }
            if (-not $oldClient) { $oldClient = [string]$nestedAccount.ClientId }
        }
        # Used configuration keys must keep the same merchant/app for old donation snapshots.
        if (($oldMerchant -and $oldMerchant -cne $merchantId) -or ($oldClient -and $oldClient -cne $clientId)) {
            throw 'This configuration key already identifies another merchant/app. Use a new ConfigurationKey; existing credentials were not changed.'
        }
    }

    $values = @{}
    $values["${prefix}:ClientId"] = $clientId
    $values["${prefix}:ClientSecret"] = $clientSecret
    $values["${prefix}:MerchantId"] = $merchantId
    $values["${prefix}:CardFieldsEnabled"] = $CardFieldsConfirmed.IsPresent.ToString().ToLowerInvariant()
    # Bulk stdin keeps secrets out of process arguments and terminal output.
    $payload = $values | ConvertTo-Json -Compress
    $payload | & dotnet user-secrets set --project $projectPath | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Could not save backend user-secrets.' }
    Write-Output "Saved Sandbox configuration '$ConfigurationKey' in backend user-secrets. Restart the API."
    if (-not $CardFieldsConfirmed) {
        Write-Output 'PayPal wallet is available after recipient approval. Card Fields require separate confirmation.'
    }
} finally {
    if ($secretPointer -ne [IntPtr]::Zero) { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($secretPointer) }
    if ($secureSecret) { $secureSecret.Dispose() }
    $clientSecret = $null; $credential = $null; $payload = $null; $values = $null; $existing = $null
}
