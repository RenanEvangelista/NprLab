$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $e=$d.Replace('\','/'); $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; md 'C:\Users\renab\Downloads\NprLab\NprLab\Results\movimento_v3' -Force | Out-Null; $o='C:/Users/renab/Downloads/NprLab/NprLab/Results/movimento_v3'
& $bl -b --python "$d\build3.py" -- 240 2>$null | sls '^(META|MED|CONTATO)|Error' | %{$_.Line}
function Shot($sol,$view,$tag,$n){ if(Test-Path "$d\tiles\$tag"){Remove-Item "$d\tiles\$tag" -Recurse -Force -Confirm:$false}; for($i=0;$i -lt $n;$i+=230){ & $bl -b --python "$d\render3.py" -- $sol $view $tag $i ([Math]::Min($i+230,$n)) 1 1280 720 2>$null | sls 'RENDERED|Error' | %{"$tag $i $($_.Line)"} } }
Shot 60 tras ft3 283; Shot 60 lado fl3 283
& $bl -b --python "$d\encode.py" -- $e "$o/1_combo_real.mp4" ft3:283 fl3:283 2>$null | sls 'ENCODED|Error' | %{$_.Line}
& $bl -b --python "$d\encode_ab.py" -- $e "$o/3_antes_e_depois.mp4" 2>$null | sls 'ENCODED|Error' | %{$_.Line}
Shot 240 tras st3 565; Shot 240 lado sl3 565
& $bl -b --python "$d\encode.py" -- $e "$o/2_combo_025x.mp4" st3:565 sl3:565 2>$null | sls 'ENCODED|Error' | %{$_.Line}
$p='0,6,9,12,19,28,31,38,47,54,59,65,70,84,98,108,111,116'
powershell -ExecutionPolicy Bypass -File "$d\poses3.ps1" perto $p 9; powershell -ExecutionPolicy Bypass -File "$d\poses3.ps1" lado $p 9
'COMBO DONE'
powershell -ExecutionPolicy Bypass -File "$d\final_loco.ps1"