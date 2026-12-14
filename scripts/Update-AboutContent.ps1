param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskApi = 'http://localhost:5080/api'
$taskManifest = Get-Content -LiteralPath (Join-Path $taskRoot 'data/showcase/about-content.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$taskPages = @()
foreach ($taskInput in $taskManifest.pages) {
    $taskCurrent = Invoke-RestMethod "$taskApi/pages/$($taskInput.slug)"
    $taskBody = $taskInput.paragraphs -join "`n`n"
    if ($taskBody.Length -gt 50000 -or $taskBody.Length -lt 500) { throw "Invalid content length: $($taskInput.slug)" }
    if ($taskCurrent.body -cne $taskInput.expectedBody -and $taskCurrent.body -cne $taskBody) {
        throw "Page has independently edited content: $($taskInput.slug). No overwrite performed."
    }
    $taskPages += [pscustomobject]@{ Slug = $taskInput.slug; Before = $taskCurrent; Body = $taskBody; Changed = $taskCurrent.body -cne $taskBody }
}
if (-not $Apply) {
    $taskPages | Select-Object Slug,Changed,@{Name='Characters';Expression={$_.Body.Length}}
    'Read-only plan. Use -Apply to update the existing CMS pages.'
    return
}
$taskState = Get-Content -LiteralPath (Join-Path $taskRoot 'artifacts/workflow-demo/credentials.local.json') -Raw -Encoding UTF8 | ConvertFrom-Json
$taskAdmin = $taskState.Accounts | Where-Object { $_.Email -eq 'admin@demo.example.invalid' -and $_.Role -eq 'Admin' }
if (-not $taskAdmin) { throw 'Local demo admin credentials are unavailable.' }
$taskLoginBody = @{email=$taskAdmin.Email;password=$taskAdmin.Password} | ConvertTo-Json
$taskSession = Invoke-RestMethod "$taskApi/auth/login" -Method POST -ContentType 'application/json' -Body $taskLoginBody
$taskHeaders = @{Authorization='Bearer '+$taskSession.accessToken}
$taskArtifact = Join-Path $taskRoot 'artifacts/about-content'
[void](New-Item -ItemType Directory -Force -Path $taskArtifact)
$taskStamp = [DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')
[System.IO.File]::WriteAllText((Join-Path $taskArtifact "before-$taskStamp.json"), (($taskPages | ForEach-Object {$_.Before}) | ConvertTo-Json -Depth 8), [System.Text.UTF8Encoding]::new($false))
$taskUpdated = 0
foreach ($taskPage in $taskPages) {
    if (-not $taskPage.Changed) { continue }
    $taskPayload = @{slug=$taskPage.Slug;title=$taskPage.Before.title;body=$taskPage.Body;isPublished=$true;rowVersion=$taskPage.Before.rowVersion} | ConvertTo-Json
    $null = Invoke-RestMethod "$taskApi/admin/pages/$($taskPage.Before.id)" -Method PUT -Headers $taskHeaders -ContentType 'application/json; charset=utf-8' -Body ([System.Text.Encoding]::UTF8.GetBytes($taskPayload))
    $taskPublic = Invoke-RestMethod "$taskApi/pages/$($taskPage.Slug)"
    if ($taskPublic.body -cne $taskPage.Body) { throw "Public content differs: $($taskPage.Slug)" }
    $taskUpdated++
}
$taskResult = [ordered]@{Updated=$taskUpdated;AlreadyCurrent=$taskPages.Count-$taskUpdated;PublicPagesVerified=$taskPages.Count;Slugs=@($taskPages.Slug);Api=$taskApi}
$taskResultJson = $taskResult | ConvertTo-Json -Depth 5
[System.IO.File]::WriteAllText((Join-Path $taskArtifact "result-$taskStamp.json"),$taskResultJson,[System.Text.UTF8Encoding]::new($false))
$taskResultJson
