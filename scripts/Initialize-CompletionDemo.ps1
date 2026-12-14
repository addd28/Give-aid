[CmdletBinding()]
param([switch]$Apply, [switch]$ConfigureRecipients, [string]$ApiBaseUrl='http://localhost:5080/api')
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if(-not ([Uri]$ApiBaseUrl).IsLoopback){throw 'This fixture only targets the local project.'}
$output=Join-Path $root 'artifacts/project-ready-20261130'
[IO.Directory]::CreateDirectory($output)|Out-Null
$statePath=Join-Path $output 'demo-state.json'
$state=@{version=1;anchorUtc=[DateTime]::UtcNow.ToString('O');records=@{}}
if(Test-Path -LiteralPath $statePath){$old=Get-Content $statePath -Raw -Encoding UTF8|ConvertFrom-Json;$state.anchorUtc=$old.anchorUtc;foreach($p in $old.records.PSObject.Properties){$state.records[$p.Name]=$p.Value}}
function Remember([string]$key,$id){$state.records[$key]=$id;$state|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $statePath -Encoding UTF8}
function Api([string]$path,[hashtable]$headers,[string]$method='GET',$body=$null){
 $requestArgs=@{Uri=($ApiBaseUrl.TrimEnd('/')+$path);Headers=$headers;Method=$method}
 if($null -ne $body){$requestArgs.ContentType='application/json; charset=utf-8';$requestArgs.Body=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 12 -Compress))}
 try{Invoke-RestMethod @requestArgs}catch{if($_.Exception.Response){throw "HTTP $([int]$_.Exception.Response.StatusCode): $method $path"};throw}
}
function Multipart([string]$path,[hashtable]$headers,[string]$file,[hashtable]$fields,[string]$fileField='file'){
 Add-Type -AssemblyName System.Net.Http
 $client=[Net.Http.HttpClient]::new();$form=[Net.Http.MultipartFormDataContent]::new()
 try{
  $client.DefaultRequestHeaders.TryAddWithoutValidation('Authorization',$headers.Authorization)|Out-Null
  foreach($k in $fields.Keys){$form.Add([Net.Http.StringContent]::new([string]$fields[$k]),$k)}
  $content=[Net.Http.ByteArrayContent]::new([IO.File]::ReadAllBytes($file))
  $content.Headers.ContentType=[Net.Http.Headers.MediaTypeHeaderValue]::new($(if($file.EndsWith('.pdf')){'application/pdf'}else{'image/png'}))
  $form.Add($content,$fileField,[IO.Path]::GetFileName($file))
  $response=$client.PostAsync($ApiBaseUrl.TrimEnd('/')+$path,$form).GetAwaiter().GetResult()
  if(-not $response.IsSuccessStatusCode){throw "HTTP $([int]$response.StatusCode): upload $path"}
  $text=$response.Content.ReadAsStringAsync().GetAwaiter().GetResult();if($text){$text|ConvertFrom-Json}
 }finally{$form.Dispose();$client.Dispose()}
}
function Transition($entry,[string]$action){Api ('/admin/accountability/funds/'+$entry.id+'/transition') $script:adminHeaders 'POST' @{action=$action;rowVersion=$entry.rowVersion}}
$local=Get-Content -LiteralPath (Join-Path $root 'artifacts/workflow-demo/credentials.local.json') -Raw -Encoding UTF8|ConvertFrom-Json
$admin=$local.Accounts|Where-Object Role -EQ 'Admin'|Select-Object -First 1
$auth=Api '/auth/login' @{} 'POST' @{email=$admin.Email;password=$admin.Password}
$adminHeaders=@{Authorization='Bearer '+$auth.accessToken}
try{
 $programmes=(Api '/admin/programmes?pageSize=50' $adminHeaders).items
 $recipients=@();foreach($batch in @(Api '/admin/recipients' $adminHeaders)){foreach($row in $batch){$recipients+=,$row}}
 $now=[DateTime]::UtcNow
 $eligible=@($programmes|Where-Object {$_.status -in @('Upcoming','Ongoing','Completed') -and $_.currency -eq 'USD' -and $_.acceptsDonations -and [decimal]$_.targetAmount -gt 0 -and $_.donationOpensAtUtc -and $_.donationClosesAtUtc -and [DateTime]$_.donationOpensAtUtc -le $now -and [DateTime]$_.donationClosesAtUtc -gt $now})
 if(-not $Apply){[ordered]@{mode='Preview';eligibleCampaignIds=@($eligible.id);existingPosts=(Api '/admin/posts?pageSize=50' $adminHeaders).totalCount;plannedNewPosts=3;plannedApplications=5;plannedExpense='0.25 USD, explicitly fictional';configuredGiveAid=@($recipients|Where-Object {$_.isGiveAid -and $_.configured -and $_.isApproved}).Count -eq 1}|ConvertTo-Json -Depth 5;return}
 if(-not (Test-Path -LiteralPath (Join-Path $output 'database-before.json'))){throw 'Take and verify the development database backup before applying this fixture.'}
 $asset=Join-Path $root 'data/completion-demo'
 foreach($name in @('volunteer-cv.pdf','receipt-original.pdf','receipt-public.pdf','volunteer-orientation.png')){if(-not (Test-Path -LiteralPath (Join-Path $asset $name))){throw 'Generate and visually verify completion-demo assets first.'}}
 $giveAid=$recipients|Where-Object {$_.isGiveAid -and $_.configured -and $_.isApproved}|Select-Object -First 1
 $mappings=@()
 foreach($p in $eligible){
  $recipient=$recipients|Where-Object {$_.id -eq $p.paymentRecipientId -and $_.configured -and $_.isApproved}|Select-Object -First 1
  if(-not $recipient -and $ConfigureRecipients){
   $recipient=$recipients|Where-Object {-not $_.isGiveAid -and $_.ngoId -eq $p.ngoId -and $_.configured -and $_.isApproved}|Select-Object -First 1
   if(-not $recipient){$recipient=$giveAid}
   if($recipient){Api ('/admin/programmes/'+$p.id+'/recipient') $adminHeaders 'PUT' @{recipientId=$recipient.id;collectOnBehalf=[bool]$recipient.isGiveAid;rowVersion=$p.rowVersion}|Out-Null}
  }
  $info=Api ('/checkout?programmeId='+$p.id) @{}
  $mappings+=,[ordered]@{programmeId=$p.id;title=$p.title;canPay=$info.canPay;recipientName=$info.recipientName;collectOnBehalf=$info.collectOnBehalf;isCampaignSandboxTest=$info.isCampaignSandboxTest;issue=$info.issue}
 }
 $posts=(Api '/admin/posts?pageSize=50' $adminHeaders).items
 $specs=@(
  @{key='logistics';title='[Demo] Community Logistics Volunteer';publish=$true;close=$false},
  @{key='photographer';title='[Demo] Volunteer Photographer - Draft';publish=$false;close=$false},
  @{key='closed';title='[Demo] Previous Volunteer Intake';publish=$true;close=$true}
 )
 foreach($spec in $specs){
  $key='post-'+$spec.key
  $post=if($state.records[$key]){Api ('/admin/posts/'+$state.records[$key]) $adminHeaders}else{$posts|Where-Object {$_.programmeId -eq 7 -and $_.content.title -ceq $spec.title}|Select-Object -First 1}
  if(-not $post){
   $post=Api '/admin/posts' $adminHeaders 'POST' @{programmeId=7;kind='VolunteerOpening';title=$spec.title;summary='Local demonstration role: practice organizing supplies, supporting the activity coordinator, and welcoming volunteers.';bodyHtml='<h2>Join the volunteer team</h2><p>This is a <strong>fictional role for the local Give-AID demonstration</strong>. No real recruitment or organization affiliation is claimed.</p><h3>What you will do</h3><ul><li>Prepare a materials checklist.</li><li>Help organize sample school kits.</li><li>Welcome participants and record supply counts.</li></ul><h3>How to apply</h3><p>Sign in, complete the application form, and upload a PDF CV. Follow your application status in your account.</p>';openings=5;requirements='Clear communication, teamwork, and attention to detail. Orientation is provided.';location='Give-AID demonstration activity room';timeCommitment='Two hours on a weekend';benefits='Practice teamwork and activity coordination in this local demonstration.';deadline=[DateTimeOffset]::UtcNow.AddDays(21).ToOffset([TimeSpan]::FromHours(7)).ToString('O');publish=$spec.publish}
  }
  Remember $key $post.id
  if($spec.close -and $post.openingId){$opening=Api ('/admin/volunteers/opportunities/'+$post.openingId) $adminHeaders;if($opening.status -ne 'Closed'){Api ('/admin/posts/'+$post.id+'/close') $adminHeaders 'PUT' @{rowVersion=$post.rowVersion}|Out-Null}}
 }
 $recruitment=Api ('/admin/posts/'+$state.records['post-logistics']) $adminHeaders
 $members=@($local.Accounts|Where-Object {$_.Role -eq 'User' -and $_.Email.EndsWith('@demo.example.invalid')}|Sort-Object Email|Select-Object -First 5)
 if($members.Count -ne 5){throw 'Five existing fictional member fixtures are required.'}
 $statuses=@('Submitted','Screened','InterviewScheduled','Accepted','Rejected');$applications=@()
 for($i=0;$i -lt 5;$i++){
  $memberAuth=Api '/auth/login' @{} 'POST' @{email=$members[$i].Email;password=$members[$i].Password}
  $memberHeaders=@{Authorization='Bearer '+$memberAuth.accessToken}
  $application=(Api '/applications?pageSize=50' $memberHeaders).items|Where-Object opportunityId -EQ $recruitment.openingId|Select-Object -First 1
  if(-not $application){$application=Multipart ('/volunteer-opportunities/'+$recruitment.openingId+'/applications') $memberHeaders (Join-Path $asset 'volunteer-cv.pdf') @{fullName=('Demo Applicant '+($i+1));email=$members[$i].Email;phone='+1 202 555 0101';motivation='[Completion demo] I would like to help prepare checklists, organize materials, and support the volunteer team. This is a fictional application.'} 'cv'}
  Remember ('application-'+$i) $application.id
  $target=$statuses[$i];$path='/admin/volunteers/applications/'+$application.id
  $application=Api $path $adminHeaders
  if($application.motivation -notlike '[[]Completion demo[]]*'){throw 'An independently authored application was found; it was not modified.'}
  if($target -ne 'Submitted' -and $application.status -eq 'Submitted'){
   Api ($path+'/review') $adminHeaders 'PUT' @{status=$(if($target -eq 'Rejected'){'Rejected'}else{'Screened'});internalNotes='Completion demo: fictional candidate and review only.';rowVersion=$application.rowVersion}|Out-Null
   $application=Api $path $adminHeaders
  }
  if($target -in @('InterviewScheduled','Accepted') -and $application.status -eq 'Screened'){
   Api ($path+'/interview') $adminHeaders 'PUT' @{startsAt=[DateTimeOffset]::UtcNow.AddDays(7+$i).ToOffset([TimeSpan]::FromHours(7)).ToString('O');durationMinutes=30;mode='InPerson';location='Give-AID local demonstration room';contact='Demo coordinator - coordinator@example.invalid';instructions='Bring the sample CV. This is a fictional demonstration interview.';applicationRowVersion=$application.rowVersion}|Out-Null
   $application=Api $path $adminHeaders
  }
  if($target -eq 'Accepted' -and $application.status -eq 'InterviewScheduled'){
   Api ($path+'/review') $adminHeaders 'PUT' @{status='Accepted';internalNotes='Completion demo: selected fictional volunteer; no real hiring decision.';rowVersion=$application.rowVersion}|Out-Null
  }
  $application=Api $path $adminHeaders
  $applications+=,[ordered]@{id=$application.id;opportunityId=$application.opportunityId;status=$application.status;intendedStatus=$target;emailStatus=$application.interview.emailStatus}
  $memberAuth=$null;$memberHeaders=@{}
 }
 $entries=(Api '/admin/accountability/funds?programmeId=16&pageSize=50' $adminHeaders).items
 $expense=if($state.records['expense']){Api ('/admin/accountability/funds/'+$state.records['expense']) $adminHeaders}else{$entries|Where-Object title -CEQ '[Demo] Volunteer checklist printing'|Select-Object -First 1}
 if(-not $expense){$expense=Api '/admin/accountability/funds' $adminHeaders 'POST' @{programmeId=16;kind='Expense';amount='0.25';currency='USD';title='[Demo] Volunteer checklist printing';description='Fictional $0.25 expense demonstrating reconciliation and a public receipt in this local Sandbox project. No real supplier payment is claimed.';outcome='A sample volunteer checklist is ready for the demonstration.';reportedBy='Give-AID demonstration team';occurredAtUtc=[DateTime]::UtcNow.AddDays(-2).ToString('O')}}
 Remember 'expense' $expense.id
 if($expense.reviewStage -in @('Draft','Returned')){if(-not $expense.hasDocument){Multipart ('/admin/accountability/funds/'+$expense.id+'/document') $adminHeaders (Join-Path $asset 'receipt-original.pdf') @{rowVersion=$expense.rowVersion;publicCopy='false'}|Out-Null;$expense=Api ('/admin/accountability/funds/'+$expense.id) $adminHeaders};$expense=Transition $expense 'Submit'}
 if($expense.reviewStage -eq 'AwaitingReconciliation'){$expense=Transition $expense 'Reconcile'}
 if($expense.reviewStage -eq 'Reconciled'){$expense=Transition $expense 'Publish'}
 if(-not $expense.hasPublicDocument){Multipart ('/admin/accountability/funds/'+$expense.id+'/document') $adminHeaders (Join-Path $asset 'receipt-public.pdf') @{rowVersion=$expense.rowVersion;publicCopy='true'}|Out-Null;$expense=Api ('/admin/accountability/funds/'+$expense.id) $adminHeaders}
 if(-not $expense.documentPublicApproved){$expense=Transition $expense 'ApproveEvidence'}
 $updates=(Api '/admin/programmes/16/updates?pageSize=50' $adminHeaders).items
 $outcome=if($state.records['outcome']){Api ('/admin/programmes/16/updates/'+$state.records['outcome']) $adminHeaders}else{$updates|Where-Object title -CEQ '[Demo] Volunteer orientation prepared'|Select-Object -First 1}
 if(-not $outcome){$outcome=Api '/admin/programmes/16/updates' $adminHeaders 'POST' @{title='[Demo] Volunteer orientation prepared';content='The demonstration team prepared a packing checklist, orientation outline, and material-count sheet. This fictional outcome illustrates the local workflow and does not claim an actual community delivery.';updateType='Result';isPublished=$true}}
 Remember 'outcome' $outcome.id
 $photos=(Api ('/admin/gallery?programmeUpdateId='+$outcome.id+'&pageSize=50') $adminHeaders).items
 if(-not $photos.Count){Multipart '/admin/gallery' $adminHeaders (Join-Path $asset 'volunteer-orientation.png') @{programmeUpdateId=$outcome.id;caption='Demo illustration: orientation, preparation, and teamwork. No real activity is claimed.';displayOrder='0'}|Out-Null}
 $report=[ordered]@{mode='Applied';recruitmentPostId=$recruitment.id;opportunityId=$recruitment.openingId;applications=$applications;expenseId=$expense.id;outcomeId=$outcome.id;campaigns=$mappings;giveAidCheckout=($( $info=Api '/checkout' @{}; @{canPay=$info.canPay;recipientName=$info.recipientName;currency=$info.currency;issue=$info.issue} ));liveCaptureClaimed=$false}
 $report|ConvertTo-Json -Depth 8|Set-Content -Encoding UTF8 (Join-Path $output 'demo-result.json')
 $report|ConvertTo-Json -Depth 8
}finally{$local=$null;$admin=$null;$auth=$null;$adminHeaders=@{};$memberAuth=$null;$memberHeaders=@{}}
