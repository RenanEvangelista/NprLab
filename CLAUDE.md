# NprLab: contexto do projeto

Passagem de bastão da conversa na nuvem (claude.ai) para o Claude Code local, em 23/12/2026.
Leia também `Docs/DESIGN.md` (documento técnico completo) antes de mudar arquitetura, orçamento ou critérios.

## O que é
Protótipo em Unity 6 URP de um Soulslike cujo visual segue **Homem-Aranha no Aranhaverso** e **Gato de Botas 2**.
Não é cel shading e não é Hi-Fi Rush, Guilty Gear Strive nem Sifu.
Objetivo atual, definido pelo Renan em 23/12/2026: uma **demo simples e jogável**, com uma heroína original de machado contra um inimigo e combate frenético no estilo de Wuthering Waves.
Escopo, marcos e donos de arquivo em `Docs/DEMO.md`. O trabalho é feito com os agents de `.claude/agents/`, coordenados pelo fluxo `/demo`.

## Com quem você trabalha
- Renan: engenheiro de software sênior, novo em Unity, não é artista 3D. Responda em português do Brasil, com passos concretos quando ele precisar clicar em algo.
- Quer automação e o mínimo de arte manual. Assets gratuitos com licença aberta valem para a prova de conceito.
- É direto. O primeiro vídeo foi rejeitado por não parecer Aranhaverso; o visual atual foi aprovado ("isso ai. seguindo muito como é o spider verse").

## Referência visual aprovada
`Docs/approved_frame.png` e `Docs/approved_clip.mp4`. Toda mudança visual se compara com eles.
- Luz em rampa de 5 tons coloridos, sombra violeta, contraluz laranja. Cada pincelada recebe um tom só.
- Pontilhado (halftone) só na passagem de luz para sombra. Hachura só no escuro.
- Contorno a tinta irregular, mais pesado no lado da sombra, só no personagem.
- Chapas de cor deslocadas, mais com a distância. Substitui o desfoque de profundidade.
- Poses em 12 por segundo, com câmera e tempo de jogo contínuos. Arco da espada é uma forma desenhada.

## Regras de decisão
- **Crítico visual** (instrução do Renan, literal): "The Visual Critic Agent should evaluate actual rendered frames and sequences against an explicit artistic rubric. It must not approve an implementation solely because the code compiles." A rubrica está em `Docs/DESIGN.md`, seção "Visual Critic remit".
- Aprovação visual nunca passa por cima da validação técnica nem da de desempenho.
- Ciclo: hipótese e critério antes do código, uma mudança por vez, captura, teste técnico, desempenho, visual. Depois de 4 ciclos sem passar, encerrar e registrar o motivo.
- Alvo: 1280×720, 30 FPS estáveis, **p99 ≤ 33,33 ms** no notebook, em executável, na tomada, após aquecimento. Número do editor não vale como aceite.

## Máquina
Ryzen 7 5700U, vídeo integrado AMD (os logs mostram "AMD Radeon(TM) Graphics", ID 0x164c), 12 GB de RAM, Windows 11, D3D11.
A RAM talvez seja 4+8 GB. Velocidade e canal não foram verificados; `run_lab.ps1` grava isso em `memory.json`.
Unity correta: **6000.3.31f1**, em `C:\Program Files\Unity\Hub\Editor\6000.3.31f1\Editor\Unity.exe`. A 6000.7.1f1 também está instalada: não abra o projeto nela.

## Comandos
Na raiz do projeto. O modo batch exige o editor **fechado** neste projeto (senão a Unity recusa abrir).
```powershell
# monta cena, materiais e pipeline e gera o executável
# pelo Unity CLI: a Unity.exe chamada direto não acha a licença Personal (código 198)
unity run "$PWD" --log-file Logs\build.log --no-tail --non-interactive -- -executeMethod NprLab.EditorTools.LabSetup.SetUpAndBuild
# compila, captura imagens, mede estabilidade e desempenho
powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1 -Quick     # teste rápido
powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1            # protocolo completo, uns 25 min
powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1 -SkipBuild # reaproveita o executável
```
- Procure no log: `error CS|Shader error|NPR Lab|Exception`. Não use `-nographics` em captura ou medição.
- Resultados em `Results\<data>`: `metrics.json`, `stability.json`, `memory.json` e imagens. É assim que você vê o render real sem abrir o editor.
- No editor: menu **NPR Lab > 1. Set up project**, depois Play. Teclas 1 Verse, 2 URP Lit, 3 Cel; WASD, Shift, clique para golpe, T alterna poses em 12/s, H esconde o painel.

