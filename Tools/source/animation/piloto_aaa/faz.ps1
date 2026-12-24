$d='C:\Users\renab\AppData\Local\Temp\claude\s\852210606204\scratchpad\d1anim2'; $bl="C:\Program Files\Blender Foundation\Blender 5.3\blender.exe"
$env:CLIPE=$args[0]; & $bl -b -t 3 --factory-startup --python "$d\build_kit.py" 2>&1 | sls 'MED|CONT|Error|line \d' | %{$_.Line}
& $bl -b -t 3 --factory-startup --python "$d\medir.py" -- $args[0] 117 2>&1 | sls '==|   |CLIPE|PES|CM|QUADROS|Error|line \d' | %{$_.Line}
