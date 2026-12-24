$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $e=$d.Replace('\','/'); $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $o='C:/Users/renab/Downloads/NprLab/NprLab/Results/movimento_v2'
function Shot($sol,$view,$tag,$segs){ if(Test-Path "$d\tiles\$tag"){Remove-Item "$d\tiles\$tag" -Recurse -Force -Confirm:$false}; foreach($s in $segs){ for($i=$s[0];$i -lt $s[1];$i+=230){ & $bl -b --python "$d\render_loco.py" -- $sol $view $tag $i ([Math]::Min($i+230,$s[1])) 1 1280 720 2>$null | sls 'RENDERED|Error' | %{"$tag $i $($_.Line)"} } } }
Shot 60 tras lt @(,@(0,820)); Shot 60 lado ll @(,@(0,820))
& $bl -b --python "$d\encode2.py" -- $e "$o/3_locomocao_real.mp4" lt:0:820 ll:0:820 2>$null | sls 'ENCODED|Error' | %{$_.Line}
$seg=@(@(472,640),@(968,1136),@(2020,2260),@(2576,2800))
Shot 240 tras mt $seg; Shot 240 lado ml $seg
$l=@(); foreach($t in 'mt','ml'){ foreach($s in $seg){ $l+="${t}:$($s[0]):$($s[1])" } }
& $bl -b --python "$d\encode2.py" -- $e "$o/4_locomocao_025x.mp4" @l 2>$null | sls 'ENCODED|Error' | %{$_.Line}
'ALL DONE'