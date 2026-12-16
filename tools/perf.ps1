# Busiest match, measured in the development build: 1 host (1920x1080 window) and 5 headless players.
# Result: perf.txt, also printed. Build first (Builds/Client), see docs/QUALITY.md section 3.
param([int]$Players = 6)
$exe = Join-Path $PSScriptRoot "..\unity\Builds\Client\BustWars.exe"
$out = "$env:USERPROFILE\AppData\LocalLow\DefaultCompany\Bust Wars\perf.txt"
Remove-Item $out -ErrorAction Ignore
$bench = Start-Process $exe -PassThru -ArgumentList "-bwhost", "-bwbench", $Players, "-logFile", "$env:TEMP\bw_bench.log"
Start-Sleep 8
$others = for ($i = 1; $i -lt $Players; $i++) {
    Start-Process $exe -PassThru -ArgumentList "-batchmode", "-nographics", "-bwjoin", "127.0.0.1", "-logFile", "$env:TEMP\bw_bench_$i.log"
    Start-Sleep 1
}
if (-not $bench.WaitForExit(240000)) { "Timeout"; Stop-Process -Id $bench.Id }
$others | ForEach-Object { if (-not $_.HasExited) { Stop-Process -Id $_.Id } }
if (Test-Path $out) { Get-Content $out } else { "No result"; Get-Content "$env:TEMP\bw_bench.log" -Tail 20 }
"Exceptions: " + (Select-String -Path "$env:TEMP\bw_bench*.log" -Pattern "Exception").Count
