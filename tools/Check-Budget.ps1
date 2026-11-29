# Fails when the app grows past its size budgets. Run by build.ps1 after every build; can also be run alone.
# Raising a budget is a deliberate decision: change the number here AND add a BUDGET line to docs\DECISIONS.md.

$ErrorActionPreference = 'Stop'

$MaxExeKB       = 450     # dist\Fedatather.exe
$MaxSourceLines = 10000  # src\*.cs + src\scripts\*

$root = Split-Path $PSScriptRoot -Parent
$exe  = Join-Path $root 'dist\Fedatather.exe'
if (-not (Test-Path $exe)) { throw "No $exe; run build.ps1 first." }

$exeKB = [Math]::Ceiling((Get-Item $exe).Length / 1KB)
$files = @(Get-ChildItem (Join-Path $root 'src\*.cs')) + @(Get-ChildItem (Join-Path $root 'src\scripts') -File)
$lines = 0
foreach ($f in $files) { $lines += @(Get-Content $f.FullName).Count }

$failed = $false
foreach ($b in @(
        @{ Name = 'Exe size';     Value = $exeKB; Max = $MaxExeKB;       Unit = 'KB' },
        @{ Name = 'Source lines'; Value = $lines; Max = $MaxSourceLines; Unit = 'lines' })) {
    $pct = [Math]::Round(100 * $b.Value / $b.Max)
    $msg = '{0,-13} {1,7:N0} / {2:N0} {3} ({4}%)' -f $b.Name, $b.Value, $b.Max, $b.Unit, $pct
    if ($b.Value -gt $b.Max) { Write-Host "OVER BUDGET  $msg" -ForegroundColor Red; $failed = $true }
    else { Write-Host "Budget ok    $msg" }
}

if ($failed) {
    throw 'Over budget. Remove or simplify something, or raise the budget deliberately (see docs\SCOPE.md).'
}
