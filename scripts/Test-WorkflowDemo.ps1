param([switch]$ExerciseFlow)
$ErrorActionPreference = 'Stop'
$OutputEncoding = [System.Text.UTF8Encoding]::new()
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskBase = 'http://localhost:5080/api'
$taskState = Get-Content -LiteralPath (Join-Path $taskRoot 'artifacts/workflow-demo/credentials.local.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$taskChecks = [System.Collections.Generic.List[string]]::new()
function Check([bool]$Condition, [string]$Label) {
    if (-not $Condition) { throw "FAIL: $Label" }
    $taskChecks.Add($Label)
}
function CallApi([string]$Path, [hashtable]$Headers = @{}, [string]$Method = 'GET', $Body = $null) {
    $taskParameters = @{ Uri = "$taskBase/$Path"; Headers = $Headers; Method = $Method }
    if ($null -ne $Body) { $taskParameters.ContentType = 'application/json; charset=utf-8'; $taskParameters.Body = [System.Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json -Depth 8)) }
    try { Invoke-RestMethod @taskParameters }
    catch { if ($_.Exception.Response) { throw "HTTP $([int]$_.Exception.Response.StatusCode): $Method $Path" }; throw }
}
function Login([string]$Email) {
    $taskCredential = $taskState.Accounts | Where-Object Email -EQ $Email
    $taskAuth = CallApi 'auth/login' @{} 'POST' @{ email = $taskCredential.Email; password = $taskCredential.Password }
    return @{ Authorization = 'Bearer ' + $taskAuth.accessToken }
}
function ExpectStatus([string]$Path, [hashtable]$Headers, [int]$Expected) {
    $taskStatus = 0
    try { $null = CallApi $Path $Headers; $taskStatus = 200 }
    catch {
        if ($_.Exception.Response) { $taskStatus = [int]$_.Exception.Response.StatusCode }
        elseif ($_.Exception.Message -match '^HTTP (\d{3}):') { $taskStatus = [int]$Matches[1] }
        else { throw }
    }
    Check ($taskStatus -eq $Expected) "$Path returns $Expected"
}
$taskAdmin = Login 'admin@demo.example.invalid'
$taskMember = Login 'supporter01@demo.example.invalid'
$taskOther = Login 'supporter02@demo.example.invalid'
$taskCampaign = CallApi 'programmes/demo-cap-sach-den-truong'
$taskPublic = CallApi 'programmes?pageSize=12'
$taskPage2 = CallApi 'programmes?page=2&pageSize=12'
Check ($taskPublic.totalCount -ge 13 -and $taskPublic.items.Count -eq 12 -and $taskPage2.items.Count -ge 1) 'Public campaign server pagination'
$taskFiltered = CallApi 'programmes?search=DEMO&status=Ongoing&causeId=3&sort=newest'
Check ($taskFiltered.totalCount -eq 1 -and $taskFiltered.items[0].slug -eq $taskCampaign.slug) 'Campaign search/category/status/sort'
ExpectStatus 'programmes/demo-ky-nang-phu-nu' @{} 404
ExpectStatus 'programmes/demo-ngay-hoi-viec-lam' @{} 404
$taskUpdates = CallApi "programmes/$($taskCampaign.slug)/updates"
$taskAdminUpdates = CallApi "admin/programmes/$($taskCampaign.id)/updates" $taskAdmin
Check ($taskUpdates.totalCount -eq 2 -and $taskAdminUpdates.totalCount -eq 3) 'Public updates exclude internal draft'
$taskGallery = CallApi "gallery?programmeId=$($taskCampaign.id)"
Check ($taskGallery.totalCount -eq 2) 'Campaign gallery contains credited demo images'
$taskGalleryResponse = Invoke-WebRequest -UseBasicParsing ("http://localhost:5080" + $taskGallery.items[0].imageUrl)
Check ($taskGalleryResponse.StatusCode -eq 200) 'Public managed campaign photo loads'
$taskAllCampaigns = CallApi 'admin/programmes?search=DEMO&pageSize=50' $taskAdmin
$taskDraft = $taskAllCampaigns.items | Where-Object slug -EQ 'demo-ky-nang-phu-nu'
$taskPrivateGallery = CallApi "admin/gallery?programmeId=$($taskDraft.id)" $taskAdmin
ExpectStatus ($taskPrivateGallery.items[0].imageUrl -replace '^/api/','') @{} 404

$taskHistory = CallApi "programmes/$($taskCampaign.slug)/donations?pageSize=12"
$taskHistory2 = CallApi "programmes/$($taskCampaign.slug)/donations?page=2&pageSize=12"
Check ($taskHistory.totalCount -ge 19 -and $taskHistory.items.Count -eq 12 -and $taskHistory2.items.Count -gt 0) 'Donation history paginates paid records'
$taskAnonymous = CallApi "programmes/$($taskCampaign.slug)/donations?anonymous=true&pageSize=50"
Check ($taskAnonymous.totalCount -ge 6 -and @($taskAnonymous.items | Where-Object donorName -NE 'Anonymous Donor').Count -eq 0) 'Anonymous identities remain hidden'
$taskPublicJson = $taskHistory | ConvertTo-Json -Depth 10
Check ($taskPublicJson -notmatch 'donorEmail|userId|idempotencyKey|guestAccess|@demo') 'Public donation DTO excludes private fields'
$taskExport = Invoke-WebRequest -UseBasicParsing "$taskBase/programmes/$($taskCampaign.slug)/donations/export"
Check ($taskExport.StatusCode -eq 200 -and $taskExport.Content -notmatch '@demo|donorEmail|userId') 'Public CSV export contains no private contact data'

