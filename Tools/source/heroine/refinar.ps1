# Comando unico das etapas 1 a 4, na raiz do projeto (cerca de 8 min):
#   powershell -ExecutionPolicy Bypass -File Tools\source\heroine\refinar.ps1
# Le Docs\Refs\bowa\3dmodels, grava so em Docs\Refs\bowa\3dmodels\trabalho e confere os criterios da spec D2.
$blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
$env:PYTHONDONTWRITEBYTECODE = '1'
foreach ($s in 'etapa1_limpeza', 'etapa2_rig', 'etapa2_imagens', 'conferir', 'etapa3_uv', 'etapa4_cor', 'conferir_cor', 'etapa4_imagens') {
    Write-Host "== $s"
    & $blender -b --factory-startup --disable-autoexec --python-exit-code 1 --python (Join-Path $PSScriptRoot "$s.py")
    if ($LASTEXITCODE -ne 0) { Write-Host "$s falhou"; exit 1 }
}
