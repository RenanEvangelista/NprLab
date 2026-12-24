$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $e=$d.Replace('\','/'); $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $o='C:\Users\renab\Downloads\NprLab\NprLab\Results\movimento_v2'; md $o -Force|out-null; $o=$o.Replace('\','/')
function Shot($sol,$view,$tag,$n){ if(Test-Path "$d\tiles\$tag"){Remove-Item "$d\tiles\$tag" -Recurse -Force -Confirm:$false}; for($i=0;$i -lt $n;$i+=230){ & $bl -b --python "$d\render.py" -- $sol $view $tag $i ([Math]::Min($i+230,$n)) 1 1280 720 | sls 'RENDERED|VIDEO|Error' | %{"$tag $i $($_.Line)"} } }
Shot 60 tras ft 323; Shot 60 lado fl 323
& $bl -b --python "$d\encode.py" -- $e "$o/1_combo_real.mp4" ft:323 fl:323 | sls 'ENCODED|Error' | %{$_.Line}
Shot 240 tras st 688; Shot 240 lado sl 688
& $bl -b --python "$d\encode.py" -- $e "$o/2_combo_025x.mp4" st:688 sl:688 | sls 'ENCODED|Error' | %{$_.Line}
'ALL DONE'