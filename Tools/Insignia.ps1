# Игровая эмблема. Векторные координаты заданы на поле 512 × 512.
using namespace System.Drawing
using namespace System.Drawing.Drawing2D
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
$canvas=[Bitmap]::new(1024,1024)
$g=[Graphics]::FromImage($canvas)
$g.SmoothingMode=[SmoothingMode]::AntiAlias
$g.ScaleTransform(2,2)
function InkColor([string]$value) { [ColorTranslator]::FromHtml('#'+$value) }
function InsigniaShape([string]$coords,[string]$top,[string]$bottom,[int]$width=0,[string]$stroke='130c20') {
    $points=[PointF[]]@($coords.Split(' ') | ForEach-Object {$a=$_.Split(',');[PointF]::new([float]$a[0],[float]$a[1])})
    $path=[GraphicsPath]::new()
    $path.AddPolygon($points)
    $fill=[LinearGradientBrush]::new($path.GetBounds(),(InkColor $top),(InkColor $bottom),90.0)
    $g.FillPath($fill,$path)
    if($width -gt 0){$p=[Pen]::new((InkColor $stroke),$width);$p.LineJoin=[LineJoin]::Round;$g.DrawPath($p,$path);$p.Dispose()}
    $path.Dispose()
    $fill.Dispose()
}
function EmblemCircle([int]$x,[int]$y,[int]$r,[string]$hue) {
    $b=[SolidBrush]::new((InkColor $hue))
    $g.FillEllipse($b,$x-$r,$y-$r,$r*2,$r*2)
    $b.Dispose()
}
InsigniaShape '85,57 256,14 427,57 494,152 480,352 384,448 256,498 128,448 32,352 18,152' 'fff6a2' 'ad4914' 14
InsigniaShape '102,82 256,40 410,82 467,166 453,340 371,423 256,467 141,423 59,340 45,166' '76253c' '301844' 11 '713316'
InsigniaShape '112,96 256,57 400,96 451,170 439,332 360,407 256,449 152,407 73,332 61,170' '141127' '183550' 5 'f59835'
foreach($s in 0,1){
    $save=$g.Save()
    if($s){$g.TranslateTransform(512,0);$g.ScaleTransform(-1,1)}
    InsigniaShape '49,174 23,99 89,116 150,175 94,245' 'fff29b' 'ce5810' 9
    InsigniaShape '67,315 113,326 132,366 172,368 184,406 126,393' 'c37a20' 'ffeb67' 6 '62261c'
    EmblemCircle 93 161 18 '713112'
    EmblemCircle 90 156 12 'fff6ac'
    $g.Restore($save)
}
InsigniaShape '111,210 124,153 163,112 214,92 298,92 349,112 388,153 401,210 388,254 414,295 365,330 332,329 323,387 282,405 276,360 270,409 238,409 232,360 227,405 189,387 180,329 147,330 98,295 124,254' 'fff9c9' 'e79029' 17
InsigniaShape '135,193 153,147 201,114 304,110 358,143 376,176 321,156 294,171 249,151 182,155' 'ffffff' 'ffe591'
InsigniaShape '165,309 193,297 219,319 294,319 319,297 347,309 323,340 256,352 189,340' 'bf5d23' 'ffcf4e'
InsigniaShape '256,279 230,316 247,320 256,313 265,320 282,316' '180f23' '411632'
foreach($s in 0,1){
    $save=$g.Save()
    if($s){$g.TranslateTransform(512,0);$g.ScaleTransform(-1,1)}
    InsigniaShape '133,211 160,189 230,214 238,253 209,288 155,278 129,244' '100c26' '29478c' 9 '5c2c19'
    InsigniaShape '149,216 173,210 220,231 215,259 171,268 149,246' '5efcff' '038aff' 5 '00ddff'
    InsigniaShape '167,221 199,231 187,248 167,244' 'ffffff' 'bcffff'
    $g.Restore($save)
}
InsigniaShape '256,29 282,53 256,83 230,53' 'c1ffff' '00cafa' 7
$g.Dispose()
$icon=Join-Path (Split-Path -Parent $PSScriptRoot) 'Unity\Assets\Art\Insignia.png'
$canvas.Save($icon,[Imaging.ImageFormat]::Png)
$canvas.Dispose()
