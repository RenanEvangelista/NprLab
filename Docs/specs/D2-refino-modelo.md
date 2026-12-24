# D2 Refino do modelo da heroína e do machado

**Dono:** character-artist. **Unity:** não liberada. Critérios congelados em 24/12/2026. "(inicial)" marca limite de projeto, ainda não testado.
**Desenho:** `Docs/concepts/heroina_escolhida.webp`, `heroina_escolhida_rosto.webp` e `heroina_folha_modelo.jpeg`. Se divergirem, vale a folha de modelo.
**Originais, só leitura:** `Docs/Refs/bowa/3dmodels/person/*.fbx` e `Docs/Refs/bowa/3dmodels/machado.glb`.

## Hipótese
O modelo gerado pelo Renan já tem silhueta e rosto bons. Corrigindo furos, pesos do casaco, cor e pinceladas, ele serve ao shader Verse sem ser refeito.

## Resultado visível
A mesma heroína do concept, colorida, com casaco que cai do corpo em vez de subir com as mãos, legível no tamanho do jogo.

## Ponto de partida (medido no Blender)
- **Personagem:** 26.550 triângulos, 17 ilhas, 55 aberturas, 50 arestas não-manifold, sem UV nem material, altura 1,0, 65 ossos `mixamorig`. A barra do casaco está presa aos ossos dos dedos: é o defeito mais grave. Cabelo sem ossos, olhos lisos, dedos pontudos.
- **Machado:** cerca de 10 mil triângulos em umas 45 peças, sem UV nem material, com furos, fragmentos soltos e defeitos numa lâmina e na ponteira.

## Etapas, em série
Cada etapa salva um `.blend` e uma imagem. Só avance se os critérios dela passarem. Em cada **Parada**, encerre a tarefa e devolva para o coordenador olhar.
1. **Limpeza e silhueta.** Soldar, fechar furos, remover fragmentos, corrigir lâmina e ponteira. Pontas dos dedos arredondadas. Escala final. Triângulos novos só em contorno que aparece facetado e em dobra (ombro, cotovelo, joelho, quadril, mãos, barra do casaco).
2. **Pesos e ossos.** Casaco: 4 correntes de 3 ossos (frente e costas, dos dois lados), presas ao quadril. Cabelo: 3 correntes de 3 ossos, presas à cabeça; tranças seguem a mais próxima. Manter os nomes `mixamorig`. **Parada 1:** forma e poses.
3. **UV e regiões.** Uma região por cor e material, incluindo pele, íris, cabelo, contas, casaco, forro, traje, correias, metal, botas e linhas acesas. No rosto, ao menos 2 vezes a densidade média de pixels da textura.
4. **Albedo** 2048, um para ela e um para o machado: RGB em valores de tela; alfa 0 fosco, 0,5 brilhante, 1 emissivo. Íris, sobrancelha, implantes e linhas acesas são pintados, sem geometria nova. **Parada 2:** o Renan escolhe o tom do casaco.
5. **Mapa de pinceladas** 2048, mesma receita do herói atual (`build_assets.py`: largura 0,046 m, mínimo 0,42, detalhe 0,62). O `bake_stroke_map.py` precisa de scipy e Pillow, que não vêm no Blender: faça em `Tools/source/heroine/` uma adaptação só com o que o Blender traz, sem alterar o original.
6. **Saída.** `heroina.fbx` e `machado.fbx` separados, com a armação em `pose_position='POSE'`, e reimportação no Blender para conferir.

**Teto:** 45.000 triângulos na heroína e 10.000 no machado (inicial). O herói atual tem 45.646 e é o único custo já medido; o contorno desenha a malha de novo, e ainda virá o inimigo. O teto não é meta.

## Intocável e simplificável
- **Intocável:** silhueta; casaco comprido com fenda e forro magenta; cabelo longo com tranças; linhas acesas; rosto; machado de dois gumes com losango, ponta de lança e encaixe vermelho-alaranjado.
- **Simplificar:** correias, fivelas, bolsos, placas e costuras viram blocos de cor. Mochila e botas ficam com a forma do modelo, só pintadas. Linhas acesas: poucas e grossas, com 2 px ou mais a 3,4 m; as menores saem. Raios do machado são efeito e ficam para o D4.

