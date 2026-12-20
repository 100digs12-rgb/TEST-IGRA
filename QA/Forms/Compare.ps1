param([string]$Library='equipment',[int]$Size=215,[string]$Pattern='*',[switch]$Other)
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -Path (Join-Path $PSScriptRoot 'ModelCheck.cs')
$folder=Join-Path (Split-Path -Parent $PSScriptRoot) "Work\BlenderTemp\$Library"
$files=Get-ChildItem -LiteralPath $folder -Filter "$Pattern.geo" -File | Sort-Object Name
foreach($file in $files){
    $pixels=[ModelCheck]::Project($file.FullName,$Size,$Other.IsPresent)
    $img=[Drawing.Bitmap]::new($Size*5,$Size)
    $data=$img.LockBits([Drawing.Rectangle]::new(0,0,$Size*5,$Size),[Drawing.Imaging.ImageLockMode]::WriteOnly,[Drawing.Imaging.PixelFormat]::Format32bppArgb)
    [Runtime.InteropServices.Marshal]::Copy($pixels,0,$data.Scan0,$pixels.Length)
    $img.UnlockBits($data)
    $img.Save((Join-Path $folder ($file.BaseName+'.png')),[Drawing.Imaging.ImageFormat]::Png)
    $img.Dispose()
}
Write-Output "Построено таблиц сравнения из треугольников $($files.Count)"