## Onde está cada coisa
| Caminho | Papel |
| --- | --- |
| `Assets/NprLab/Shaders/VerseCore.hlsl` | Todas as regras do visual, sem código Unity. Ajustes de cor e tom começam aqui |
| `Assets/NprLab/Shaders/VerseHero.shader` | Personagem: luz, contorno (passe Ink), sombra, vetores de movimento |
| `VerseCity`, `VerseSky`, `VerseSmear`, `VerseComposite` | Cenário, céu, arco da espada e o único passe de tela cheia |
| `Runtime/` | `LabController` (variantes), `ClipPlayer` (poses), `PlayMode` (controles), `LabRunner` (medição e captura), `LabPath` (roteiro de 60 s) |
| `Editor/LabSetup.cs` | Cria cena, materiais e pipeline por código |
| `Tools/bake_stroke_map.py` | Gera o mapa de pinceladas de qualquer malha |
| `Tools/source/` | Gerador do herói e da cidade, e a prévia sem Unity |

`Assets/NprLab/Generated/` é regravado pelo Set up. **Não edite a cena à mão**: mude `LabSetup.cs`.

## Armadilhas já conhecidas
- O alfa da cor guarda o deslocamento das chapas. Por isso HDR fica desligado e a cor é de 8 bits. Todo material novo precisa escrever esse alfa via `PageOut`.
- As cores do `VerseCore` são valores de tela (gama). `PageOut` converte para linear.
- Eixos: Blender (x, y, z) → Unity (-x, z, -y). `ToPage(v) = (-v.x, -v.z, v.y)`.
- `albedo.png`: RGB em valores de tela; alfa 0 fosco, 0,5 brilhante, 1 emissivo. `stroke_map.png` é linear: RG normal da pincelada, B altura, A id.
- O passe de contorno usa `LightMode = SRPDefaultUnlit`.
- Ao exportar FBX, a armação tem de estar em `pose_position='POSE'`, senão os clipes saem congelados. O bake já faz isso.
- Estabilidade se mede pela **porcentagem de pixels que saltam mais de 8%** de luminância, não pela média, que esconde os saltos.

## Gerar o herói de novo
Testado em Linux com Python 3.13 e bpy 5.3.1; ainda não foi testado no Windows. Leva cerca de 1 minuto.
```powershell
pip install bpy numpy scipy opencv-python pillow
python Tools/source/build_assets.py            # gera em Tools/source/build
python Tools/source/build_assets.py --install  # e copia por cima dos arquivos em Assets
```
Reproduz `albedo.png` e `stroke_map.png` idênticos aos do projeto. Cores por região: lista `C` em `regions.py`
(0 calça, 1 faixa da coxa, 2 mãos, 3 rosto, 4 olhos, 5 botas, 6 casaco, 7 forro, 8 cachecol, 9 lâmina, 10 cabo).

Prévia do `VerseCore.hlsl` sem Unity (também precisa de `pip install slangpy`), depois do build acima e dentro de `Tools/source`:
`python gbuf.py`, `python coretest.py`, `python ink.py` → `build/core_ink.png`, na câmera do quadro aprovado.

## Estado em 23/12/2026
**Verificado no editor do Renan:** cena montada, Play funciona, golpe com arco funciona, troca Verse/URP Lit funciona, Console sem erros nem avisos. Capturas em `Docs/unity_*.jpg`.

**Leitura rápida do painel** (editor, janela com menos pixels que 1280×720, só indicativo): Verse 3,1 ms de GPU e 5,2 a 5,5 ms por quadro; URP Lit 2,3 ms e 4,9 ms.

**Ainda não feito:** executável, medição oficial, estabilidade em Unity, comparação do golpe na câmera do jogo com o quadro aprovado, tecla 3 (Cel), andar e correr vistos por mim.

## Próximos passos, em ordem
**Substituído por `Docs/DEMO.md`.** Os itens 1 e 2 estão feitos. Os defeitos do item 3 continuam valendo como lição para a heroína nova.
1. Criar o repositório Git (não há nenhum; combine com o Renan) para poder comparar e desfazer. O `.gitignore` já existe.
2. Rodar `run_lab.ps1 -Quick`, corrigir o que falhar e olhar as imagens.
3. Corrigir os defeitos vistos no render. As causas são hipóteses:
   - **Pernas e botas escuras demais e misturadas.** Calça `3a3560` e bota `43265e` são escuras já no albedo, e a rampa escurece mais. Tente clarear e separar essas cores em `regions.py`.
   - **Rosto some no capuz.** Rosto `4a4380` na sombra. Tente albedo mais claro ou um piso de tom para a região.
   - **Dentes e falhas no contorno das pernas.** Olhe a variação de largura (`pen`), `_InkPush` e malhas sobrepostas (calça sob a bota) no passe Ink.
   - **Serrilhado.** Parte é a aba Game ampliando 1,3x. Use 1280×720 fixo antes de julgar.
4. Protocolo completo de medição; trocar o orçamento estimado em `Docs/DESIGN.md` pelos números medidos.
5. Critérios do marco 1 em `Docs/DESIGN.md`: ainda faltam dois ambientes de luz alternáveis, chaves separadas para rampa, pinceladas, pontilhado e hachura, e tela dividida.
6. Decisão de seguir ou parar com o Renan. Só depois: personagem melhor (rosto, capuz, caimento da roupa) e a arena de combate.
