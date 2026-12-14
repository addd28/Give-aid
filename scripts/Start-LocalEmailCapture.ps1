param(
    [ValidateRange(1024, 65535)][int]$Port = 1025,
    [switch]$Once
)
$ErrorActionPreference = 'Stop'
$captureRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..\artifacts\email-capture'))
[IO.Directory]::CreateDirectory($captureRoot) | Out-Null
$listener = New-Object System.Net.Sockets.TcpListener([Net.IPAddress]::Loopback, $Port)
$captured = 0
function Read-CaptureLine($reader) {
    $pendingRead = $reader.ReadLineAsync()
    $deadline = [DateTime]::UtcNow.AddSeconds(15)
    while (-not $pendingRead.IsCompleted) {
        if ([DateTime]::UtcNow -ge $deadline) { throw 'SMTP client timed out.' }
        Start-Sleep -Milliseconds 50
    }
    return $pendingRead.GetAwaiter().GetResult()
}
try {
    $listener.Start()
    Write-Output "Local SMTP capture listening on 127.0.0.1:$Port. No messages are relayed."
    Write-Output "Captured .eml files: $captureRoot"
    while ($true) {
        $pendingClient = $listener.AcceptTcpClientAsync()
        while (-not $pendingClient.IsCompleted) { Start-Sleep -Milliseconds 100 }
        $client = $pendingClient.GetAwaiter().GetResult()
        $stream = $null; $reader = $null; $writer = $null
        try {
            $stream = $client.GetStream()
            $reader = New-Object IO.StreamReader($stream, [Text.Encoding]::UTF8, $false, 4096, $true)
            $writer = New-Object IO.StreamWriter($stream, [Text.Encoding]::ASCII, 4096, $true)
            $writer.NewLine = "`r`n"; $writer.AutoFlush = $true
            $hasSender = $false; $hasRecipient = $false
            $writer.WriteLine('220 GIVE-AID local capture')
            while ($null -ne ($line = Read-CaptureLine $reader)) {
                if ($line.StartsWith('EHLO ', [StringComparison]::OrdinalIgnoreCase) -or $line.StartsWith('HELO ', [StringComparison]::OrdinalIgnoreCase)) {
                    $writer.WriteLine("250-local capture`r`n250 8BITMIME")
                } elseif ($line.StartsWith('MAIL FROM:', [StringComparison]::OrdinalIgnoreCase)) {
                    $hasSender = $true; $hasRecipient = $false; $writer.WriteLine('250 Sender accepted locally')
                } elseif ($line.StartsWith('RCPT TO:', [StringComparison]::OrdinalIgnoreCase) -and $hasSender) {
                    $hasRecipient = $true; $writer.WriteLine('250 Recipient captured locally')
                } elseif ($line -eq 'DATA' -and $hasRecipient) {
                    $writer.WriteLine('354 Send message, end with a single dot')
                    $buffer = New-Object Text.StringBuilder
                    $complete = $false
                    while ($null -ne ($part = Read-CaptureLine $reader)) {
                        if ($part -eq '.') { $complete = $true; break }
                        if ($part.StartsWith('..')) { $part = $part.Substring(1) }
                        [void]$buffer.Append($part).Append("`r`n")
                        if ($buffer.Length -gt 2MB) { throw 'Capture message exceeds the local limit.' }
                    }
                    if (-not $complete) { throw 'SMTP client disconnected before completing DATA.' }
                    $fileName = [Guid]::NewGuid().ToString('N') + '.eml'
                    $filePath = Join-Path $captureRoot $fileName
                    $file = [IO.File]::Open($filePath, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
                    try { $mailBytes = [Text.Encoding]::UTF8.GetBytes($buffer.ToString()); $file.Write($mailBytes, 0, $mailBytes.Length) }
                    finally { $file.Dispose() }
                    $captured++
                    $writer.WriteLine('250 Message saved locally')
                    Write-Output "Captured email: $fileName"
                    $hasSender = $false; $hasRecipient = $false
                } elseif ($line -eq 'RSET') {
                    $hasSender = $false; $hasRecipient = $false; $writer.WriteLine('250 Reset')
                } elseif ($line -eq 'NOOP') {
                    $writer.WriteLine('250 OK')
                } elseif ($line -eq 'QUIT') {
                    $writer.WriteLine('221 Bye'); break
                } else { $writer.WriteLine('503 Unsupported command or invalid sequence') }
            }
        } catch {
            if ($writer) { try { $writer.WriteLine('451 Local capture could not accept the message') } catch {} }
            Write-Warning 'A local SMTP session ended without confirmation. Check the capture folder before retrying.'
        } finally {
            if ($writer) { $writer.Dispose() }; if ($reader) { $reader.Dispose() }
            if ($stream) { $stream.Dispose() }; $client.Dispose()
        }
        if ($Once -and $captured -ge 1) { break }
    }
} finally { $listener.Stop() }
