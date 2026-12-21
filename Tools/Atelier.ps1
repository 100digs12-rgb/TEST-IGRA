[CmdletBinding()]
param(
    [ValidateSet('inspect','review','build','verify','publish','blocking','gestures','figures','flock','phoenix')][string]$Task='inspect',
    [ValidatePattern('^[a-zA-Z0-9,]+$')][string]$Models='Seeker',
    [string]$Blender='C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$work=Join-Path $root 'QA\Work\Atelier'
[IO.Directory]::CreateDirectory($work) | Out-Null
if (!(Test-Path -LiteralPath $Blender)) {throw "Blender 5.3 не найден в $Blender"}
$previous=@($env:TEMP,$env:TMP,$env:OPENBLAS_NUM_THREADS,$env:OMP_NUM_THREADS,$env:BLENDER_USER_RESOURCES)
try {
    $env:TMP=$work
    $env:TEMP=$work
    $env:OPENBLAS_NUM_THREADS='1'
    $env:OMP_NUM_THREADS='1'
    $env:BLENDER_USER_RESOURCES=$work
    $script=Join-Path $root 'Blender\Мастерская-1.1\Source\studio.py'
    if ($Task -in 'blocking','gestures') {
        $script=Join-Path $root 'Blender\Мастерская-1.1\Source\motions11.py'
    }
    if ($Task -eq 'figures') { $script=Join-Path $root 'Blender\Мастерская-1.1\Source\glyphs11.py' }
    if ($Task -in 'flock','phoenix') { $script=Join-Path $root 'Blender\Мастерская-1.1\Source\solar11.py' }
    $batch=$Models.Split(',')
    $label=if($Models.Length -gt 136) {
        '{0}-{1}-{2}-models-{3}' -f $batch[0],$batch[-1],$batch.Count,([DateTime]::UtcNow.ToString('yyyyMMddTHHmmss'))
    } else { $Models }
    $log=Join-Path $work "$Task-$label.log"
    & $Blender -b --gpu-backend opengl --factory-startup --disable-autoexec -t 2 --python-exit-code 1 --python $script -- $Task $Models 2>&1 | Out-File -LiteralPath $log -Encoding utf8
    $code=$LASTEXITCODE
    Get-Content -LiteralPath $log -Tail 16 -Encoding utf8
    if($code -ne 0){throw "Ошибка Blender. См. $log"}
} finally {
    $env:TEMP,$env:TMP,$env:OPENBLAS_NUM_THREADS,$env:OMP_NUM_THREADS,$env:BLENDER_USER_RESOURCES=$previous
}
