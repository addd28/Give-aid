[CmdletBinding()]
param(
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_-]{0,63}$')][string]$ConfigurationKey = 'GiveAid',
    [string]$ApiBaseUrl = 'http://localhost:5080/api'
)

$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$apiUri = [Uri]$ApiBaseUrl
if (-not $apiUri.IsLoopback -or $apiUri.Scheme -notin @('http','https')) { throw 'Sandbox setup only targets a local Give-AID API.' }
$secretsPath = Join-Path $env:APPDATA 'Microsoft/UserSecrets/giveaid-api-development/secrets.json'
$credentialsPath = Join-Path $projectRoot 'artifacts/workflow-demo/credentials.local.json'
$headers = @{}

function CallApi([string]$Path, [string]$Method='GET', $Body=$null) {
    $parameters = @{Uri=($ApiBaseUrl.TrimEnd('/')+$Path);Method=$Method;Headers=$headers}
    if ($null -ne $Body) { $parameters.ContentType='application/json; charset=utf-8'; $parameters.Body=[Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 8 -Compress)) }
    try { Invoke-RestMethod @parameters }
    catch { if ($_.Exception.Response) { throw "HTTP $([int]$_.Exception.Response.StatusCode): $Method $Path" }; throw }
}
function RecipientRows {
    foreach ($batch in @(CallApi '/admin/recipients')) { foreach ($row in $batch) { $row } }
}

try {
    if (-not (Test-Path -LiteralPath $secretsPath)) { throw 'Configure the separate GiveAid Sandbox app locally first.' }
    $settings = Get-Content -LiteralPath $secretsPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $nested = $settings.PayPal.Accounts.$ConfigurationKey
    $merchantId = [string]$settings."PayPal:Accounts:${ConfigurationKey}:MerchantId"
    if (-not $merchantId) { $merchantId = [string]$nested.MerchantId }
    $hasClientId = [bool]($settings."PayPal:Accounts:${ConfigurationKey}:ClientId" -or $nested.ClientId)
    $hasSecret = [bool]($settings."PayPal:Accounts:${ConfigurationKey}:ClientSecret" -or $nested.ClientSecret)
    if (-not $hasClientId -or -not $hasSecret -or $merchantId -notmatch '^[A-Za-z0-9]{5,128}$') {
        throw 'The separate GiveAid Sandbox configuration is incomplete. Run Set-PayPalSandboxAccount.ps1, then restart the API.'
    }
    if (-not (Test-Path -LiteralPath $credentialsPath)) { throw 'Local admin fixture is missing. Configure the recipient in /admin/recipients instead.' }
    $local = Get-Content -LiteralPath $credentialsPath -Raw -Encoding UTF8 | ConvertFrom-Json
    $admin = $local.Accounts | Where-Object Role -EQ 'Admin' | Select-Object -First 1
    $auth = CallApi '/auth/login' 'POST' @{email=$admin.Email;password=$admin.Password}
    if ($auth.user.role -ne 'Admin') { throw 'The local fixture is not an admin.' }
    $headers.Authorization = 'Bearer '+$auth.accessToken
    $rows = @(RecipientRows)
    if ($rows | Where-Object { -not $_.isGiveAid -and $_.merchantId -ceq $merchantId }) {
        throw 'Use a separate Give-AID Sandbox business account; this merchant already belongs to an organization.'
    }
    $recipient = $rows | Where-Object ConfigurationKey -EQ $ConfigurationKey | Select-Object -First 1
    if ($recipient -and (-not $recipient.isGiveAid -or $recipient.ngoId -or $recipient.merchantId -cne $merchantId)) {
        throw 'The configuration key belongs to another recipient. Existing recipient identities were not changed.'
    }
    if (-not $recipient) {
        if ($rows | Where-Object IsGiveAid) { throw 'Give-AID already has a recipient. Review it in /admin/recipients.' }
        CallApi '/admin/recipients' 'POST' @{name='[Sandbox] Give-AID USD';configurationKey=$ConfigurationKey;merchantId=$merchantId;isGiveAid=$true;isApproved=$false} | Out-Null
        $recipient = RecipientRows | Where-Object ConfigurationKey -EQ $ConfigurationKey | Select-Object -First 1
    }
    CallApi ('/admin/recipients/'+$recipient.id+'/connection-check') 'POST' @{} | Out-Null
    if (-not $recipient.isApproved) {
        CallApi ('/admin/recipients/'+$recipient.id) 'PUT' @{name=$recipient.name;configurationKey=$ConfigurationKey;merchantId=$merchantId;isGiveAid=$true;isApproved=$true;rowVersion=$recipient.rowVersion} | Out-Null
    }
    $pages = CallApi '/admin/pages?pageSize=50&search=support-giveaid'
    $purpose = $pages.items | Where-Object Slug -EQ 'support-giveaid' | Select-Object -First 1
    if ($purpose -and -not $purpose.isPublished) { throw 'A Give-AID purpose draft exists. Review and publish it in the admin dashboard; it was not overwritten.' }
    if (-not $purpose) {
        CallApi '/admin/pages' 'POST' @{slug='support-giveaid';title='Donate to Give-AID';body='Sandbox demonstration: USD test donations on this page are received by the separate Give-AID Sandbox business account to verify the platform donation flow. No real money is transferred.';isPublished=$true} | Out-Null
    }
    $checkout = CallApi '/checkout'
    if (-not $checkout.canPay -or $checkout.merchantId -cne $merchantId -or $checkout.currency -ne 'USD') { throw 'Give-AID checkout is not ready. Review the recipient and purpose in the admin dashboard.' }
    $state = [ordered]@{configurationKey=$ConfigurationKey;recipientId=$recipient.id;recipientName=$checkout.recipientName;currency=$checkout.currency;canPay=$checkout.canPay;separateMerchant=$true;connectionVerified=$true;captureVerified=$false}
    $directory = Join-Path $projectRoot 'artifacts/en-us-usd-20261130'
    [IO.Directory]::CreateDirectory($directory) | Out-Null
    $state | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $directory 'giveaid-sandbox-setup.json') -Encoding UTF8
    $state | ConvertTo-Json
} finally {
    $settings=$null; $nested=$null; $local=$null; $admin=$null; $auth=$null; $headers=@{}
}
