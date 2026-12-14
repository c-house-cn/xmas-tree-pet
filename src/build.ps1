$ErrorActionPreference = 'Stop'
$proj = $PSScriptRoot
$rootDir = Split-Path $PSScriptRoot -Parent
$outDir = Join-Path $rootDir 'dist'
New-Item -ItemType Directory -Force -Path $outDir | Out-Null
$outExe = Join-Path $outDir 'XmasTreePet.exe'
$icoPath = Join-Path $proj 'app.ico'

Add-Type -AssemblyName System.Drawing
$bmp = New-Object System.Drawing.Bitmap(64, 64)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias

$bg = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(18, 46, 32))
$g.FillEllipse($bg, 2, 2, 60, 60)
$ringPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(246, 210, 124), 3.0)
$g.DrawEllipse($ringPen, 3, 3, 58, 58)

$treePts = [System.Drawing.PointF[]]@(
    (New-Object System.Drawing.PointF(32, 11)),
    (New-Object System.Drawing.PointF(50, 47)),
    (New-Object System.Drawing.PointF(14, 47))
)
$treeBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(46, 162, 94))
$g.FillPolygon($treeBrush, $treePts)

# Mini white Polaroid card icon on the tree
$cardBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(253, 249, 240))
$g.FillRectangle($cardBrush, 26, 27, 13, 15)
$photoBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(228, 66, 82))
$g.FillRectangle($photoBrush, 28, 29, 9, 9)

$starBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 228, 116))
$g.FillEllipse($starBrush, 27, 7, 10, 10)

$g.Dispose(); $bg.Dispose(); $ringPen.Dispose(); $treeBrush.Dispose(); $cardBrush.Dispose(); $photoBrush.Dispose(); $starBrush.Dispose()

$ms = New-Object System.IO.MemoryStream
$bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
$pngBytes = $ms.ToArray()
$ms.Dispose(); $bmp.Dispose()

$fs = [System.IO.File]::Create($icoPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([uint16]0); $bw.Write([uint16]1); $bw.Write([uint16]1)
$bw.Write([byte]64); $bw.Write([byte]64); $bw.Write([byte]0); $bw.Write([byte]0)
$bw.Write([uint16]1); $bw.Write([uint16]32)
$bw.Write([uint32]$pngBytes.Length); $bw.Write([uint32]22)
$bw.Write($pngBytes)
$bw.Close(); $fs.Close()

$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$wpf = "$fw\WPF"
$csc = "$fw\csc.exe"
$sources = Get-ChildItem -Path $proj -Filter '*.cs' | ForEach-Object { $_.FullName }

$args = @(
    '/nologo',
    '/codepage:65001',
    '/target:winexe',
    '/optimize+',
    '/platform:x64',
    "/win32icon:$icoPath",
    "/out:$outExe",
    "/r:$wpf\PresentationCore.dll",
    "/r:$wpf\PresentationFramework.dll",
    "/r:$wpf\WindowsBase.dll",
    "/r:$fw\System.Xaml.dll",
    "/r:$fw\System.Windows.Forms.dll",
    "/r:$fw\System.Drawing.dll",
    "/r:$fw\System.Runtime.Serialization.dll",
    "/r:$fw\System.Xml.dll"
) + $sources

& $csc @args
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
Write-Host "BUILD SUCCESS: $outExe"
Get-Item $outExe | Select-Object Name, Length, LastWriteTime
