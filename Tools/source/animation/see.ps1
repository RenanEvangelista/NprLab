param($view,$a,$b,$st,$cols=8,$k=2,$w=640,$h=480,$sol='60')
$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $e=$d.Replace('\','/')
if(Test-Path "$d\tiles\t_$view"){Remove-Item "$d\tiles\t_$view" -Recurse -Force -Confirm:$false}
& $bl -b --python "$d\render.py" -- $sol $view "t_$view" $a $b $st $w $h | sls 'RENDERED|VIDEO|Error|line \d' | %{$_.Line}
& $bl -b --python "$d\sheet.py" -- $e "t_$view" $cols $k "$e/s_$view.png" "${a}:${b}:$st" | sls Error