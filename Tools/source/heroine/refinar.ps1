# Comando unico da spec D2, na raiz do projeto (cerca de 12 min):
#   powershell -ExecutionPolicy Bypass -File Tools\source\heroine\refinar.ps1
#   powershell -ExecutionPolicy Bypass -File Tools\source\heroine\refinar.ps1 -De para_animar     # recomeca dessa etapa
# Le Docs\Refs\bowa\3dmodels, grava so em Docs\Refs\bowa\3dmodels\trabalho e confere os criterios.
# Erro para tudo. Codigo 3 (criterio nao cumprido, arquivo gravado) segue adiante, mas o comando termina em falha e diz qual.
param([string]$De = 'etapa1_limpeza')
$blender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
$env:PYTHONDONTWRITEBYTECODE = '1'
$passos = 'etapa1_limpeza', 'etapa2_rig', 'etapa2_imagens', 'conferir', 'etapa3_uv', 'etapa4_cor', 'conferir_cor', 'etapa4_imagens', 'para_animar', 'etapa5_pinceladas conferir', 'etapa5_pinceladas', 'etapa6_saida'
$inicio = [array]::IndexOf($passos, $De); if ($inicio -lt 0) { Write-Host "Etapa desconhecida: $De. Opcoes: $($passos -join ', ')"; exit 1 }
$pendentes = @()
foreach ($p in $passos[$inicio..($passos.Count - 1)]) {
    $s, $extra = $p -split ' '; Write-Host "== $p"
    & $blender -b --factory-startup --disable-autoexec --python-exit-code 1 --python (Join-Path $PSScriptRoot "$s.py") -- $extra
    if ($LASTEXITCODE -eq 3) { $pendentes += $p } elseif ($LASTEXITCODE -ne 0) { Write-Host "$p falhou"; exit 1 }
}
if ($pendentes) { Write-Host "CRITERIO NAO CUMPRIDO em: $($pendentes -join ', ')"; exit 3 }
Write-Host 'TODOS OS CRITERIOS PASSAM'