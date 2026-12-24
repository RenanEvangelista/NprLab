$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
function Go($sol,$view,$out,$a,$b,$w){ if(Test-Path "$d\tiles\$out"){Remove-Item "$d\tiles\$out" -Recurse -Force -Confirm:$false}; & $bl -b -t 3 --python "$d\render_x.py" -- $sol $view $out $a $b 1 $w 720 2>&1 | sls 'Error|line \d' | %{$_.Line}; "$out $((Get-ChildItem "$d\tiles\$out").Count)" }
& "$d\faz.ps1" r2; $env:CLIPE='fim2'; & $bl -b -t 3 --factory-startup --python "$d\build_kit.py" 2>&1 | sls 'chao|Error|line \d' | %{$_.Line}
& $bl -b --factory-startup --python "$d\visto.py" -- r2 117 2>&1 | sls 'VISTO|Error' | %{$_.Line}
$R='C:\Users\renab\Downloads\NprLab\NprLab\Results\animacao_aaa\rodada2'; New-Item -ItemType Directory -Force "$R\critico" | Out-Null; $e=$d.Replace('\','/'); $q=$R.Replace('\','/')
function V($n,$w,[string[]]$s){ & $bl -b --python "$d\encode3.py" -- $e "$q/$n" $w 720 @s 2>&1 | sls 'ENCODED|Error|line \d' | %{$_.Line} }
$env:MODO='neutro'
Go r2 porta_jogo j2 117 234 640; Go combo7 porta_jogo j0 117 234 640; Go vid1 porta_jogo j1 117 234 640
V '1_versao7_rodada1_rodada2_de_tras.mp4' 1920 @('j0,0,117,234,1,2+j1,640,117,234,1,2+j2,1280,117,234,1,2','j0,0,117,234,4+j1,640,117,234,4+j2,1280,117,234,4')
Go r2 porta_lado l2 117 234 640; Go r2 porta_tras t2 117 234 640; Go r2 porta_tq q2 117 234 640
V '2_rodada2_lado_tras_tresquartos.mp4' 1920 @('l2,0,117,234,1,2+t2,640,117,234,1,2+q2,1280,117,234,1,2','l2,0,117,234,4+t2,640,117,234,4+q2,1280,117,234,4')
Go fim2 porta_jogo fj 66 190 640; Go fim2 frente ff 66 190 640; V '3_fim_agachado.mp4' 1280 @('fj,0,66,190,1,2+ff,640,66,190,1,2')
$env:MODO='silhueta'; Go r2 porta_tras s2 117 234 640
$g=@{golpe1='118,122,125,127,129,131,135';golpe2='137,140,142,144,145,147,151';golpe3='154,158,161,164,168,173,177';golpe4='183,187,193,201,205,207,211,222'}
foreach($n in ($g.Keys|Sort-Object)){ & $bl -b --factory-startup --python "$d\folha.py" -- $e "$q/critico/$n.png" 720 $g[$n] t2 l2 q2 s2 2>&1 | sls 'FOLHA|Error' | %{$_.Line} }
$x="$d\combo_r2_clipes"; New-Item -ItemType Directory -Force $x | Out-Null
& $bl -b --factory-startup --python "$d\bake_r2.py" 2>&1 | sls 'CLIPE|LIGA|ROLA|Error|line \d' | %{$_.Line}
Set-Location 'C:\Users\renab\Downloads\NprLab\NprLab'
& $bl -b --factory-startup --disable-autoexec --python Tools/export_heroine.py -- clips "$d\jogo_r2.blend" $x COMBO_LEVE GUARDA COMBO_FIM 2>&1 | sls '^CLIP|Error' | %{$_.Line}
& $bl -b --factory-startup --python "$d\le_fbx.py" -- $x.Replace('\','/') 2>&1 | sls 'LIDO|Error' | %{$_.Line}
Copy-Item "$d\combo_aaa_clipes\clipes_piloto.json" $x
$s='C:\Users\renab\Downloads\NprLab\NprLab\Docs\Refs\animacoes\fontes\piloto_aaa_r2'; New-Item -ItemType Directory -Force $s | Out-Null
foreach($n in 'curvas.py','solve.py','build_kit.py','build3.py','keys_aaa1.py','keys_uma.py','keys_vid1.py','keys_r2.py','keys_fim2.py','keys_guarda1.py','medir.py','visto.py','render_x.py','encode3.py','folha.py','rodada2.ps1','bake_r2.py','le_fbx.py'){ Copy-Item "$d\$n" $s }
'FIM'
