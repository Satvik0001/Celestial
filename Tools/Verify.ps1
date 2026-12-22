param(
    [string] $Editor = 'C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Unity.exe',
    [ValidateRange(1,1000000)][int] $Seeds = 3000,
    [switch] $NoGraphics
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..')).Path
if (-not (Test-Path -LiteralPath $Editor)) { throw 'Supply the Unity executable path with -Editor.' }
if (Test-Path -LiteralPath (Join-Path $project 'Temp/UnityLockfile')) {
    throw 'The Unity project is open. Run from a separate source copy or close this project first.'
}
$results = Join-Path $project ('TestResults/' + (Get-Date -Format yyyyMMdd-HHmmss))
New-Item -ItemType Directory -Path $results -Force | Out-Null
foreach ($mode in @('EditMode','PlayMode')) {
    $xml = Join-Path $results "$mode.xml"
    $log = Join-Path $results "$mode.log"
    $arguments = "-batchmode -projectPath `"$project`" -logFile `"$log`" -runTests -testPlatform $mode -testResults `"$xml`""
    if ($NoGraphics) { $arguments += ' -nographics' }
    $process = Start-Process -WindowStyle Hidden -FilePath $Editor -ArgumentList $arguments -Wait -PassThru
    if ($process.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $xml)) { throw "Check $log and $xml" }
    $report = ([xml](Get-Content -LiteralPath $xml -Raw)).'test-run'
    if ([int]$report.total -eq 0 -or $report.result -ne 'Passed') { throw "Test failure in $xml" }
    Write-Output "$mode passed $($report.passed) tests"
}
dotnet run --project (Join-Path $project 'Tools/Benchmark/Benchmark.csproj') -c Release -- $Seeds |
    Tee-Object -FilePath (Join-Path $results 'benchmark.txt')
if ($LASTEXITCODE -ne 0) { throw 'Puzzle benchmark failed.' }
Write-Output "Saved results in $results"
