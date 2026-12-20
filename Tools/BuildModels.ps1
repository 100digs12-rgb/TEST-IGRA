[CmdletBinding()]
param(
    [ValidateSet('equipment','cast','factory','monsters','bosses','extras','clues','skins','interior')]
    [string]$Library='equipment',
    [ValidateSet('all','shape','verify')]
    [string]$Mode='all',
    [string]$Blender='C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$work=Join-Path $root 'QA\Work\BlenderTemp'
[IO.Directory]::CreateDirectory($work) | Out-Null
if (!(Test-Path -LiteralPath $Blender)) {throw "Blender 5.3 не найден в $Blender"}
$previous=@($env:TEMP,$env:TMP,$env:OPENBLAS_NUM_THREADS,$env:OMP_NUM_THREADS,$env:BLENDER_USER_RESOURCES)
try {
    $env:TMP=$work
    $env:TEMP=$work
    $env:OPENBLAS_NUM_THREADS='1'
    $env:OMP_NUM_THREADS='1'
    $env:BLENDER_USER_RESOURCES=$work
    $script=Join-Path $root 'Blender\Вылазка\Source\library.py'
    $log=Join-Path $work "$Library-$Mode.log"
    & $Blender -b --factory-startup --disable-autoexec -t 2 --python-exit-code 1 --python $script -- $Library $Mode 2>&1 | Out-File -LiteralPath $log -Encoding utf8
    $code=$LASTEXITCODE
    Get-Content -LiteralPath $log -Tail 18 -Encoding utf8
    if($code -ne 0){throw "Проверка $Library не прошла, см. $log"}
} finally {
    $env:TEMP,$env:TMP,$env:OPENBLAS_NUM_THREADS,$env:OMP_NUM_THREADS,$env:BLENDER_USER_RESOURCES=$previous
}
