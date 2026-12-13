$ErrorActionPreference='Stop'
Add-Type -AssemblyName PresentationCore,WindowsBase
function New-TideIconBytes([int]$n,[bool]$mask=$false){
 $visual=[Windows.Media.DrawingVisual]::new()
 $dc=$visual.RenderOpen()
 $dc.PushTransform([Windows.Media.ScaleTransform]::new($n/256.0,$n/256.0))
 $edge=if($mask){0}else{57}
 $clip=[Windows.Media.RectangleGeometry]::new([Windows.Rect]::new(0,0,256,256),$edge,$edge)
 $dc.PushClip($clip)
 $source=[Windows.Media.Imaging.BitmapImage]::new([Uri]::new("$PSScriptRoot/icon-source.png"))
 [Windows.Media.RenderOptions]::SetBitmapScalingMode($visual,[Windows.Media.BitmapScalingMode]::HighQuality)
 $dc.DrawImage($source,[Windows.Rect]::new(0,0,256,256))
 $dc.Pop();$dc.Pop();$dc.Close()
 $bmp=[Windows.Media.Imaging.RenderTargetBitmap]::new($n,$n,96,96,[Windows.Media.PixelFormats]::Pbgra32)
 $bmp.Render($visual)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new()
 $enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bmp))
 $ms=[IO.MemoryStream]::new();$enc.Save($ms);return ,$ms.ToArray()
}
$root=Split-Path $PSScriptRoot
$sizes=@(16,20,24,32,40,48,64,96,128,256)
$images=@{}
foreach($n in $sizes){$images[$n]=New-TideIconBytes $n}
$ms=[IO.MemoryStream]::new()
$w=[IO.BinaryWriter]::new($ms)
$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]$sizes.Count)
$pos=6+16*$sizes.Count
foreach($n in $sizes){
 $w.Write([byte]($n%256));$w.Write([byte]($n%256));$w.Write([uint16]0);$w.Write([uint16]1);$w.Write([uint16]32)
 $w.Write([int]$images[$n].Length);$w.Write([int]$pos);$pos+=$images[$n].Length
}
foreach($n in $sizes){$w.Write([byte[]]$images[$n])}
[IO.File]::WriteAllBytes("$PSScriptRoot/app.ico",$ms.ToArray())
foreach($n in 192,512){
 [IO.File]::WriteAllBytes("$root/web/icon-$n.png",(New-TideIconBytes $n))
 [IO.File]::WriteAllBytes("$root/web/mask-$n.png",(New-TideIconBytes $n $true))
}
foreach($pair in @{mdpi=48;hdpi=72;xhdpi=96;xxhdpi=144;xxxhdpi=192}.GetEnumerator()){
 [IO.File]::WriteAllBytes("$root/android/app/src/main/res/mipmap-$($pair.Key)/ic_launcher.png",(New-TideIconBytes $pair.Value))
}
