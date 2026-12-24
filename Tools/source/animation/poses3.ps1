param($view='tras',$list='0,6,9,12,18,28,31,38,47,54,59,65,70,77,84,98,108,111,118,132,141',$cols=7,$w=420,$h=400,$out='')
$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $e=$d.Replace('\','/'); $env:POSES=$list; $n=$list.Split(',').Count; if(-not $out){$out="$e/p_$view.png"}
if(Test-Path "$d\tiles\p_$view"){Remove-Item "$d\tiles\p_$view" -Recurse -Force -Confirm:$false}
& $bl -b --python "$d\render3.py" -- 60 $view "p_$view" 0 1 1 $w $h 2>$null | sls 'Error|line \d' | %{$_.Line}
$env:POSES=''; & $bl -b --python "$d\sheet.py" -- $e "p_$view" $cols 1 $out "0:${n}:1" 2>$null | sls Error