## Critérios
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | Zero aresta com 3 ou mais faces, zero fragmento solto com menos de 5 triângulos. Toda abertura restante está numa lista, com motivo (borda de tecido ou cabelo) | Script |
| 2 | Triângulos dentro do teto | Script |
| 3 | Heroína com 1,72 m, da sola ao topo do cabelo, ±1%. Machado com 1,24 m ±5%, que é a proporção do concept (cerca de 0,72 da altura dela, medida na vista de costas) | Script |
| 4 | Silhueta de frente, perfil e costas: interseção ÷ união com o original ≥ 0,97 (inicial). Mãos e defeitos corrigidos contam na conta | Script |
| 5 | Nenhum vértice da saia do casaco, abaixo do cinto, tem peso de braço, mão ou dedo. Girando só braços e mãos, ela se move 0 mm | Script |
| 6 | Até 4 influências por vértice, com soma 1; nenhum vértice sem peso | Script |
| 7 | Seis poses: machado acima da cabeça, giro à esquerda, giro à direita, descida agachada, corrida e salto. Até 0,5% das arestas passa de 2 vezes o comprimento original e nenhuma passa de 4 (inicial) | Script |
| 8 | Nas seis poses, nenhuma peça rasga ou se solta, e o casaco não atravessa a perna de forma visível na câmera do jogo | Imagem 2 |
| 9 | UV em 0 a 1, com sobreposição ≤ 0,5% da área usada | Script |
| 10 | Tom de luz do casaco: contraste ≥ 1,5 com prédios (`#6c1e61`) e com piso (`#70438a`), fórmula da WCAG, matiz a até 15° do `#41315a` | Script |
| 11 | Rosto contra cabelo: ≥ 2,0 na luz e ≥ 1,5 na sombra. Traje contra botas: ≥ 1,5 e ≥ 1,3. Sombra = cor × (0,40; 0,20; 0,72) em valores de tela | Script |
| 12 | Na câmera do jogo a 5,6 m, de costas, se distinguem cabelo, casaco, pernas e machado; a 3,4 m, de frente, se distinguem os dois olhos | Imagens 4 e 5 |
| 13 | Pinceladas cobrem ≥ 99% dos pixels usados do mapa. A adaptação, rodada sobre `Assets/NprLab/Art/Hero/mesh.fbx` (só leitura), dá cobertura e inclinação p95 a até 5% das do `stroke_map.png` atual | Script |
| 14 | O machado tem `blade_base` e `blade_tip` no gume A e `blade_base_b` e `blade_tip_b` no gume B, nas duas pontas de cada fio, a até 1 cm. A mão direita tem o osso `arma_r` | Script |
| 15 | Os FBX reimportados mantêm altura, triângulos, ossos, pesos e UV | Script |

**Por que o casaco clareia:** a cor do concept tem contraste de 1,10 com os prédios. O desenho não muda, só o valor. Na sombra, a cor da roupa não garante 1,5 contra os prédios: registre o número. Contraluz, contorno e forro ajudam, e isso só se julga na engine.

## Imagens para o Renan
Com uma linha de legenda em português, sem termo técnico:
1. `1_antes_depois.png`, 1920×1080: original e refinada, frente, perfil e costas; machado ao lado. Na Parada 1.
2. `2_poses.png`, 1920×1080: as seis poses, com o machado nas mãos. Na Parada 1.
3. `3_cor_casaco.png`, 1920×1080: roxo do concept e roxo proposto, lado a lado, diante do cenário. Na Parada 2.
4. `4_jogo_perto.png` e `5_jogo_longe.png`, 1280×720: câmera de 46° vertical, mirando 1 m de altura, a 3,4 e 5,6 m, de frente e de costas, em luz e sombra, sobre as cores de `Docs/approved_frame.png`. Na Parada 2.
5. `6_rosto.png`, 1920×1080: rosto de frente e em 3/4 ao lado do concept. Na Parada 2.

São renders do Blender: provam forma, dobra e cor. **Não provam o visual Verse nem o desempenho.**

## Caminhos e regras
- Scripts em `Tools/source/heroine/`, com um comando único no topo do principal e sem dados da malha dentro. Tudo que deriva do modelo, **inclusive as imagens**, fica em `Docs/Refs/bowa/3dmodels/trabalho/`.
- Licença: os modelos vêm do plano pago do Tripo, segundo o Renan, e ela não bloqueia mais o trabalho (registro em `Docs/LICENSES.md`). Ainda assim, nesta tarefa nada vai para `Assets/` nem para o Git: isso acontece depois da revisão do modelo. Não fazer commit.
- Sem gasto, instalação ou envio do modelo a serviço externo. Não alterar os originais, `Tools/bake_stroke_map.py` nem outros scripts.

## Orçamento em ms
Não se mede aqui: nada roda na engine. O limite que vale agora é o teto de triângulos e 2 texturas de 2048 por modelo. A tarefa seguinte mede contra os 4,5 ms de GPU para dois personagens, do `Docs/DESIGN.md`.

## Condição de parada
- Critério que não passa sem mudar a silhueta ou o rosto: pare e mostre. Não refaça o modelo nem mude o número.
- Se a adaptação do mapa de pinceladas falhar no critério 13, pare: a opção é o Renan autorizar scipy e Pillow.
- Depois de 4 ciclos numa mesma etapa, registre o motivo e leve opções ao Renan.

## Fora
Unity, crítico visual, clipes de animação, física de tecido, expressões faciais, efeito elétrico, inimigo e troca do herói atual.
