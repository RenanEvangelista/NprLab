# D0 Heroína: três direções e origem da malha

**Dono:** character-artist. **Unity:** não liberada. Critérios congelados em 23/12/2026.
Quem escolhe a direção e a origem da malha é o Renan. Ele não é artista 3D: decide olhando, sem precisar ler termo técnico.

## Hipótese
Três silhuetas bem diferentes, vistas nas mesmas condições e no tamanho do jogo, bastam para escolher uma direção antes de investir em malha.

## Resultado visível
Seis imagens que se abrem em ordem, mais uma página curta sobre de onde virá a malha. O Renan responde duas perguntas: "A, B ou C?" e "qual origem?".

## O que a imagem prova e o que não prova
Os conceitos são provisórios, feitos com volumes simples no Blender. Nenhuma malha daqui segue para o D2.
- **Precisa provar:** silhueta própria, contraste entre corpo leve e arma pesada, cores que se separam da cidade, rosto legível e leitura no tamanho do jogo.
- **Não precisa provar:** beleza do rosto, acabamento, caimento de tecido, shader Verse, animação, topologia. Escreva isso em uma linha no rodapé da primeira imagem.

## Condições iguais para A, B e C
- **Corpo:** adulta, 1,72 m sem cabelo nem enfeite. **Machado:** 80% a 95% da altura dela, cabeça grande e assimétrica, cabo longo, núcleo elétrico visível.
- **Pose única, "guarda":** peso na perna de trás, machado em diagonal nas duas mãos, cabeça do machado fora do contorno do corpo, rosto visível de frente.
- **Duas câmeras fixas:** frente em 3/4 e costas em 3/4. As costas importam: é como o jogador mais a vê.
- **Câmera do jogo:** campo de visão vertical de 46°, imagem de 1280×720, mirando 1 m acima do chão. Perto, a 3,4 m, ela mede cerca de 430 px; longe, a 5,6 m, cerca de 260 px. A câmera final nasce no D1; estas distâncias são as do projeto atual.
- **Fundo:** neutro claro nas imagens 1 a 3. Nas imagens 4 e 5, três faixas chapadas (piso, prédios, sol) com cores amostradas de `Docs/approved_frame.png`, iguais atrás de cada uma.

## Entregas
Imagens em `Docs/concepts/` (liberada por esta spec), com A, B e C lado a lado, sempre nesta ordem, com a letra embaixo:

| Arquivo | Tamanho | Conteúdo |
| --- | --- | --- |
| `D0_1_silhueta.png` | 1920×1080 | Preto puro, frente em 3/4 |
| `D0_2_cor_frente.png` | 1920×1080 | Blocos de cor chapada, frente, com a paleta (até 5 cores) embaixo |
| `D0_3_cor_costas.png` | 1920×1080 | O mesmo, de costas |
| `D0_4_jogo_perto.png` | 1280×720 | Costas, a 3,4 m, em dois tons: luz e sombra |
| `D0_5_jogo_longe.png` | 1280×720 | Costas, a 5,6 m, em dois tons: luz e sombra |
| `D0_6_corpo_base.png` | 1920×1080 | Corpo CC0 sem roupa detalhada: frente, perfil e costas. Mostra o ponto de partida real da opção sem custo |

Tom de luz = cor base. Tom de sombra = cor base × (0,40; 0,20; 0,72) em valores de tela, que é o segundo tom da rampa do `VerseCore.hlsl`.

Em `Tools/source/concepts/`:
- Scripts que geram tudo com o Blender 5.3.1, por um comando único escrito no topo do script principal, e um script que confere os números.
- `direcoes.md`, até 60 linhas: para cada direção, uma frase de ideia, o que a torna original, a paleta em hexadecimal, o que se move e a lista do que é proibido, item a item.
- `origem-da-malha.md`, até 80 linhas: a comparação abaixo.

