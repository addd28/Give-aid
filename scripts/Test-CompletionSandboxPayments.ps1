[CmdletBinding()]
param([switch]$Reconcile)
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$output=Join-Path $root 'artifacts/project-ready-20261130'
[IO.Directory]::CreateDirectory($output)|Out-Null
$file=Join-Path $output 'sandbox-payments.local.json'
$local=Get-Content (Join-Path $root 'artifacts/workflow-demo/credentials.local.json') -Raw -Encoding UTF8|ConvertFrom-Json
$member=$local.Accounts|Where-Object {$_.Role -eq 'User' -and $_.Email.EndsWith('@demo.example.invalid')}|Sort-Object Email|Select-Object -First 1
$headers=@{}
function Api([string]$path,[string]$method='GET',$body=$null){
 $parameters=@{Uri=('http://localhost:5080/api'+$path);Method=$method;Headers=$headers}
 if($null -ne $body){$parameters.ContentType='application/json; charset=utf-8';$parameters.Body=[Text.Encoding]::UTF8.GetBytes(($body|ConvertTo-Json -Depth 8 -Compress))}
 try{Invoke-RestMethod @parameters}catch{if($_.Exception.Response){throw "HTTP $([int]$_.Exception.Response.StatusCode): $method $path"};throw}
}
try{
 $auth=Api '/auth/login' 'POST' @{email=$member.Email;password=$member.Password}
 $headers.Authorization='Bearer '+$auth.accessToken
 $states=@()
 $previous=@();if(Test-Path $file){foreach($batch in @(Get-Content $file -Raw -Encoding UTF8|ConvertFrom-Json)){foreach($row in $batch){$previous+=,$row}}}
 foreach($spec in @(@{key='giveaid';amount='2.50';programmeId=$null;isGiveAidSupport=$true},@{key='campaign';amount='1.25';programmeId=16;isGiveAidSupport=$false})){
  $saved=$previous|Where-Object key -EQ $spec.key|Select-Object -First 1
  if($saved){$donation=(Api ('/donations/'+$saved.donationId)).donation}else{
   $donation=Api '/donations' 'POST' @{programmeId=$spec.programmeId;isGiveAidSupport=$spec.isGiveAidSupport;amount=$spec.amount;currency='USD';isAnonymous=$false;message='[Completion demo] Authorized PayPal Sandbox end-to-end verification.';idempotencyKey=('completion-'+$spec.key+'-20261130-v1')}
  }
  if($donation.currency -ne 'USD' -or [decimal]$donation.amount -ne [decimal]$spec.amount){throw 'The server donation amount/currency differs from the planned Sandbox test.'}
  $result=$null
  if($donation.status -ne 'Paid'){
   $result=Api ('/paypal/donations/'+$donation.id+'/'+$(if($Reconcile){'capture'}else{'mobile-order'})) 'POST' @{}
  }
  $detail=Api ('/donations/'+$donation.id)
  $attempt=$detail.payments|Where-Object provider -EQ 'PayPalSandbox'|Select-Object -First 1
  $approval=if($result.approvalUrl){$result.approvalUrl}elseif($saved){$saved.approvalUrl}else{$null}
  $states+=,[ordered]@{key=$spec.key;donationId=$donation.id;programmeId=$spec.programmeId;amount=$spec.amount;currency='USD';recipientName=$detail.donation.recipientName;status=$detail.donation.status;orderId=$attempt.payPalOrderId;captureId=$attempt.providerReference;paymentStatus=$attempt.status;approvalUrl=$approval;issue=$result.issue;verifiedPaid=($detail.donation.status -eq 'Paid' -and $attempt.status -eq 'Succeeded' -and $attempt.providerReference)}
  $states|ConvertTo-Json -Depth 8|Set-Content -LiteralPath $file -Encoding UTF8
 }
 $states|ConvertTo-Json -Depth 8
}finally{$local=$null;$member=$null;$auth=$null;$headers=@{}}
