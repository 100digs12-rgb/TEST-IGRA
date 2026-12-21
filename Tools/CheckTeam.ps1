[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9._-]{0,35}$')][string]$Tag,
    [ValidateRange(2,10)][int]$Players=2,
    [ValidateRange(17000,17999)][int]$Port=17777,
    [switch]$Headless
)
$ErrorActionPreference='Stop'
if ($Tag -in 'Test-1.0','Test-1.1','Test-1.1-Preview') { throw 'Тест работает только в контрольной сборке' }
if ($Players -gt 2) { $Headless=$true }
$root=Split-Path -Parent $PSScriptRoot
$folder=Join-Path $root "Builds\Windows\$Tag"
$game=Join-Path $folder 'TestGame.exe'
if (!(Test-Path -LiteralPath $game)) {throw "Нет сборки $Tag"}
Add-Type -AssemblyName Microsoft.VisualBasic
$system=New-Object Microsoft.VisualBasic.Devices.ComputerInfo
function Get-TeamSpaceMB { [int]($system.AvailablePhysicalMemory/1MB) }
$before=Get-TeamSpaceMB
$required=3300+($Players*330)
if ($before -lt $required) { throw "Для безопасного прогона нужно $required МБ свободной памяти, доступно $before МБ" }
Write-Output "Только 127.0.0.1 | $Players участников | $Port | свободно $before МБ"
$stamp=[DateTime]::UtcNow
$runs=@()
$errorText=$null
$least=$before
$report=Join-Path $root "QA\Work\$Tag-team-$Players-$Port"
[IO.Directory]::CreateDirectory($report) | Out-Null
try {
    for ($i=0; $i -lt $Players; ++$i) {
        if ((Get-TeamSpaceMB) -lt 3600) {throw 'Недостаточно свободной памяти, набор участников остановлен'}
        $review=Join-Path $report $i
        [IO.Directory]::CreateDirectory($review) | Out-Null
        $log=Join-Path $review 'player.log'
        $argv=@('-screen-fullscreen','0','-screen-width','960','-screen-height','540','-job-worker-count','1','-nologos',
            '-logFile',('"{0}"' -f $log),'-qa','team','-review',('"{0}"' -f $review),'-tier','0',
            '-group',$Players,'-seat',$i,'-port',$Port)
        if ($Headless) { $argv+=@('-batchmode','-nographics','-noaudio') }
        $proc=Start-Process -FilePath $game -WorkingDirectory $folder -WindowStyle Hidden -ArgumentList $argv -PassThru
        $runs+=@([PSCustomObject]@{proc=$proc;position=$i;review=$review;log=$log;peak=0})
        Write-Output "Игрок $i | PID $($proc.Id)"
        if ($i -eq 0) {
            $ready=Join-Path $review 'listening.txt'
            while (!((Test-Path -LiteralPath $ready) -and (Get-Item -LiteralPath $ready).LastWriteTimeUtc -ge $stamp)) {
                if ($proc.HasExited -or ([DateTime]::UtcNow-$stamp).TotalSeconds -gt 45) {throw 'Хост не открыл сессию'}
                Start-Sleep -Milliseconds 250
            }
        }
        elseif ($Headless) {
            $joined=([DateTime]::UtcNow).AddSeconds(16)
            do {
                Start-Sleep -Milliseconds 450
                if ($proc.HasExited) {throw "Игрок $i не вошёл"}
                if ([DateTime]::UtcNow -gt $joined) {throw "Нет подтверждения для игрока $i"}
            } until ((Test-Path -LiteralPath $log) -and (Select-String -LiteralPath $log -Pattern 'ABYSS TEAM .*Идентификатор' -Quiet))
        }
    }
    do {
        $activeCount=0
        foreach ($r in $runs) {
            if (!$r.proc.HasExited) {
                ++$activeCount
                $r.proc.Refresh()
                try { $r.peak=[math]::Max($r.peak,[int]($r.proc.PeakWorkingSet64/1MB)) } catch {}
            }
            elseif ($r.proc.ExitCode -ne 0) {throw "Клиент $($r.position) завершён с кодом $($r.proc.ExitCode)"}
        }
        if ($activeCount -gt 0) {Start-Sleep -Milliseconds 730}
        $least=[math]::Min($least,(Get-TeamSpaceMB))
        if ($least -lt 2600) {throw 'Остановлено для сохранения свободного места в памяти'}
        if (([DateTime]::UtcNow-$stamp).TotalSeconds -gt 263) {throw 'Сетевой тест превысил контрольное время'}
    } while ($activeCount -gt 0)
} catch {
    $errorText=$_.Exception.Message
    foreach ($r in $runs) {
        if (!$r.proc.HasExited) {
            [IO.File]::WriteAllText((Join-Path $r.review 'cancel.txt'),$stamp.ToString('O'))
            $r.proc.CloseMainWindow() | Out-Null
        }
    }
} finally {
    foreach ($r in $runs) {
        $p=$r.proc
        if (!$p.HasExited) { $p.WaitForExit(3500) | Out-Null }
        $status=Join-Path $r.review 'finished.txt'
        $good=$p.HasExited -and $p.ExitCode -eq 0 -and (Test-Path -LiteralPath $status) -and
            (Get-Item -LiteralPath $status).LastWriteTimeUtc -ge $stamp -and
            (Get-Content -LiteralPath $status -Raw).Trim() -eq 'team errors=0'
        if (!$good -and !$errorText) { $errorText="Игрок $($r.position) не вернул отметку об успехе" }
        Write-Output "Место $($r.position) | завершён $($p.HasExited) | успех $good | память до $($r.peak) МБ"
        if (Test-Path -LiteralPath $r.log) {
            $take=if (!$good -or $Players -le 2) {11} else {3}
            Select-String -LiteralPath $r.log -Pattern 'ABYSS NET|ABYSS TEAM|ABYSS QA|Exception|failed to|[Ee]rror:|shader is not supported' |
                Select-Object -Last $take | ForEach-Object { $_.Line }
        }
    }
    Write-Output "Минимум свободно $least МБ | $report"
}
if ($errorText) {throw $errorText}
exit 0