ExpectStatus 'queries' @{} 401
ExpectStatus 'admin/users' $taskMember 403
$taskQueries = CallApi 'queries?pageSize=50' $taskMember
$taskOtherQueries = CallApi 'queries?pageSize=50' $taskOther
Check ($taskQueries.totalCount -ge 4) 'Member can read own support questions'
ExpectStatus "queries/$($taskQueries.items[0].id)" $taskOther 404
$taskAdminQueries = CallApi 'admin/queries?pageSize=50' $taskAdmin
Check (@($taskAdminQueries.items.status | Sort-Object -Unique).Count -eq 4) 'Admin support has all four statuses'
$taskAdminRegistrations = CallApi 'admin/registrations?pageSize=50' $taskAdmin
Check (@($taskAdminRegistrations.items.status | Sort-Object -Unique).Count -eq 4) 'Registrations have all four statuses'
$taskUsers = CallApi 'admin/users?pageSize=50' $taskAdmin
Check (($taskUsers | ConvertTo-Json -Depth 8) -notmatch 'passwordHash') 'Admin users DTO never returns password hashes'
$taskPartners = CallApi 'partners?pageSize=50'
Check ($taskPartners.totalCount -eq 6) 'Six fictional partners available'
foreach ($taskPartner in $taskPartners.items) {
    $taskLogo = Invoke-WebRequest -UseBasicParsing $taskPartner.logoUrl
    Check ($taskLogo.StatusCode -eq 200 -and $taskLogo.Headers['Content-Type'] -match 'svg') "Partner logo loads: $($taskPartner.name)"
}

if ($ExerciseFlow) {
    # Explicit writes only to the labelled local demo scenario, using the normal HTTP APIs.
    $taskDonationBody = @{ programmeId = $taskCampaign.id; amount = '125000.00'; currency = 'VND'; isAnonymous = $false;
        message = '[DEMO] HTTP checkout verification. No real money.'; idempotencyKey = 'demo-flow-v1-http-checkout' }
    $taskDonation = CallApi 'donations' $taskMember 'POST' $taskDonationBody
    $taskAlreadyPaid = $taskDonation.status -eq 'Paid'
    $taskBefore = CallApi "programmes/$($taskCampaign.slug)"
    $taskPaymentBody = @{ idempotencyKey = 'demo-flow-v1-http-payment'; amount = '125000.00'; currency = 'VND'; cardType = 'Credit'; holder = 'GIVE AID DEMO';
        number = '4242424242424242'; expiryMonth = 12; expiryYear = (Get-Date).Year + 2; cvv = '123' }
    $taskPayment = CallApi "donations/$($taskDonation.id)/payments" $taskMember 'POST' $taskPaymentBody
    $taskReplay = CallApi "donations/$($taskDonation.id)/payments" $taskMember 'POST' $taskPaymentBody
    $taskPaid = CallApi "donations/$($taskDonation.id)" $taskMember
    $taskAfter = CallApi "programmes/$($taskCampaign.slug)"
    Check ($taskPayment.status -eq 'Succeeded' -and $taskPaid.donation.status -eq 'Paid') 'HTTP checkout confirmed by backend Mock payment'
    Check ($taskPayment.id -eq $taskReplay.id) 'Repeated payment key reuses attempt'
    $taskDelta = if ($taskAlreadyPaid) { 0 } else { 125000 }
    $taskCountDelta = if ($taskAlreadyPaid) { 0 } else { 1 }
    Check (([decimal]$taskAfter.raisedAmount - [decimal]$taskBefore.raisedAmount) -eq $taskDelta -and
        ($taskAfter.successfulDonationCount - $taskBefore.successfulDonationCount) -eq $taskCountDelta) 'Campaign amount/count refresh from confirmed backend data'
    ExpectStatus "donations/$($taskDonation.id)" $taskOther 404

    $taskSubject = '[DEMO] HTTP support workflow'
    $taskExisting = CallApi 'queries?search=HTTP%20support%20workflow' $taskMember
    if ($taskExisting.totalCount -eq 0) {
        $taskNewQuery = CallApi 'queries' $taskMember 'POST' @{ subject = $taskSubject; content = '[DEMO] I completed a Mock checkout and would like to join the volunteer activity.' }
        $taskAnswer = CallApi "admin/queries/$($taskNewQuery.id)/replies" $taskAdmin 'POST' @{ content = '[DEMO] Open the campaign and register your interest. This is a local rehearsal.'; rowVersion = $taskNewQuery.rowVersion }
        Check ($taskAnswer.status -eq 'InProgress') 'HTTP member question and admin reply'
    }
    $taskUpcoming = CallApi 'programmes/demo-tinh-nguyen-cuoi-tuan'
    $taskOwnRegistrations = CallApi "registrations?programmeId=$($taskUpcoming.id)" $taskMember
    if ($taskOwnRegistrations.totalCount -eq 0) {
        $taskRegistration = CallApi 'registrations' $taskMember 'POST' @{ programmeId = $taskUpcoming.id; message = '[DEMO] HTTP registration flow, no real event.' }
        $taskReviewed = CallApi "admin/registrations/$($taskRegistration.id)" $taskAdmin 'PUT' @{ status = 'Approved'; rowVersion = $taskRegistration.rowVersion }
        Check ($taskReviewed.status -eq 'Approved') 'HTTP registration and admin approval'
    }
}
$taskReport = [ordered]@{ Passed = $taskChecks.Count; Checks = $taskChecks; ExerciseFlow = [bool]$ExerciseFlow; CheckedAtUtc = [DateTime]::UtcNow.ToString('O') }
$taskJson = $taskReport | ConvertTo-Json -Depth 6
[System.IO.File]::WriteAllText((Join-Path $taskRoot 'artifacts/workflow-demo/http-verification.json'), $taskJson, [System.Text.UTF8Encoding]::new($false))
$taskJson
