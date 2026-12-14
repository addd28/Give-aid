param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$taskRoot = Split-Path $PSScriptRoot -Parent
$taskManifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $taskRoot 'data/english-content-review.json') | ConvertFrom-Json
if ($taskManifest.database -cne 'GiveAidDB_Development') { throw 'Unexpected review database.' }
$taskAllowed = @{
    ContentPages=@('Title','Body'); Causes=@('Name','Description'); Ngos=@('Name','Description','Address')
    Programmes=@('Title','Description','Location'); ProgrammeUpdates=@('Title','Content')
    Partners=@('Name','Description'); TeamMembers=@('FullName','Position','Bio'); GalleryImages=@('Caption'); SiteSettings=@('ContactContent')
}
$taskConnection = [System.Data.SqlClient.SqlConnection]::new('Server=localhost;Database=GiveAidDB_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True')
$taskConnection.Open()
$taskTransaction = $taskConnection.BeginTransaction()
$taskBackup = @()
$taskChanged = 0
try {
    foreach ($taskEdit in $taskManifest.edits) {
        $taskTable = [string]$taskEdit.table
        if (-not $taskAllowed.ContainsKey($taskTable) -or [int]$taskEdit.id -le 0) { throw 'Unrecognised review record.' }
        $taskFields = @($taskEdit.fields.PSObject.Properties)
        foreach ($taskField in $taskFields) { if ($taskField.Name -cnotin $taskAllowed[$taskTable]) { throw 'Unrecognised content field.' } }
        $taskCommand = $taskConnection.CreateCommand()
        $taskCommand.Transaction = $taskTransaction
        $taskLock = if ($Apply) {' WITH (UPDLOCK,HOLDLOCK)'} else {''}
        $taskCommand.CommandText = 'SELECT '+(($taskFields | ForEach-Object {'['+$_.Name+']'}) -join ',')+' FROM dbo.['+$taskTable+']'+$taskLock+' WHERE Id=@id'
        [void]$taskCommand.Parameters.Add('@id',[System.Data.SqlDbType]::Int)
        $taskCommand.Parameters['@id'].Value = [int]$taskEdit.id
        $taskReader = $taskCommand.ExecuteReader()
        if (-not $taskReader.Read()) { $taskReader.Close(); throw "Missing record: $taskTable/$($taskEdit.id)" }
        $taskChanges = @()
        foreach ($taskField in $taskFields) {
            $taskValue = if ($taskReader.IsDBNull($taskReader.GetOrdinal($taskField.Name))) {$null} else {[string]$taskReader[$taskField.Name]}
            $taskExpected = $taskField.Value.before
            $taskAfter = $taskField.Value.after
            if ([string]::Equals($taskValue,$taskAfter,[System.StringComparison]::Ordinal) -and (($null -eq $taskValue) -eq ($null -eq $taskAfter))) { continue }
            if (-not [string]::Equals($taskValue,$taskExpected,[System.StringComparison]::Ordinal) -or (($null -eq $taskValue) -ne ($null -eq $taskExpected))) {
                $taskReader.Close(); throw "Independently edited content: $taskTable/$($taskEdit.id)/$($taskField.Name). Transaction rolled back."
            }
            $taskChanges += [pscustomobject]@{Name=$taskField.Name;Before=$taskValue;After=$taskAfter}
        }
        $taskReader.Close()
        if ($taskChanges.Count -eq 0) { continue }
        $taskChanged++
        $taskBackup += [pscustomobject]@{Table=$taskTable;Id=$taskEdit.id;Fields=$taskChanges}
        if (-not $Apply) { continue }
        $taskUpdate = $taskConnection.CreateCommand()
        $taskUpdate.Transaction = $taskTransaction
        $taskAssignments = @()
        for ($taskIndex=0;$taskIndex -lt $taskChanges.Count;$taskIndex++) {
            $taskChange=$taskChanges[$taskIndex];$taskParam='@v'+$taskIndex
            $taskAssignments += '['+$taskChange.Name+']='+$taskParam
            [void]$taskUpdate.Parameters.Add($taskParam,[System.Data.SqlDbType]::NVarChar,-1)
            $taskUpdate.Parameters[$taskParam].Value=if($null -eq $taskChange.After){[DBNull]::Value}else{$taskChange.After}
        }
        [void]$taskUpdate.Parameters.Add('@id',[System.Data.SqlDbType]::Int)
        $taskUpdate.Parameters['@id'].Value=[int]$taskEdit.id
        $taskUpdate.CommandText='UPDATE dbo.['+$taskTable+'] SET '+($taskAssignments -join ',')+' WHERE Id=@id'
        if ($taskUpdate.ExecuteNonQuery() -ne 1) { throw 'Unexpected update count.' }
    }
    if ($Apply) {
        $taskArtifact = Join-Path $taskRoot 'artifacts/english-review'
        [void](New-Item -ItemType Directory -Force -Path $taskArtifact)
        if ($taskChanged -gt 0) {
            $taskBackup | ConvertTo-Json -Depth 8 | Set-Content -Encoding UTF8 -LiteralPath (Join-Path $taskArtifact ('content-backup-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'-'+[Guid]::NewGuid().ToString('N')+'.json'))
        }
        $taskTransaction.Commit()
    } else { $taskTransaction.Rollback() }
    [pscustomobject]@{Mode=$(if($Apply){'Applied'}else{'Read-only plan'});ChangedRecords=$taskChanged;ReviewedRecords=$taskManifest.edits.Count;Database=$taskManifest.database} | ConvertTo-Json
} catch { try {$taskTransaction.Rollback()} catch {}; throw } finally {$taskConnection.Dispose()}
