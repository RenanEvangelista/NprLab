param($sol,$view,$a,$b,$st,$cols=8,$w=400,$h=380,$out='x')
$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $e=$d.Replace('\','/')
if(Test-Path "$d\tiles\$out"){Remove-Item "$d\tiles\$out" -Recurse -Force -Confirm:$false}
& $bl -b --python "$d\render_x.py" -- $sol $view $out $a $b $st $w $h 2>&1 | sls 'Error|line \d' | %{$_.Line}
& $bl -b --python "$d\sheet.py" -- $e $out $cols 1 "$e/$out.png" "${a}:${b}:$st" 2>&1 | sls Error
