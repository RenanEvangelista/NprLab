$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $e=$d.Replace('\','/'); $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $o='C:/Users/renab/Downloads/NprLab/NprLab/Results/kit_v7'; $N=1088
New-Item -ItemType Directory -Force $o | Out-Null
& $bl -b --factory-startup --python "$d\montar7.py" 2>$null | sls 'VIDEO'
foreach($v in @(@('video','rv'),@('tras','rt'))){ if(Test-Path "$d\tiles\$($v[1])"){Remove-Item "$d\tiles\$($v[1])" -Recurse -Force -Confirm:$false}; for($i=0;$i -lt $N;$i+=180){ & $bl -b --python "$d\render_x.py" -- vid $v[0] $v[1] $i ([Math]::Min($i+180,$N)) 1 1280 720 2>$null | sls 'RENDERED|Error' | %{"$i $($_.Line)"} } }
& $bl -b --python "$d\encode2.py" -- $e "$o/1_combo_leve_real.mp4" rv:0:312 rt:0:312 2>$null | sls 'ENCODED|Error' | %{$_.Line}
& $bl -b --python "$d\encode2.py" -- $e "$o/2_golpes_novos_real.mp4" rv:312:1088 rt:312:1088 2>$null | sls 'ENCODED|Error' | %{$_.Line}
'ALL DONE'