## Origem da malha: comparação
Opções: (1) corpo CC0 do MakeHuman com script no Blender; (2) Meshy; (3) VRoid Studio; (4) compra de personagem pronta; (5) contratação de artista.
Para cada uma: custo com moeda e data, licença (uso comercial e permissão para ficar no repositório), esforço em passos do Renan e em ciclos de agent, compatibilidade com rig humanoide e mapa de pinceladas, maior risco e o que exige do Renan. Link oficial para custo e licença; em contratação, faixa vista em ao menos 2 plataformas, marcada como estimativa.
Termine com **uma** recomendação, um plano B e o sinal concreto que faria trocar de plano no D2.

Fatos já conferidos: `Tools/source/mesh_src/` tem o corpo base e o rig, mas só ajustes **masculinos**. O repositório oficial do MPFB tem os femininos (`universal-female-young-*`). MPFB não foi confirmado como instalado; Meshy não tem chave nem teto.

## Critérios
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | As 6 imagens existem, com nome, tamanho e ordem da tabela | Arquivos |
| 2 | Pose, câmera, altura do corpo e fundo iguais nas três: valores definidos uma vez no script e usados por todas | Script e imagem |
| 3 | Silhuetas distintas: em cada par, alinhadas pelos pés, interseção ÷ união ≤ 0,80 | Número do script |
| 4 | Na silhueta se distinguem cabeça, duas pernas e machado, sem legenda | Imagem 1 |
| 5 | Machado entre 80% e 95% da altura dela | Número do script |
| 6 | Um acento de cor só dela e do machado, a 25° ou mais de matiz das três cores do fundo | Número do script |
| 7 | Rosto contra a área vizinha (cabelo ou gola): contraste ≥ 2,0 na luz e ≥ 1,5 na sombra, pela fórmula da WCAG | Número do script |
| 8 | Calça contra bota: contraste ≥ 1,5 na luz e ≥ 1,3 na sombra | Número do script |
| 9 | Altura nas imagens 4 e 5: 430 e 260 px, com tolerância de 5% | Número do script |
| 10 | Nenhum item da lista "fica proibido" do DEMO.md em A, B ou C | Imagem e `direcoes.md` |
| 11 | As 5 origens com todos os campos; custo e licença com link e data, ou "não confirmado" | Leitura |

## Regras
- Não usar gerador de imagem ou de 3D. As referências da Bowa servem só para olhar: não copiar, enviar nem citar em prompt.
- Não instalar nada, nem pacote Python. Use o Blender e o que já existir na máquina; se faltar biblioteca, resolva com o que há.
- Pode baixar do repositório oficial do MPFB os ajustes femininos necessários, guardando em `Tools/source/mesh_src/`, **depois** de conferir na origem que são CC0. Nesse caso, crie `Docs/LICENSES.md` com origem, licença e data; só esta tarefa mexe nele no D0. Sem confirmação, use o que há e diga isso na imagem 6.
- Não alterar `Assets/`, os scripts atuais do herói nem `Tools/bake_stroke_map.py`.

## Orçamento em ms
Não se aplica: são imagens fora da engine. O custo da heroína real se mede no D2.

## Condição de parada
- Uma direção que lembre a Bowa pela silhueta é descartada e refeita, não retocada.
- Critério numérico impossível com a ideia: troque a ideia, não o número. Se nenhuma ideia passar, pare e mostre os valores.
- Se o Renan recusar as três, um novo ciclo parte do motivo dele. Depois de 4 ciclos, registre e leve opções. Combinar corpo de uma com machado de outra conta como novo ciclo.

## Ciclo 2 (23/12/2026)
**Motivo:** o Renan recusou A, B e C: "não gostei de nenhuma, pois o machado da Bowa tem corte nas duas partes da ponta [...] o que mais se aproximou foi a Bigorna, mas ainda sim passou longe do design".

**Hipótese:** com dois gumes opostos, partindo da C, a arma passa a ter a presença que ele procura sem copiar o machado da Bowa.

**O que muda**
- Onde o ciclo 1 pede "cabeça grande e assimétrica", vale: cabeça grande de **dois gumes opostos, simétrica no essencial**. Gumes curvos são permitidos. Detalhes pequenos podem variar entre os lados.
- As direções são **D, E e F**, nesta ordem, e partem da C. O machado é a prioridade. Cabelo e roupa também variam, porque o critério 3 continua valendo.
- Imagens em `Docs/concepts/`: `D0c2_1_silhueta.png`, `D0c2_2_cor_frente.png`, `D0c2_3_cor_costas.png`, `D0c2_4_jogo_perto.png` e `D0c2_5_jogo_longe.png`, nos formatos do ciclo 1. A imagem 6 e `origem-da-malha.md` não se repetem. Os arquivos do ciclo 1 ficam.
- `direcoes.md` ganha D, E e F, com a lista proibida conferida de novo.

