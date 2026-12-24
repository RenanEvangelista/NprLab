$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"; $env:MODO='neutro'
function Go($sol,$view,$out,$a,$b,$w){ if(Test-Path "$d\tiles\$out"){Remove-Item "$d\tiles\$out" -Recurse -Force -Confirm:$false}; $t=Get-Date; & $bl -b -t 3 --python "$d\render_x.py" -- $sol $view $out $a $b 1 $w 720 2>&1 | sls 'Error|line \d' | %{$_.Line}; "$out $([int]((Get-Date)-$t).TotalSeconds)s $((Get-ChildItem "$d\tiles\$out").Count)" }
foreach($c in 'vid1','vid2','fim1'){ $env:CLIPE=$c; "---- $c"; & $bl -b -t 3 --factory-startup --python "$d\build_kit.py" 2>&1 | sls 'Left|Right|chao|CONT|Error|line \d' | %{$_.Line} }
& $bl -b -t 3 --factory-startup --python "$d\medir.py" -- vid1 117 2>&1 | sls '==|   |CLIPE|PES|CM|QUADROS|Error|line \d' | %{$_.Line}
& $bl -b --factory-startup --python "$d\mao.py" 2>&1 | sls 'MAO' | %{$_.Line}
Go combo7 porta_tras v_tras 117 234 640; Go vid1 porta_tras n_tras 117 234 640; Go vid1 porta_lado n_lado 117 234 426; Go vid1 porta_tras n_tras4 117 234 426; Go vid1 porta_tq n_tq 117 234 426
Go vid2 porta_tq d_tq 182 234 640; Go vid1 porta_tq n_tq6 182 234 640; Go fim1 porta_tras f_tras 66 190 640; Go fim1 frente f_fr 66 190 640
$env:MODO='silhueta'; Go vid1 porta_tras s_tras 117 234 426; Go combo7 porta_tras s_velho 117 234 426
$R='C:\Users\renab\Downloads\NprLab\NprLab\Results\animacao_aaa'; New-Item -ItemType Directory -Force "$R\critico" | Out-Null; $e=$d.Replace('\','/'); $q=$R.Replace('\','/')
function V($n,$w,[string[]]$s){ & $bl -b --python "$d\encode3.py" -- $e "$q/$n" $w 720 @s 2>&1 | sls 'ENCODED|Error|line \d' | %{$_.Line} }
V '1_combo_novo_lado_tras_tresquartos.mp4' 1278 @('n_lado,0,117,234,1,2+n_tras4,426,117,234,1,2+n_tq,852,117,234,1,2','n_lado,0,117,234,4+n_tras4,426,117,234,4+n_tq,852,117,234,4')
V '2_antigo_esquerda_novo_direita.mp4' 1280 @('v_tras,0,117,234,1,2+n_tras,640,117,234,1,2','v_tras,0,117,234,4+n_tras,640,117,234,4')
V '3_salto_uma_mao_esquerda_duas_maos_direita.mp4' 1280 @('n_tq6,0,182,234,1,2+d_tq,640,182,234,1,2','n_tq6,0,182,234,4+d_tq,640,182,234,4')
V '4_guarda_uma_mao.mp4' 1280 @('g_tras,0,0,120,1,2+g_tq,640,0,120,1,2')
V '5_fim_agachada.mp4' 1280 @('f_tras,0,66,190,1,2+f_fr,640,66,190,1,2','f_tras,0,66,190,4+f_fr,640,66,190,4')
$g=@{golpe1='118,121,124,127,129,131,135';golpe2='137,140,142,144,145,147,151';golpe3='154,158,161,164,168,173,177';golpe4='180,183,187,193,201,205,207,209,214,225'}
foreach($n in ($g.Keys|Sort-Object)){ & $bl -b --factory-startup --python "$d\folha.py" -- $e "$q/critico/$n.png" 720 $g[$n] n_tq n_lado n_tras4 s_tras 2>&1 | sls 'FOLHA|Error' | %{$_.Line} }
$x="$d\combo_aaa_clipes"; New-Item -ItemType Directory -Force $x | Out-Null
& $bl -b --factory-startup --python "$d\bake_aaa.py" 2>&1 | sls 'CLIPE|LIGA|LACO|Error|line \d' | %{$_.Line}
Set-Location 'C:\Users\renab\Downloads\NprLab\NprLab'
& $bl -b --factory-startup --disable-autoexec --python Tools/export_heroine.py -- clips "$d\jogo_aaa.blend" $x COMBO_LEVE GUARDA COMBO_FIM COMBO_LEVE_SALTO_DUAS_MAOS 2>&1 | sls 'CLIP|Error' | %{$_.Line}
Get-ChildItem $x | %{"$($_.Name) $($_.Length)"}
'FIM'