# Журнал одного прогона без кадров прогрева и записи снимков. Все интервалы в мс.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[a-zA-Z0-9][a-zA-Z0-9._-]{0,35}$')][string]$Tag,
    [ValidateRange(960,3840)][int]$Width=1280,
    [ValidateRange(0,3)][int]$Tier=0,
    [string]$Scene='*'
)
$ErrorActionPreference='Stop'
$root=Split-Path -Parent $PSScriptRoot
$review=Join-Path $root "QA\Work\$Tag-bench-$Width-$Tier"
$measurements=Get-ChildItem -LiteralPath $review -File -Filter '*.tsv' |
    Where-Object BaseName -Like $Scene | Sort-Object LastWriteTimeUtc
if(!$measurements){throw 'Нет таблиц замеров для этого профиля.'}
foreach($entry in $measurements) {
    $rows=Import-Csv -LiteralPath $entry.FullName -Delimiter "`t" -Encoding UTF8
    if($rows.Count -ne 480){ throw "Неполная серия $($entry.Name)" }
    $span=[double[]]::new($rows.Count)
    $sum=0.0
    $sums=[ordered]@{}
    foreach($name in $rows[0].psobject.Properties.Name){ $sums[$name]=0.0 }
    for($i=0;$i -lt $rows.Count;$i++){
        $v=$rows[$i]
        foreach($key in $v.psobject.Properties.Name){
            $sums[$key]+=[double]::Parse($v.$key,[Globalization.CultureInfo]::InvariantCulture)
        }
        $span[$i]=[double]::Parse($v.wall,[Globalization.CultureInfo]::InvariantCulture)
        $sum+=$span[$i]
    }
    [Array]::Sort($span)
    $res=[ordered]@{Scene=$entry.BaseName; N=$span.Length; FPS=[Math]::Round(1000*$span.Length/$sum,2)}
    foreach($p in 50,95,99){ $res["P$p"]=[Math]::Round($span[[int][Math]::Floor($span.Length*$p*.01)],2) }
    $res['Max']=[Math]::Round($span[-1],2)
    $res['Over33']=@($span | Where-Object {$_ -gt (1000/30)}).Count
    $res['Over50']=@($span | Where-Object {$_ -gt 50}).Count
    foreach($key in $sums.Keys){
        if($key -eq 'frame'){continue}
        $precision=if($key.EndsWith('B')){0}else{3}
        $res[$key]=[Math]::Round($sums[$key]/$span.Length,$precision)
    }
    [PSCustomObject]$res
}
