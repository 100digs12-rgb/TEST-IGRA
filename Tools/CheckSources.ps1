# Дополнительная быстрая проверка исходников. Запускать после первой компиляции Unity.
param([switch]$Editor)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$compiler='C:\Program Files\Unity\Hub\Editor\6000.3.17f1\Editor\Data'
$work=Join-Path $root 'QA\Work\CSharp'
[IO.Directory]::CreateDirectory($work) | Out-Null
Push-Location (Join-Path $root 'Unity')
try {
    $env:DOTNET_PROCESSOR_COUNT='2'
    $targets=[ordered]@{'Abyss.Core'='Assets/Game/Core';'Abyss.Runtime'='Assets/Game/Runtime'}
    if ($Editor) { $targets['Assembly-CSharp-Editor']='Assets/Editor' }
    foreach ($assembly in $targets.Keys) {
        $rsp=Get-ChildItem 'Library/Bee/artifacts' -Filter "$assembly.rsp" -Recurse |
            Where-Object {Select-String -Quiet -LiteralPath $_.FullName -Pattern '^-define:UNITY_EDITOR$'} |
            Sort-Object LastWriteTimeUtc -Descending | Select-Object -First 1
        if (!$rsp) { throw "Нет файла $assembly.rsp, запустите Unity.ps1 -Task Compile" }
        $lines=Get-Content -LiteralPath $rsp.FullName |
            Where-Object { $_ -notmatch '^-out:|^-refout:|^"Assets/|^-analyzer:|^/additionalfile:' } |
            ForEach-Object { $_ -replace 'Library/Bee/artifacts/[^/]+/(Abyss\.[^.]+)\.ref\.dll',("$work/" + '$1.dll') }
        $lines += '-out:"'+$work+'/'+$assembly+'.dll"'
        $lines += '-define:ABYSS_QA'
        $lines += Get-ChildItem -LiteralPath $targets[$assembly] -Filter '*.cs' -Recurse | ForEach-Object { '"'+$_.FullName+'"' }
        $path=Join-Path $work "$assembly.rsp"
        [IO.File]::WriteAllLines($path,[string[]]$lines,[Text.UTF8Encoding]::new($false))
        & "$compiler\netcorerun\netcorerun.exe" "$compiler\DotNetSdkRoslyn\csc.dll" "@$path"
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
        Write-Output "OK $assembly"
    }
}
finally { Pop-Location }
