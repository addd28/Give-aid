$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$out=Join-Path $root 'artifacts/project-ready-20261130'
$checks=[Collections.Generic.List[string]]::new()
function Check([bool]$condition,[string]$label){if(-not $condition){throw ('FAIL: '+$label)};$checks.Add($label)}
function Api([string]$path,[hashtable]$headers=@{},[string]$method='GET',$body=$null){
 $parameters=@{Uri=('http://localhost:5080/api'+$path);Headers=$headers;Method=$method}
 if($null -ne $body){$parameters.ContentType='application/json; charset=utf-8';$parameters.Body=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 10 -Compress))}
 try{Invoke-RestMethod @parameters}catch{if($_.Exception.Response){throw "HTTP $([int]$_.Exception.Response.StatusCode): $method $path"};throw}
}
function ExpectStatus([string]$path,[hashtable]$headers,[int]$expected){
 $status=0;try{Invoke-WebRequest ('http://localhost:5080/api'+$path) -Headers $headers -UseBasicParsing|Out-Null;$status=200}catch{if($_.Exception.Response){$status=[int]$_.Exception.Response.StatusCode}else{throw}}
 Check ($status -eq $expected) ($path+' returns '+$expected)
}
$local=Get-Content (Join-Path $root 'artifacts/workflow-demo/credentials.local.json') -Raw -Encoding UTF8|ConvertFrom-Json
$admin=$local.Accounts|Where-Object Role -EQ 'Admin'|Select-Object -First 1
$auth=Api '/auth/login' @{} 'POST' @{email=$admin.Email;password=$admin.Password}
$headers=@{Authorization='Bearer '+$auth.accessToken}
try{
 $state=Get-Content (Join-Path $out 'demo-state.json') -Raw -Encoding UTF8|ConvertFrom-Json
 $campaigns=(Api '/programmes?acceptsDonations=true&pageSize=50').items
 $now=[DateTime]::UtcNow;$mappings=@()
 foreach($campaign in $campaigns){
  Check ($campaign.currency -eq 'USD' -and $campaign.acceptsDonations -and [DateTime]$campaign.donationOpensAtUtc -le $now -and [DateTime]$campaign.donationClosesAtUtc -gt $now) ('Campaign '+$campaign.id+' has a valid USD donation window')
  $info=Api ('/checkout?programmeId='+$campaign.id)
  Check ($info.canPay -and -not $info.isCampaignSandboxTest) ('Campaign '+$campaign.id+' has a configured normal Sandbox checkout')
  $mappings+=,[ordered]@{id=$campaign.id;title=$campaign.title;recipient=$info.recipientName;collectOnBehalf=$info.collectOnBehalf}
 }
 $visible=(Api '/programmes?pageSize=50').items
 $expected=@($visible|Where-Object {$_.currency -eq 'USD' -and $_.acceptsDonations -and [decimal]$_.targetAmount -gt 0 -and $_.donationOpensAtUtc -and $_.donationClosesAtUtc -and [DateTime]$_.donationOpensAtUtc -le $now -and [DateTime]$_.donationClosesAtUtc -gt $now})
 Check ((($expected.id|Sort-Object)-join ',') -ceq (($campaigns.id|Sort-Object)-join ',')) 'All currently eligible public campaigns are discoverable'
 foreach($id in @(1,2,3,4,5,6,13)){Check (-not (Api ('/checkout?programmeId='+$id)).canPay) ('Closed or expired campaign '+$id+' cannot take a normal donation')}
 $giveAid=Api '/checkout';Check ($giveAid.canPay -and $giveAid.currency -eq 'USD') 'Direct Give-AID checkout is ready'
 $proof=@();foreach($batch in @(Get-Content (Join-Path $out 'verified-sandbox-payments.json') -Raw -Encoding UTF8|ConvertFrom-Json)){foreach($payment in $batch){$proof+=,$payment}}
 Check ($proof.Count -eq 2 -and @($proof|Where-Object {-not $_.verified -or $_.captureStatus -ne 'COMPLETED'}).Count -eq 0) 'Both destinations have externally verified COMPLETED Sandbox captures'
 Check (@($proof.merchantId|Sort-Object -Unique).Count -eq 2) 'Give-AID and campaign use separate Sandbox merchants'
 $statsBefore=Api '/admin/donations/statistics?currency=USD' $headers
 foreach($payment in $proof){
  $result=Api ('/paypal/donations/'+$payment.donationId+'/capture') $headers 'POST' @{}
  Check ($result.status -eq 'Succeeded' -and $result.captureId -eq $payment.captureId) ('Payment '+$payment.donationId+' reconciles the same completed capture')
 }
 $statsAfter=Api '/admin/donations/statistics?currency=USD' $headers
 Check ($statsBefore.paidAmount -eq $statsAfter.paidAmount -and $statsBefore.paidCount -eq $statsAfter.paidCount) 'Reconciliation does not double-count donations'
 $supportStats=Api '/admin/donations/statistics?currency=USD&targetType=GiveAid' $headers
 $campaignStats=Api '/admin/donations/statistics?currency=USD&programmeId=16' $headers
 Check ([decimal]$supportStats.paidAmount -ge [decimal]($proof|Where-Object destination -EQ 'GiveAid').amount) 'Give-AID reporting includes its verified USD capture'
 Check ([decimal]$campaignStats.paidAmount -ge [decimal]($proof|Where-Object destination -EQ 'Organization').amount) 'Campaign reporting includes its verified USD capture'
 $posts=Api '/admin/posts?pageSize=50' $headers;$openings=Api '/volunteer-opportunities?pageSize=50'
 ExpectStatus ('/posts/'+$state.records.'post-photographer') @{} 404
 $closed=Api ('/posts/'+$state.records.'post-closed');Check (-not $closed.canApply) 'Closed recruitment cannot accept applications'
 $demoApplications=@();foreach($i in 0..4){$demoApplications+=,(Api ('/admin/volunteers/applications/'+$state.records.('application-'+$i)) $headers)}
 Check ((@($demoApplications.status|Sort-Object -Unique)-join ',') -ceq 'Accepted,InterviewScheduled,Rejected,Screened,Submitted') 'Fictional applications cover all five review states'
 Check (@($demoApplications|Where-Object {$_.interview -and $_.interview.emailStatus -eq 'Sent'}).Count -eq 2) 'Two interview invitations were accepted by the local SMTP catcher'
 $members=@($local.Accounts|Where-Object {$_.Role -eq 'User' -and $_.Email.EndsWith('@demo.example.invalid')}|Sort-Object Email|Select-Object -First 2)
 $memberHeaders=@()
 foreach($member in $members){$memberAuth=Api '/auth/login' @{} 'POST' @{email=$member.Email;password=$member.Password};$memberHeaders+=,@{Authorization='Bearer '+$memberAuth.accessToken}}
 ExpectStatus ('/applications/'+$state.records.'application-0'+'/cv') $memberHeaders[0] 200
 ExpectStatus ('/applications/'+$state.records.'application-0'+'/cv') $memberHeaders[1] 404
 ExpectStatus ('/applications/'+$state.records.'application-0'+'/cv') @{} 401
 $report=Api '/accountability/funds?programmeId=16'
 Check ([decimal]$report.received -eq [decimal]$campaignStats.paidAmount -and [decimal]$report.spent -eq .25) 'Published campaign ledger uses its own captured funds and sample expense'
 Check ([decimal]$report.remaining -eq ([decimal]$report.received-[decimal]$report.fees-[decimal]$report.spent-[decimal]$report.refunds)) 'Reported balance reconciles in exact decimals'
 $entry=$report.timeline|Where-Object id -EQ $state.records.expense
 Check ($entry.hasDocument -and $entry.isReconciled -and $entry.isPublished) 'Only the approved reconciled sample receipt is public'
 $receipt=Invoke-WebRequest ('http://localhost:5080/api/accountability/documents/'+$entry.id) -UseBasicParsing
 $sha=[Security.Cryptography.SHA256]::Create()
 try{$actual=[Convert]::ToBase64String($sha.ComputeHash($receipt.RawContentStream.ToArray()));$expected=[Convert]::ToBase64String($sha.ComputeHash([IO.File]::ReadAllBytes((Join-Path $root 'data/completion-demo/receipt-public.pdf'))));Check ($actual -ceq $expected) 'Public receipt bytes match the approved public copy'}finally{$sha.Dispose()}
 ExpectStatus ('/admin/accountability/documents/'+$entry.id+'?original=true') $memberHeaders[0] 403
 $outcome=$report.timeline|Where-Object id -EQ (-[int]$state.records.outcome)
 Check (@($outcome.photos).Count -gt 0 -and $outcome.detailsUrl) 'The published outcome has a photo and public details'
 ExpectStatus ($outcome.photos[0].imageUrl -replace '^/api','') @{} 200
 $queries=Api '/admin/queries?pageSize=50' $headers;$registrations=Api '/admin/registrations?pageSize=50' $headers
 Check (@($queries.items.status|Sort-Object -Unique).Count -eq 4) 'Support conversations cover all four statuses'
 Check (@($registrations.items.status|Sort-Object -Unique).Count -eq 4) 'Activity registrations cover all four statuses'
 $result=[ordered]@{checkedAtUtc=[DateTime]::UtcNow.ToString('O');checksPassed=$checks.Count;checks=$checks;eligibleCampaigns=$mappings;recruitmentPosts=$posts.totalCount;publicVolunteerOpenings=$openings.totalCount;demoApplications=$demoApplications.Count;supportQuestions=$queries.totalCount;activityRegistrations=$registrations.totalCount;giveAidPaidUsd=$supportStats.paidAmount;campaignPaidUsd=$campaignStats.paidAmount;sampleExpenseUsd=$report.spent;scope='Local project with PayPal Sandbox; real email delivery and production deployment are not enabled'}
 $result|ConvertTo-Json -Depth 8|Set-Content (Join-Path $out 'readiness-verification.json') -Encoding UTF8
 [ordered]@{checksPassed=$checks.Count;eligibleCampaigns=$campaigns.Count;recruitmentPosts=$posts.totalCount;demoApplications=$demoApplications.Count;giveAidPaidUsd=$supportStats.paidAmount;campaignPaidUsd=$campaignStats.paidAmount}|ConvertTo-Json
}finally{$local=$null;$admin=$null;$auth=$null;$headers=@{};$memberAuth=$null;$memberHeaders=@{}}
