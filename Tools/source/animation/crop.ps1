param($tag,$a,$b,$st,$cols,$x,$y,$w,$h,$out,$sc=1.0)
Add-Type -AssemblyName System.Drawing
$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $fs=@(for($i=[int]$a;$i -lt [int]$b;$i+=[int]$st){$i}); $cw=[int]($w*$sc); $ch=[int]($h*$sc); $rows=[Math]::Ceiling($fs.Count/$cols)
$bmp=New-Object Drawing.Bitmap ([int]($cw*$cols)),([int]($ch*$rows)); $g=[Drawing.Graphics]::FromImage($bmp); $g.InterpolationMode='HighQualityBicubic'; $ft=New-Object Drawing.Font 'Arial',12
for($k=0;$k -lt $fs.Count;$k++){ $p="$d\tiles\$tag\{0:d4}.png" -f $fs[$k]; if(-not(Test-Path $p)){continue}; $im=[Drawing.Image]::FromFile($p); $px=($k%$cols)*$cw; $py=[Math]::Floor($k/$cols)*$ch
 $g.DrawImage($im,(New-Object Drawing.Rectangle $px,$py,($cw-2),($ch-2)),(New-Object Drawing.Rectangle ([int]$x),([int]$y),([int]$w),([int]$h)),'Pixel'); $g.DrawString("$($fs[$k])",$ft,[Drawing.Brushes]::Black,($px+4),($py+2)); $im.Dispose() }
$g.Dispose(); $bmp.Save("$d\$out"); $bmp.Dispose()