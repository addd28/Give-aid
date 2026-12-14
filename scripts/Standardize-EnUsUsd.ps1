param([switch]$Apply)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$manifest = Get-Content -Raw -Encoding UTF8 -LiteralPath (Join-Path $root 'data/en-us-usd-review.json') | ConvertFrom-Json
if ($manifest.database -cne 'GiveAidDB_Development') { throw 'Unexpected review database.' }
$allowed = @{
    ContentPages=@('Title','Body'); Causes=@('Name','Description'); Ngos=@('Name','Description','Address')
    Programmes=@('Title','Description','Location','Currency','TargetAmount'); ProgrammeUpdates=@('Title','Content')
    Partners=@('Name','Description'); TeamMembers=@('FullName','Position','Bio'); GalleryImages=@('Caption'); SiteSettings=@('ContactContent','DefaultCurrency')
}
$db = [Data.SqlClient.SqlConnection]::new('Server=localhost;Database=GiveAidDB_Development;Integrated Security=True;Encrypt=True;TrustServerCertificate=True')
$db.Open()
function Command([string]$sql, $transaction) { $cmd=$db.CreateCommand(); $cmd.CommandText=$sql; $cmd.CommandTimeout=120; if($transaction){$cmd.Transaction=$transaction}; return $cmd }
function HistoryHash($transaction) {
    $cmd=Command "SELECT CONVERT(varchar(64),HASHBYTES('SHA2_256',(SELECT * FROM dbo.Donations ORDER BY Id FOR JSON PATH,INCLUDE_NULL_VALUES)),2)+'/'+CONVERT(varchar(64),HASHBYTES('SHA2_256',(SELECT * FROM dbo.PaymentTransactions ORDER BY Id FOR JSON PATH,INCLUDE_NULL_VALUES)),2)" $transaction
    return [string]$cmd.ExecuteScalar()
}
$backupPath=$null
try {
    if($Apply) {
        $backupDirectory=[string](Command "SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'))" $null).ExecuteScalar()
        if(-not $backupDirectory){throw 'Cannot determine SQL Server backup directory.'}
        $backupPath=Join-Path $backupDirectory ('GiveAid_before_enUS_USD_'+[DateTime]::UtcNow.ToString('yyyyMMdd_HHmmss')+'_'+[Guid]::NewGuid().ToString('N')+'.bak')
        $cmd=Command 'BACKUP DATABASE [GiveAidDB_Development] TO DISK=@path WITH COPY_ONLY,CHECKSUM' $null
        [void]$cmd.Parameters.AddWithValue('@path',$backupPath);[void]$cmd.ExecuteNonQuery()
        $cmd=Command 'RESTORE VERIFYONLY FROM DISK=@path WITH CHECKSUM' $null
        [void]$cmd.Parameters.AddWithValue('@path',$backupPath);[void]$cmd.ExecuteNonQuery()
    }
    $tx=$db.BeginTransaction([Data.IsolationLevel]::Serializable)
    $before=HistoryHash $tx; $changes=@();$skipped=@()
    try {
        foreach($edit in $manifest.edits) {
            $table=[string]$edit.table;$fields=@($edit.fields.PSObject.Properties)
            if(-not $allowed.ContainsKey($table) -or [int]$edit.id -le 0){throw 'Unrecognized record.'}
            foreach($field in $fields){if($field.Name -cnotin $allowed[$table]){throw 'Unrecognized field.'}}
            $columns=@($fields.Name)
            $identityField=if($table -eq 'Programmes'){'Title'}elseif($table -in @('Ngos','Causes','Partners')){'Name'}else{$null}
            if($identityField -and $identityField -notin $columns){$columns+=,$identityField}
            $cmd=Command ('SELECT '+(($columns|ForEach-Object{'['+$_+']'})-join ',')+' FROM dbo.['+$table+'] WITH(UPDLOCK,HOLDLOCK) WHERE Id=@id') $tx
            [void]$cmd.Parameters.AddWithValue('@id',[int]$edit.id);$reader=$cmd.ExecuteReader()
            if(-not $reader.Read()){$reader.Close();throw "Missing record $table/$($edit.id)."}
            if($identityField -and $edit.identity -and [string]$reader[$identityField] -cne [string]$edit.identity -and [string]$reader[$identityField] -cne [string]$edit.fields.$identityField.after){$reader.Close();$skipped+=,"$table/$($edit.id): identity changed";continue}
            $pending=@()
            foreach($field in $fields) {
                $value=if($reader.IsDBNull($reader.GetOrdinal($field.Name))){$null}elseif($field.Name -eq 'TargetAmount'){([decimal]$reader[$field.Name]).ToString('F2',[Globalization.CultureInfo]::InvariantCulture)}else{[string]$reader[$field.Name]}
                if([string]::Equals($value,[string]$field.Value.after,[StringComparison]::Ordinal)){continue}
                $matchesReviewed = [string]::Equals($value,[string]$field.Value.before,[StringComparison]::Ordinal) -or
                    ($null -ne $field.Value.previous -and [string]::Equals($value,[string]$field.Value.previous,[StringComparison]::Ordinal))
                if(-not $matchesReviewed){$skipped+=,"$table/$($edit.id)/$($field.Name): independently edited";continue}
                $pending+=,[pscustomobject]@{Name=$field.Name;Before=$value;After=$field.Value.after}
            }
            $reader.Close()
            if(-not $pending.Count){continue}
            $changes+=,[pscustomobject]@{Table=$table;Id=$edit.id;Fields=$pending}
            if(-not $Apply){continue}
            $cmd=Command '' $tx;$assignments=@();$index=0
            foreach($field in $pending) {
                $parameter='@v'+$index++;$assignments+=,('['+$field.Name+']='+$parameter)
                if($field.Name -eq 'TargetAmount'){$p=$cmd.Parameters.Add($parameter,[Data.SqlDbType]::Decimal);$p.Precision=18;$p.Scale=2;$p.Value=[decimal]::Parse([string]$field.After,[Globalization.CultureInfo]::InvariantCulture)}
                else{[void]$cmd.Parameters.Add($parameter,[Data.SqlDbType]::NVarChar,-1);$cmd.Parameters[$parameter].Value=if($null -eq $field.After){[DBNull]::Value}else{$field.After}}
            }
            [void]$cmd.Parameters.AddWithValue('@id',[int]$edit.id)
            $cmd.CommandText='UPDATE dbo.['+$table+'] SET '+($assignments -join ',')+' WHERE Id=@id'
            if($cmd.ExecuteNonQuery() -ne 1){throw 'Unexpected update count.'}
        }
        $after=HistoryHash $tx
        if($before -cne $after){throw 'Historical financial records changed. Rolling back.'}
        $report=[ordered]@{Mode=$(if($Apply){'Applied'}else{'Preview'});ChangedRecords=$changes.Count;SkippedFields=$skipped;FinancialHistoryUnchanged=($before -ceq $after);HistoryHash=$before;DatabaseBackup=$backupPath;Changes=$changes}
        $directory=Join-Path $root 'artifacts/en-us-usd-20261130';[void](New-Item -ItemType Directory -Force -Path $directory)
        $report|ConvertTo-Json -Depth 12|Set-Content -Encoding UTF8 -LiteralPath (Join-Path $directory ('data-'+$(if($Apply){'applied'}else{'preview'})+'-'+[DateTime]::UtcNow.ToString('yyyyMMdd-HHmmss-fff')+'.json'))
        if($Apply){$tx.Commit()}else{$tx.Rollback()}
        [pscustomobject]@{Mode=$report.Mode;ChangedRecords=$changes.Count;SkippedFields=$skipped.Count;FinancialHistoryUnchanged=$true;DatabaseBackup=$backupPath}|ConvertTo-Json
    }catch{try{$tx.Rollback()}catch{};throw}
}finally{$db.Dispose()}
