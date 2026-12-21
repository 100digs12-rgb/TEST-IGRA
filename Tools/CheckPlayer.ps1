[CmdletBinding()]
param(
    [ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9._-]{0,35}$')][string]$Tag='baseline',
    [ValidatePattern('^[a-zA-Z0-9_-]{1,32}$')][string]$Suite='gallery',
    [ValidateRange(960,3840)][int]$Width=1280,
    [ValidateRange(540,2160)][int]$Height=720,
    [ValidateRange(0,3)][int]$Tier=1,
    [switch]$Headless,
    [ValidateSet(0,30,60,120)][int]$Fps=0,
    [switch]$Film
)
$ErrorActionPreference='Stop'
if ($Tag -in 'Test-1.0','Test-1.1','Test-1.1-Preview') { throw 'В итоговой сборке нет встроенного тестового проигрывателя' }
$root=Split-Path -Parent $PSScriptRoot
$folder=Join-Path $root "Builds\Windows\$Tag"
$game=Join-Path $folder 'TestGame.exe'
if (!(Test-Path -LiteralPath $game)) {throw "Нет сборки $Tag"}
$review=Join-Path $root "QA\Work\$Tag-$Suite-$Width-$Tier"
if($Fps) { $review+="-${Fps}fps" }
if($Film) { $review+='-film' }
[IO.Directory]::CreateDirectory($review) | Out-Null
$log=Join-Path $review 'player.log'
$started=[DateTime]::UtcNow
$argv=@('-screen-fullscreen','0','-screen-width',$Width,'-screen-height',$Height,'-job-worker-count','2','-nologos',
    '-logFile',('"{0}"' -f $log),'-qa',$Suite,'-review',('"{0}"' -f $review),'-tier',$Tier)
if($Fps) { $argv+=@('-qaFps',$Fps) }
if($Headless) { $argv+=@('-batchmode','-nographics','-noaudio') }
if($Film) { $argv+=@('-film','16') }
$gameProcess=Start-Process -FilePath $game -WorkingDirectory $folder -WindowStyle Hidden -ArgumentList $argv -PassThru
Write-Output "Проверка $Suite | PID $($gameProcess.Id) | $review"
$limit=if ($Suite -in 'tour','cycle') {900000} else {320000}
if (!$gameProcess.WaitForExit($limit)) {
    if (!$gameProcess.HasExited) { $gameProcess.CloseMainWindow() | Out-Null }
    if (!$gameProcess.WaitForExit(8000)) {throw 'Тестовое окно не успело завершиться'}
}
if (Test-Path -LiteralPath $log) {
    Select-String -LiteralPath $log -Pattern 'ABYSS|Exception|failed to|[Ee]rror:|shader is not supported' |
        Select-Object -Last 28 | ForEach-Object { $_.Line }
}
if (!$Headless -and (Select-String -LiteralPath $log -Pattern '^ERROR: Shader Abyss/|^Shader error in ' -Quiet)) {
    throw 'Графический драйвер не загрузил шейдер игры'
}
$status=Join-Path $review 'finished.txt'
if ($gameProcess.ExitCode -ne 0) {exit $gameProcess.ExitCode}
if (!(Test-Path -LiteralPath $status) -or (Get-Item -LiteralPath $status).LastWriteTimeUtc -lt $started -or
    (Get-Content -LiteralPath $status -Raw).Trim() -ne "$Suite errors=0") {
    throw 'Тест не вернул отметку об успешном выполнении'
}
exit 0
