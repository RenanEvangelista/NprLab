param($view,$a,$b,$st,$cols=8,$k=1,$w=400,$h=420,$sol='60')
$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $e=$d.Replace('\','/')
if(Test-Path "$d\tiles\u_$view"){Remove-Item "$d\tiles\u_$view" -Recurse -Force -Confirm:$false}
& $bl -b --python "$d\render_loco.py" -- $sol $view "u_$view" $a $b $st $w $h 2>$null | sls 'RENDERED|Error|line \d' | %{$_.Line}
& $bl -b --python "$d\sheet.py" -- $e "u_$view" $cols $k "$e/u_$view.png" "${a}:${b}:$st" 2>$null | sls Error