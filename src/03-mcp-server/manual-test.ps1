# Manual test: start the MCP server and send raw JSON-RPC messages over stdin, print what comes back on stdout.
# Usage (from this folder):  dotnet build ; ./manual-test.ps1
$dll = Join-Path $PSScriptRoot 'bin\Debug\net10.0\03-mcp-server.dll'
if (-not (Test-Path $dll)) { throw "Build first: dotnet build" }

$psi = [System.Diagnostics.ProcessStartInfo]::new('dotnet', "`"$dll`"")
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.RedirectStandardError = $true
$psi.UseShellExecute = $false
$proc = [System.Diagnostics.Process]::Start($psi)

function Send([string]$json, [bool]$expectReply = $true) {
    Write-Output ">>> $json"
    $proc.StandardInput.WriteLine($json)
    $proc.StandardInput.Flush()
    if ($expectReply) {
        $line = $proc.StandardOutput.ReadLine()
        Write-Output "<<< $line"
        Write-Output ''
    }
}

Send '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"manual-test","version":"1.0"}}}'
Send '{"jsonrpc":"2.0","method":"notifications/initialized"}' $false
Send '{"jsonrpc":"2.0","id":2,"method":"tools/list"}'
Send '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"search_documents","arguments":{"query":"cleaning invoice"}}}'
Send '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"get_document","arguments":{"id":"DOC-005"}}}'
Send '{"jsonrpc":"2.0","id":5,"method":"tools/call","params":{"name":"get_document","arguments":{"id":"DOC-999"}}}'

$proc.StandardInput.Close()   # closing stdin tells the server to stop
if (-not $proc.WaitForExit(5000)) { $proc.Kill() }
Write-Output "server exit code: $($proc.ExitCode)"
