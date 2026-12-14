# Explicit verification on the existing local development database: saves one FAQ
# addition and creates missing policy drafts. Never creates accounts or sends mail.
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskApi = 'http://localhost:5080/api'
$taskState = Get-Content -LiteralPath (Join-Path $taskRoot 'artifacts/workflow-demo/credentials.local.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$taskAdmin = $taskState.Accounts | Where-Object { $_.Email -eq 'admin@demo.example.invalid' -and $_.Role -eq 'Admin' }
if (-not $taskAdmin) { throw 'Existing local administrator credentials are required.' }
$taskSession = Invoke-RestMethod "$taskApi/auth/login" -Method POST -ContentType 'application/json' -Body (@{email=$taskAdmin.Email;password=$taskAdmin.Password}|ConvertTo-Json)
$taskHeaders = @{Authorization='Bearer '+$taskSession.accessToken;'Accept-Language'='vi'}
$taskPublicHeaders = @{'Accept-Language'='en'}
$taskCurrent = Invoke-RestMethod "$taskApi/admin/pages/9" -Headers $taskHeaders
if ($taskCurrent.slug -cne 'help-centre') { throw 'Unexpected Help Centre record.' }
$taskParagraph = "Where can I find campaign updates?`nOpen a campaign and select Updates to read published progress reports and results. Draft updates are not visible on the public website."
$taskBody = if ($taskCurrent.body.Contains($taskParagraph)) {$taskCurrent.body} else {$taskCurrent.body+"`n`n"+$taskParagraph}
$taskBackup = Join-Path $taskRoot 'artifacts/english-review/help-before-api-save.json'
if (-not (Test-Path -LiteralPath $taskBackup)) { $taskCurrent | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $taskBackup -Encoding UTF8 }
$taskPayload = @{slug=$taskCurrent.slug;title=$taskCurrent.title;body=$taskBody;isPublished=$taskCurrent.isPublished;rowVersion=$taskCurrent.rowVersion}|ConvertTo-Json
$null = Invoke-RestMethod "$taskApi/admin/pages/9" -Method PUT -Headers $taskHeaders -ContentType 'application/json; charset=utf-8' -Body ([System.Text.Encoding]::UTF8.GetBytes($taskPayload))
$taskFirst = Invoke-RestMethod "$taskApi/pages/help-centre" -Headers $taskPublicHeaders
$taskReload = Invoke-RestMethod "$taskApi/pages/help-centre" -Headers $taskPublicHeaders
if ($taskFirst.body -cne $taskBody -or $taskReload.body -cne $taskBody) { throw 'Public reload did not match the saved body.' }
$taskSql = [System.Data.SqlClient.SqlConnection]::new('Server=localhost;Database=GiveAidDB_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True')
try {
    $taskSql.Open();$taskCommand=$taskSql.CreateCommand();$taskCommand.CommandText="SELECT Body FROM dbo.ContentPages WHERE Id=9 AND Slug=N'help-centre'"
    if ([string]$taskCommand.ExecuteScalar() -cne $taskBody) { throw 'Independent SQL connection did not read the saved body.' }
} finally {$taskSql.Dispose()}
$taskDrafts=@()
foreach ($taskPolicy in @(@{slug='privacy-policy';title='Privacy Policy';body='Administrator action required: add an approved English privacy policy describing actual data use, retention, contact details and user rights. Keep this page as a draft until reviewed and approved. This is an editorial reminder, not a published policy.'},@{slug='terms-and-conditions';title='Terms and Conditions';body='Administrator action required: add approved English terms covering the actual operator, participation rules and simulated payments in this learning environment. Keep this page as a draft until reviewed and approved. This is an editorial reminder, not a published agreement.'})) {
    $taskPages=Invoke-RestMethod "$taskApi/admin/pages?pageSize=50&search=$($taskPolicy.slug)" -Headers $taskHeaders
    $taskPage=$taskPages.items | Where-Object {$_.slug -ceq $taskPolicy.slug}
    if (-not $taskPage) {
        $taskPayload=@{slug=$taskPolicy.slug;title=$taskPolicy.title;body=$taskPolicy.body;isPublished=$false}|ConvertTo-Json
        $taskPage=Invoke-RestMethod "$taskApi/admin/pages" -Method POST -Headers $taskHeaders -ContentType 'application/json; charset=utf-8' -Body ([System.Text.Encoding]::UTF8.GetBytes($taskPayload))
    }
    if ($taskPage.isPublished) { throw 'An independently published policy requires review; no overwrite performed.' }
    $taskStatus=0
    try {$null=Invoke-WebRequest "$taskApi/pages/$($taskPolicy.slug)" -Headers $taskPublicHeaders -UseBasicParsing} catch {$taskStatus=[int]$_.Exception.Response.StatusCode}
    if ($taskStatus -ne 404) { throw 'A policy draft was visible through the public API.' }
    $taskDrafts += [pscustomobject]@{Id=$taskPage.id;Slug=$taskPage.slug;PublicStatus=$taskStatus}
}
$taskCampaigns=Invoke-RestMethod "$taskApi/programmes?acceptsDonations=true&pageSize=50" -Headers $taskPublicHeaders
$taskCampaign=$taskCampaigns.items | Select-Object -First 1
if (-not $taskCampaign) { throw 'No accepting campaign is available for the read-only public check.' }
$taskDetail=Invoke-RestMethod "$taskApi/programmes/$($taskCampaign.slug)" -Headers $taskPublicHeaders
if ($taskDetail.title -cne $taskCampaign.title) {throw 'Campaign list and detail titles differ.'}
$taskResult=[ordered]@{AdminApiSave=$true;PublicReloads=2;IndependentSqlRead=$true;HelpPageId=9;CampaignSlug=$taskCampaign.slug;CampaignTitle=$taskCampaign.title;DraftPolicies=$taskDrafts;BrowserVerified=$false;EmailSent=$false}
$taskResultJson=$taskResult|ConvertTo-Json -Depth 6
$taskResultJson|Set-Content -Encoding UTF8 -LiteralPath (Join-Path $taskRoot 'artifacts/english-review/live-api-verification.json')
$taskResultJson
