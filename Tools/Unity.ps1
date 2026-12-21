[CmdletBinding()]
param(
    [ValidateSet('Inspect','Prepare','Build','EditMode','PlayMode','Compile','CheckArt')]
    [string]$Task = 'Build',
    [string]$Editor = 'C:\Program Files\Unity\Hub\Editor\6000.3.17f1\Editor\Unity.exe',
    [ValidatePattern('^[a-zA-Z0-9._-]{1,36}$')][string]$Tag = 'Test-1.1',
    [switch]$Graphics
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$project = Join-Path $root 'Unity'
$work = Join-Path $root 'QA\Work'
[IO.Directory]::CreateDirectory($work) | Out-Null
if (-not (Test-Path -LiteralPath $Editor)) { throw "Unity 6000.3.17f1 не найден в $Editor" }
if ($Tag -in ('.', '..')) { throw 'Укажите имя сборки' }
$log = Join-Path $work "$Task-$Tag.log"
$xml = Join-Path $work "$Task-$Tag.xml"
$began = [DateTime]::UtcNow
$arguments = @('-batchmode','-projectPath',$project,'-job-worker-count','2','-logFile',$log)
if (!$Graphics) { $arguments += '-nographics' }
if ($Task -in 'EditMode','PlayMode') {
    $arguments += @('-runTests','-testPlatform',$Task,'-testResults',$xml)
} else {
    $arguments += '-quit'
    if ($Task -ne 'Compile') { $arguments += @('-executeMethod',"Abyss.Editor.Delivery.$Task",'-releaseTag',$Tag) }
}
Write-Output "Unity $Task | $log"
& $Editor @arguments | Out-Null
$code = $LASTEXITCODE
if (Test-Path -LiteralPath $log) {
    Select-String -LiteralPath $log -Pattern 'error CS|ABYSS |Aborting|Build completed|: error |Exception:|Tests completed' |
        Select-Object -Last 25 | ForEach-Object { $_.Line }
    Get-Content -LiteralPath $log -Tail 4
    $shaderFault=Select-String -LiteralPath $log -Pattern '^Shader error in ' | Select-Object -First 1
    if ($shaderFault) { throw $shaderFault.Line }
}
if ($Task -in 'EditMode','PlayMode') {
    if (!(Test-Path -LiteralPath $xml) -or (Get-Item -LiteralPath $xml).LastWriteTimeUtc -lt $began) {
        throw "Unity не вернул свежий отчёт $xml"
    }
    $result = ([xml](Get-Content -LiteralPath $xml -Raw -Encoding UTF8)).'test-run'
    Write-Output "Tests | $($result.result) | $($result.passed)/$($result.total)"
    if ($result.result -ne 'Passed' -or [int]$result.passed -lt 1) {
        $result.SelectNodes('.//test-case[@result="Failed"]') | Select-Object -First 6 |
            ForEach-Object { Write-Output "$($_.name) | $($_.failure.message.InnerText)" }
        exit 1
    }
}
exit $code