**Critérios:** valem os de 2 a 10, lidos para D, E e F. O 1 vale para as 5 imagens acima; o 11 não se repete. Somam-se:

| # | Critério | Como se confere |
| --- | --- | --- |
| 12 | Duas lâminas opostas, uma de cada lado do cabo, ambas com fio; nenhuma é martelo, picareta ou contrapeso | Imagens 1 e 2 |
| 13 | Machado visto de frente, só a silhueta, dividido pelo eixo do cabo: área da lâmina menor ÷ maior ≥ 0,80 | Número do script |
| 14 | As duas lâminas aparecem na imagem 1 e na 5, sem que corpo ou cabelo cubra uma delas | Imagens 1 e 5 |
| 15 | O machado não tem a combinação da Bowa: preto e roxo, estrela, faixa com espinhos | Imagens 2 e 3 |

**Parada:** a mesma do ciclo 1. Este é o ciclo 2 de 4.

## Ciclo 3 (23/12/2026)
**Motivo:** o Renan gostou da F, mas não do corpo: "gostei da cometa. porem o [corpo] da personagem achei bem basico e nao muito feminino. a bowa tem um shape mais [atlético] com cintura fina, magra e saudavel".

**Hipótese:** com corpo atlético feminino, rosto próprio e roupa ajustada, a F (Cometa) pode ser aprovada.

**O que muda**
- Três colunas, nesta ordem: **F** atual, para comparar; **G**, corpo novo com o machado da F melhorado; **H**, o mesmo corpo novo com o machado da E nas cores da Cometa.
- Imagens em `Docs/concepts/`: `D0c3_1` a `D0c3_5`, com os nomes finais e formatos do ciclo 2. Mais duas, de 1920×1080: `D0c3_6_corpo.png`, corpo antigo e novo lado a lado, de frente, perfil e costas; e `D0c3_7_rosto.png`, rosto novo de frente e em 3/4.

**Critérios:** o 1 vale para as 7 imagens acima. O 3 não vale, porque G e H são a mesma pessoa; o 11 não se repete. Os demais, até o 15, valem para G e H. Somam-se:

| # | Critério | Como se confere |
| --- | --- | --- |
| 16 | Corpo novo, de frente, sem roupa volumosa: largura da cintura ÷ quadril ≤ 0,74 e cintura ÷ ombros ≤ 0,68 | Número do script |
| 17 | Altura de 7,5 a 8 cabeças. Adulta, magra e saudável, com músculo visível em braços, ombros e pernas; sem costela aparente nem membros finos demais | Número do script e imagem 6 |
| 18 | A cintura continua visível com a roupa, na silhueta de frente e de costas | Imagens 1 e 3 |
| 19 | O rosto se lê como de mulher adulta, sem depender do cabelo | Imagens 2 e 7 |

**Parada:** a mesma do ciclo 1. Este é o ciclo 3 de 4.

## Encerramento (23/12/2026)
- **Resultado:** ciclos 1 a 3 recusados. Do ciclo 3, o Renan disse: "nao gostei. criei eu mesmo com uma ferramenta a parte com concept. armazenei na pasta refs". Não haverá ciclo 4.
- **Direção:** definida pelo concept do Renan, em `Docs/concepts/heroina_escolhida.webp` e `heroina_escolhida_rosto.webp`. A descrição está no `Docs/DEMO.md`.
- **Critérios:** os desta spec não se aplicam ao concept dele e não foram medidos nele. O D2 terá critérios próprios.
- **Em aberto:** a origem da malha. A comparação está em `Tools/source/concepts/origem-da-malha.md` e a decisão é do Renan.

## Fora
Malha final, rig, UV, pinceladas, expressões, inimigo, animação, efeito elétrico, nome e história da heroína.
