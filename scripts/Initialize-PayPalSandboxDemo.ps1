[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][ValidatePattern('^[A-Za-z0-9]{5,128}$')][string]$MerchantId,
    [ValidatePattern('^[A-Za-z][A-Za-z0-9_-]{0,63}$')][string]$ConfigurationKey = 'Organization',
    [string]$ApiBaseUrl = 'http://localhost:5080/api'
)

$ErrorActionPreference = 'Stop'
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$apiUri = [Uri]$ApiBaseUrl
if (-not $apiUri.IsLoopback -or $apiUri.Scheme -notin @('http','https')) { throw 'Demo setup only targets a local Give-AID API.' }
$credentialPath = Join-Path $projectRoot 'artifacts/workflow-demo/credentials.local.json'
if (-not (Test-Path -LiteralPath $credentialPath)) { throw 'Local development admin fixture is missing. Configure recipients in /admin/recipients instead.' }
$local = Get-Content -LiteralPath $credentialPath -Raw -Encoding UTF8 | ConvertFrom-Json
$admin = $local.Accounts | Where-Object Role -EQ 'Admin' | Select-Object -First 1
$headers = @{}
function CallApi([string]$Path,[string]$Method='GET',$Body=$null) {
    $parameters = @{Uri=($ApiBaseUrl.TrimEnd('/')+$Path);Method=$Method;Headers=$headers}
    if ($null -ne $Body) { $parameters.ContentType='application/json; charset=utf-8'; $parameters.Body=[Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 8 -Compress)) }
    try { Invoke-RestMethod @parameters }
    catch { if ($_.Exception.Response) { throw "HTTP $([int]$_.Exception.Response.StatusCode): $Method $Path" }; throw }
}
function RecipientRows {
    # Invoke-RestMethod can emit a JSON array as one pipeline object (Windows PowerShell).
    foreach ($batch in @(CallApi '/admin/recipients')) { foreach ($entry in $batch) { $entry } }
}
try {
    $auth = CallApi '/auth/login' 'POST' @{email=$admin.Email;password=$admin.Password}
    if ($auth.user.role -ne 'Admin') { throw 'The local fixture is not an admin.' }
    $headers.Authorization = 'Bearer '+$auth.accessToken
    $ngoSlug='paypal-sandbox-test-organization'
    $ngos=CallApi '/admin/ngos?search=PayPal&pageSize=50'
    $ngo=$ngos.items | Where-Object Slug -EQ $ngoSlug | Select-Object -First 1
    if (-not $ngo) {
        $ngo=CallApi '/admin/ngos' 'POST' @{name='[Sandbox] PayPal Test Organization';slug=$ngoSlug;description='Fictional organization for PayPal Sandbox integration testing. No real donations or organization affiliation.';isActive=$true}
    }
    $recipients=RecipientRows
    $recipient=$recipients | Where-Object ConfigurationKey -EQ $ConfigurationKey | Select-Object -First 1
    if ($recipient -and ($recipient.merchantId -cne $MerchantId -or $recipient.ngoId -ne $ngo.id -or $recipient.isGiveAid)) {
        throw 'ConfigurationKey already belongs to another recipient. Existing data was not reassigned.'
    }
    if (-not $recipient) {
        CallApi '/admin/recipients' 'POST' @{name='[Sandbox] Organization USD';configurationKey=$ConfigurationKey;merchantId=$MerchantId;ngoId=$ngo.id;isGiveAid=$false;isApproved=$true} | Out-Null
        $recipient=RecipientRows | Where-Object ConfigurationKey -EQ $ConfigurationKey | Select-Object -First 1
    }
    $causes=CallApi '/admin/causes?pageSize=50'
    $cause=$causes.items | Where-Object IsActive | Select-Object -First 1
    if (-not $cause) { throw 'Choose an active cause before preparing the Sandbox campaign.' }
    $slug='paypal-sandbox-usd-test'
    $campaigns=CallApi '/admin/programmes?search=PayPal%20USD%20Donation%20Test&pageSize=50'
    $campaign=$campaigns.items | Where-Object Slug -EQ $slug | Select-Object -First 1
    if (-not $campaign) {
        $now=[DateTime]::UtcNow
        $campaign=CallApi '/admin/programmes' 'POST' @{ngoId=$ngo.id;causeId=$cause.id;title='[Sandbox] PayPal USD Donation Test';slug=$slug;description='Sandbox demonstration only. Test a USD donation to the fictional organization. No real money is transferred.';summary='Sandbox-only USD payment verification for a fictional organization.';bodyHtml='<h2>PayPal Sandbox test</h2><p>This campaign tests payment confirmation and campaign progress. No real money is transferred.</p>';location='Sandbox';startsAtUtc=$now.AddMinutes(-5).ToString('O');endsAtUtc=$now.AddMonths(1).ToString('O');status='Ongoing';acceptsDonations=$true;donationOpensAtUtc=$now.AddMinutes(-5).ToString('O');donationClosesAtUtc=$now.AddMonths(1).ToString('O');targetAmount='100.00';currency='USD'}
    } else { $campaign=CallApi ('/admin/programmes/'+$campaign.id) }
    if ($campaign.ngoId -ne $ngo.id -or $campaign.currency -ne 'USD') { throw 'The demo slug is already in use by another campaign.' }
    if ($campaign.paymentRecipientId -and $campaign.paymentRecipientId -ne $recipient.id) { throw 'The demo campaign already uses another recipient.' }
    if (-not $campaign.paymentRecipientId) {
        CallApi ('/admin/programmes/'+$campaign.id+'/recipient') 'PUT' @{recipientId=[int]$recipient.id;rowVersion=[string]$campaign.rowVersion} | Out-Null
    }
    $checkout=CallApi ('/checkout?programmeId='+$campaign.id)
    $state=[ordered]@{ngoId=$ngo.id;recipientId=$recipient.id;configurationKey=$ConfigurationKey;merchantId=$MerchantId;programmeId=$campaign.id;slug=$slug;canPay=$checkout.canPay;issue=$checkout.issue;currency=$checkout.currency}
    $directory=Join-Path $projectRoot 'artifacts/paypal-setup'
    [IO.Directory]::CreateDirectory($directory) | Out-Null
    $state | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $directory 'demo.json') -Encoding UTF8
    $state | ConvertTo-Json
} finally {
    $local=$null; $admin=$null; $auth=$null; $headers=@{}
}
