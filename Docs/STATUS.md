# Andamento da demo

> **Projeto encerrado por enquanto em 24/12/2026, por decisão do Renan.** Motivo: o resultado das animações e a qualidade dos agents de animação e de efeitos ficaram abaixo do que ele queria. Ele pretende voltar quando os agents estiverem melhores. O repositório fica como estudo.
>
> **Onde parou:** versão 7 jogável (kit com pesado, lançador, aéreos e mergulho; 205 testes) e estilo Neon aprovado por ele. O combo com uma mão entrou no projeto e compila, mas **não foi conferido nem testado**. Os raios do estilo Neon estavam no começo e não entraram.
>
> **O que aprendemos:** poses por script chegaram a cerca de 6,5 de 10 na avaliação do crítico visual, e o animator estimou 6 ou 7 como teto. Agents que só veem quadros parados não julgam ritmo nem peso. Para retomar, comece por movimento capturado ou clipes profissionais, e só depois efeitos e câmera.

Só o coordenador (a conversa principal) altera este arquivo, ao fim de cada etapa. É por aqui que uma conversa nova retoma o trabalho.

**Marco atual:** D1 (specs) e D2 (refino do modelo), em paralelo
**Esperando o Renan:** nada por enquanto; a próxima parada é a Parada 1 do refino (forma e poses)

## Tarefas
| Tarefa | Agent | Ciclo | Situação |
| --- | --- | --- | --- |
| D0 specs | game-director | 1 | prontas em `Docs/specs/`, conferidas pelo coordenador |
| D0 ficha de combate | combat-designer | 1 | pronta em `Docs/combat/ficha.md`, tabelas conferidas por script; valores não testados em jogo |
| D0 conceito da heroína e do machado | Renan | - | escolhido: `Docs/concepts/heroina_escolhida.webp` e `heroina_escolhida_rosto.webp`. Ciclos 1 a 3 do character-artist recusados |
| D0 levantamento de animações | animator | 1 | pronto em `Docs/animation/clip-survey.md`; retarget não testado |
| D2 spec do refino do modelo | game-director | 1 | pronta em `Docs/specs/D2-refino-modelo.md`, conferida pelo coordenador |
| D2 refino do modelo, etapas 1 e 2 (malha e rig) | character-artist | 1 | **aprovado pelo Renan em 24/12/2026** (forma e poses). 36.056 e 8.858 triângulos. Ressalvas: emenda do cabelo no ombro esquerdo, axila amassa com braços erguidos |
| D2 UV e cor, até a Parada 2 | character-artist | 1 | **casaco B aprovado pelo Renan** (24/12/2026) (imagens 3 a 6 em `Docs/Refs/bowa/3dmodels/trabalho`). Só a B passa no critério 10. Corpo novo avaliado: recomendado só para criar animações, sem trocar o modelo |
| D2 etapa 5: mapa de pinceladas | character-artist | 4 | heroína passa (99,67%). **Machado não cumpre o critério 13: 98,93%, pede 99%**; a falta está em parafusos de 1 a 2 cm. Espera o Renan aceitar ou não |
| D2 etapa 6: FBX finais | character-artist | 1 | pronta: critérios 14 e 15 passam, conferidos no Blender; falta ver a importação na Unity. Mão esquerda entra até 9 mm no cabo, com ajuste de 10 mm a aplicar nos clipes |
| D2 cor pensada para a pipeline Verse | character-artist | 1 | cor v2 no jogo, `Results/heroina_cor_v2`: cabelo azul, mochila e luvas âmbar, traje petróleo. **Espera o Renan.** Na sombra o casaco ainda se mistura com o piso (42 contra 48) e a contraluz cobre cabelo e mangas |
| D1 specs | game-director | 1 | prontas em `Docs/specs/D1-*.md`, conferidas pelo coordenador. Fatias A, B e C; só a A está congelada |
| D1-A dados (`fight.json`) e lacunas da ficha | combat-designer | 1 | pronto: ficha e JSON iguais, conferidos por script |
| D1-A contratos, simulação, comandos e HUD, com inimigo parado como alvo | gameplay-engineer | 1 | pronto fora da Unity: critérios 1 a 6 passam em programa de console, refeito pelo coordenador. HUD e mouse não vistos |
| D1-A IA do inimigo | enemy-engineer | 1 | pausada a pedido do Renan: `EnemyBrain` escrito, medição não concluída. Retomar depois que o combo agradar |
| D1-A animação provisória da heroína | animator | 1 | pronta fora da Unity: 4 golpes distintos nas tiras, contatos em 130, 140, 170 e 250 ms. Falta ligar na cena |
| Ritmo da heroína: estudo, ficha e JSON sem postura, kit de ataque | combat-designer | 1 | pronto: 1.340 células iguais entre ficha e JSON; 4,60 acertos/s na simulação (antes 2,63). Sensação só se julga jogando |
| D1-A2 spec e regras de altura | game-director, combat-designer | 1 | prontas: `Docs/specs/D1-a2-kit-ataque.md` e ficha, seção 5. As três rotas fecham no papel; nada simulado |
| D1-A2 primeira leva de efeitos | vfx-artist | 1 | tabela 4b inteira desenhada numa cópia, prévias em `Results/efeitos_previa`. Falta Unity: shader, encaixe e custo em ms. Aberto: até 0,5% da tela com 5 a 7 camadas na explosão (limite 4, critério 10) |
| D1-A câmera da luta e impacto | camera-feel-designer | 2 | pronta e vista no executável (`Results/fight_a4`): machado inteiro no golpe 4 e ninguém na frente da lente. Ela ocupa 44 a 45% da altura de perto (antes 56%). No canto a 245° a composição fica fraca |
| D1-A montagem da cena e executável | graphics-engineer | 1 | pronta: o executável abre e a heroína bate no alvo; vazio lateral coberto; laboratório idêntico pixel a pixel, segundo o agent |
| D1-A integração: memória de combo, reação do alvo, lados e HUD | gameplay-engineer | 1 | pronta: jogada com teclado e mouse simulados; combo de 7 acertos e 56 de dano. Arco do golpe 3 fica de perfil e quase não aparece (vfx-artist) |
| D1-A avanço até o alvo | combat-designer, gameplay-engineer | 1 | pronto: segurando direção, 7 acertos e 56 de dano no executável |
| D1-A movimento contínuo (corpo em todo quadro, IK, inércia no tecido): prova com leve 3 e pesado | animator | 1 | **espera o Renan**, vídeos em `Results/movimento_v1`. O sistema toca clipes de outras fontes (GLB ou FBX). Pés ainda deslizam em 1/4 dos quadros junto ao chão; leves 1, 2 e 4 ainda sem clipe. Pede contato em 290 ms (leve 3) e 640 ms (pesado). Ainda numa cópia |
| Combo de 4 golpes animado à mão no rig da heroína, com o machado dela | animator | 2 | refeito, vídeo em `Results/movimento_v3`: cortes em 3 a 5 quadros, giro de 642° no ar, salto de 1,62 m, 2,35 s no total. Exportando para o jogo. **Espera a opinião do Renan** |
| Corrida, arrancada, freada, curvas e guarda no rig da heroína | animator | 1 | exportadas para o jogo, ainda não vistas na Unity |
| Rampa da corrida e corpos que não se sobrepõem | gameplay-engineer | 1 | código pronto e conferido no console (30, 60 e 120 FPS iguais, 0 byte); a rampa liga quando a ficha trouxer os dois parâmetros. Falta ver no jogo. O HUD ainda aloca texto por quadro: fica para o HUD final |
| D1-A câmera atrás da heroína, livre no mouse, com correção suave para o inimigo | camera-feel-designer | 4 | **aprovada pelo Renan jogando** `Builds/Jogar_camera_v3` (24/12/2026): não mudar posição, distância nem velocidade de volta. Sem inclinação nem impacto nos golpes 1 a 3. Fraco: ele fica grande na frente quando ela dá a volta. O roteiro do `FightRunner` e o critério 10 precisam ser refeitos para esta vista |
| Efeitos de impacto na Unity e fundo completo | graphics-engineer | 1 | pronto: 86 testes, custo dentro do ruído (indicativo), Lab idêntico pixel a pixel. Jogável em `Builds/Jogar_v3_efeitos`, vídeo em `Results/efeitos_v1`. **Espera o Renan** quanto à força e ao piscar. Falta o crítico visual |
| Encaixe da heroína e do machado na Unity, com clipes completos | graphics-engineer | 1 | **pronto: ela está no jogo.** 86 testes, contato com erro de 0 ms, Lab idêntico. Jogável em `Builds/Jogar_v4_heroina`, capturas em `Results/heroina_unity`. Guarda e corrida provisórias; esquiva, dano e morte sem clipe (fica em guarda) |
| Tempos do combo leve casados com a animação nova | combat-designer | 2 | ficha e `fight.json` prontos: 6 acertos, 2,4 s, corrida a 5,5 m/s, distância de 1,75 m; falta passar nas regras reais. **Risco:** golpe 4 só acerta aos 620 ms; se parecer lento, 515 |
| Avanço até a distância certa e testes com os tempos novos | gameplay-engineer | 1 | pronto: 86 testes no console, contato a 1,75 m, na borda ninguém treme; o alvo só volta ao centro 1 s depois do último golpe. Falta o EditMode na Unity. Com `piso_x` 16, caberiam quase dois combos inteiros antes da borda (hoje, um) |
| Esquiva animada, recuo e corrida a 5,5 m/s | animator | 1 | na versão 5; a ponta do machado atravessa o casaco na virada |
| Clipes novos tocando sem patinar, efeitos com os acertos novos | graphics-engineer | 1 | na versão 5; resta deslize de 0,26 a 0,40 m ao sair cedo do recuo e um pulo de 24 cm da corrida para o golpe 1 |
| Câmera viva no combo: reenquadrar o inimigo que sai de vista e acompanhar os golpes | camera-feel-designer | 5 | **espera o Renan jogar:** `Builds/Jogar_v5_combo` (calma, 85°/s, fundo de 18,7 px por quadro) e `Builds/Jogar_v5_camera_rapida` (130°/s, 27,2 px; o ciclo 3 teve 22,8 a 24,5). 86 testes na Unity. Aberto: pernas fora da tela por 0,2 s no recuo; os dois inteiros na tela em 66% das amostras, meta de 95% |
| Esquiva que termina dentro do inimigo | gameplay-engineer | 1 | corrigida, 128 testes no console: atravessa, encurta ou contorna (1,6 a 3,6 m). Na versão 6 |
| Pés na esquiva de comprimento variável, saída do recuo e pulo da corrida para o golpe 1 | graphics-engineer | 2 | na versão 6: pior deslize de 281 para cerca de 30 mm por quadro. Aberto: na entrada do golpe 1 os dois pés saem do chão por 10 quadros; correr contra a borda patina (72 mm); atacar correndo de costas para ele dá um tranco no quadril (até 396 mm) |
| Rastros grandes que seguem a lâmina e peso do acerto | vfx-artist | 2 | prontos: **versão 6 com o Renan**, `Builds/Jogar_v6_rastros`; vídeo em `Results/efeitos_v2`. 128 testes na Unity. GPU p99 de 2,58 ms, não oficial; um pico isolado de 13,2 ms sem explicação. Falta o crítico visual |
| **D1-A3 kit completo e queda que bate** (versões 7 e 8) | combat-designer, gameplay-engineer, animator; depois câmera, efeitos e integração | 1 | ficha pronta (7 rotas, 1561 células iguais ao JSON); regras, comandos, recargas e HUD em uGUI juntados, **205 de 205 testes na Unity**. Em cópias: clipes (animator), efeitos (vfx-artist) e câmera (camera-feel-designer). Aberto: carregar o pesado não aumenta o dano; ultimate em 14,9 s no jogo perfeito |
| **Versão 7** (combo mais curto, queda em 55 ms, pesado, lançador, aéreos, mergulho, reação do alvo) | graphics-engineer | 1 | **com o Renan:** `Builds/Jogar_v7_kit`; vídeos em `Results/kit_v7`. 205 de 205 testes, 0 exceções. A troca de golpe jogava fora a velocidade do corpo (208, 22, 465 graus/s): corrigido em `PoseInertia.cs`. Ciclone, cometa e ultimate desligados por `shortKit` em `FightDirector.cs`. Aberto: topo dos arcos fora do quadro; alvo no ar vira um bloco de tecido e cai de um quadro para o outro; atacar correndo de costas para ele dá tranco (até 529 mm, pior que na 6); alvo perde o verde na sombra |
| **Estilo gráfico do vídeo (variante Neon): teste de visual** | graphics-engineer, character-artist; depois vfx-artist | 1 | **aprovado pelo Renan jogando** `Builds/Jogar_estilo_teste` (F6 alterna com a Verse), imagens em `Results/estilo_anime`. 205 testes, 0 exceções; +0,84 ms de GPU sobre a Verse, não oficial; Verse idêntica. Longe da referência: cenário perto da câmera (caixas lisas, sem rua), chão, inimigo de outro estilo, costas dela escuras na câmera do jogo, efeitos ainda chapados. Cintilação da linha não medida |
| **Efeitos de energia no estilo novo** | vfx-artist, depois graphics-engineer | 1 | em andamento, numa cópia |
| **Piloto de animação AAA: combo leve com uma mão** | animator, depois visual-critic | 4 | **espera o Renan ver** `Results/animacao_aaa/2_antigo_esquerda_novo_direita.mp4`. Pose e silhueta melhores; o próprio animator diz que ainda não é AAA (notas de 5 a 7) e estima 6 ou 7 como teto de poses por script. Só o golpe 4 tem a ordem quadril, peito, braço, machado. Decisões: salto com uma ou duas mãos; giro do golpe 3 com uma volta (eram duas). Corrida, esquiva e demais golpes ainda são de duas mãos |
| Heroína na sombra (contraluz e rampa por material) e linhas de velocidade na pancada final | graphics-engineer | 1 | pronto: casaco 27% mais claro que o piso na sombra, laranja de 26% para 8% de frente, Lab idêntico, 86 testes. `Results/heroina_sombra_v1`. As linhas (`_VerseRush`) esperam a câmera acionar; não vistas em movimento |
| D1-A2 contratos, regras, comandos e barra de energia | gameplay-engineer | 1 | em andamento, numa cópia |
| D1-A testes, `FightRunner` e medição | qa-performance, depois visual-critic | 1 | 86 de 86 testes passam; medidor pronto (`Tools/run_fight.ps1`). Ensaio não oficial: p99 7,0 ms. **Falham:** enquadramento 58,4% (90,4% sem cachecóis; pede 95%), cerca de 150 bytes por quadro no HUD, resposta a 30 FPS 64,6 ms (pede 50; a 60 FPS dá 32). Medição oficial espera animação, câmera e efeitos |
| D1-A prévia jogável | coordenador | 1 | entregue ao Renan em `Builds/Jogar_v1_previa`, sem investida nem efeitos; **recusada pelo Renan**: animação travada e câmera sem impacto |

## Decisões do Renan
- 23/12/2026: demo com uma heroína original de machado, um inimigo, combate no estilo de Wuthering Waves.
- 23/12/2026: ferramentas externas liberadas quando os agents conseguirem operá-las. Sem gasto definido: Meshy fica parado até haver chave e teto.
- 23/12/2026: recusou A, B e C do ciclo 1. Motivo: o machado da Bowa tem corte nos dois lados da cabeça, e os três conceitos só tinham de um. C (Bigorna) foi o que mais se aproximou, mas ainda ficou longe do design. Vale daqui em diante: machado de dois gumes, no lugar da cabeça assimétrica.
- 23/12/2026: gostou da F (Cometa). Pediu para refazer o corpo, que achou básico e pouco feminino: atlético, cintura fina, magro e saudável, como o da Bowa. Não comentou a troca pelo machado da E.
- 23/12/2026: recusou G e H e criou o próprio concept, em ferramenta externa: cabelo preto longo com tranças finas, casaco comprido roxo com forro magenta, traje escuro com linhas acesas, machado de dois gumes da Cometa com raios magenta. É a direção da heroína. O roxo e preto passam a valer por escolha dele.
- 24/12/2026: origem da malha: modelo gerado por ele em ferramenta externa (os nomes internos indicam Tripo) e refinado pelos agents no Blender. Arquivos em `Docs/Refs/bowa/3dmodels/`, fora do Git até a licença ser confirmada.
- 24/12/2026: os modelos saíram do plano pago do Tripo. Podem entrar no Git e em `Assets/` depois de refinados e revisados.
- 24/12/2026: D1 liberado, em paralelo com o refino. Lembrou que os modelos ainda passam pela revisão do agent especialista e que as animações ainda não existem: o D1 não depende de nenhum dos dois.
- 24/12/2026: na primeira entrega do D1 o inimigo fica parado como alvo; o foco é a personagem principal batendo nele. Vale sobre o texto da D1-a: `E_FAST` e a IA entram na entrega seguinte.
- 24/12/2026: removeu o sistema de postura e quebra (barra, `E_BREAK` e recompensas em postura). Vale sobre a ficha, o DEMO.md e as specs até serem corrigidos.
- 24/12/2026: aprovou adiantar o resto do ataque da heroína (pesado, lançador, aéreo 1 e 2, descida e explosão) contra o alvo parado, como segunda versão jogável. Aparo, esquiva perfeita, contra-ataque e IA ficam para depois.
- 24/12/2026: reforçou que os ataques do inimigo não entram agora. Nenhum agent trabalha em ataque, IA ou defesa contra ataque (aparo, esquiva perfeita, contra-ataque) até o Renan liberar.
- 24/12/2026: quer animações bem frenéticas e efeitos de grande impacto, como em Wuthering Waves. Entra na spec da D1-A2: referência de ritmo estudada pelo combat-designer antes de mexer na ficha, e uma primeira leva de efeitos de impacto do vfx-artist já nessa versão, sem esperar o D4. Limites: ação legível, nenhum passe novo de tela cheia, p99 de 33,33 ms.
- 24/12/2026: respondeu "ok" ao pedido de aprovação da forma e das poses da heroína; o artista segue para a cor (Parada 2).
- 24/12/2026: **jogou a prévia da versão 1 e não gostou.** Animações dos golpes duras, travadas, nada fluidas nem realistas; câmera sem efeito percebido durante os ataques. Referência: Augusta, de Wuthering Waves (arma pesada, fluida, com impacto no golpe e na câmera). Consequência: o corpo deixa de usar poucas poses paradas em 12 por segundo; a D1-A2 só volta depois que o combo leve agradar.
- 24/12/2026: **foco em qualidade gráfica, animação e combate.** Resposta ao comando e FPS ficam para depois e não travam esta primeira demonstração: o critério 7 (resposta) e a escolha entre 30 e 60 FPS estão adiados, não aprovados. As medições continuam sendo registradas.
- 24/12/2026: entregou um corpo base da heroína, com roupa esportiva, sem casaco, cabelo nem arma, no mesmo esqueleto (65 ossos), para facilitar a animação. Perguntou por ferramentas de IA para criar animações realistas e personalizadas.
- 24/12/2026: **recusou a câmera do ciclo 3** (dor de cabeça, posição errada). Quer a câmera de Wuthering Waves: atrás da personagem, movida pelo jogador durante o combate, com o jogo corrigindo o foco para o inimigo.
- 24/12/2026: achou uma ferramenta que anima por prompts e vai gerar os clipes; arquivos em `Docs/Refs/animacoes` (fora do Git). Nome, licença e formato da ferramenta ainda não informados.
- 24/12/2026: quer a heroína e o machado dele no jogo logo. Ferramentas externas de animação seguem em avaliação por ele; por enquanto o animator cria animações realistas e fortes direto no rig.
- 24/12/2026: **aprovou a câmera**: sem dor de cabeça, gira 360°, volta ao inimigo e distância boas. O que segue ruim para ele: o modelo provisório, a animação dos golpes e a do andar. Essa é a prioridade.
- 24/12/2026: **escolheu o casaco B** e liberou o artista do concept: vale o que melhor encaixa na arte do jogo e na pipeline no estilo Aranhaverso.
- 24/12/2026: jogou com a heroína: melhorou, ainda não é o ideal. Gostou do giro e do salto final. Quer velocidade, vigor de atleta com superpoder, pegada de hack and slash e câmera profissional, que reenquadre o inimigo quando ele sai de vista no meio do combo. Referência de nível, pedida pela segunda vez: Augusta e Chisa.
- 24/12/2026: jogou a versão 6: **gostou muito do avanço, dos golpes e dos efeitos.** Falta variedade (básicos, pesados, skills e ultimate) e mais velocidade ou interpolação; no salto, ela deve baixar muito mais rápido, como em Wuthering Waves. Não comentou câmera nem cabelo. Spec: `Docs/specs/D1-a3-kit-completo.md`.
- 24/12/2026: a animação "melhorou mas ainda tá longe dos jogos AAA". Entregou uma diretriz de animação de combate, gravada em `Docs/animation/diretriz-aaa.md` (texto completo). Consequência: qualidade antes de quantidade; os golpes da versão 8 esperam um piloto do combo leve refeito por essa diretriz.
- 24/12/2026: jogou a versão 7: melhorou. Quer o **machado em uma mão**, para ficar mais hack and slash e dinâmico, com golpes de mais amplitude. Vale já para o piloto do combo leve e para a guarda; os outros clipes são convertidos depois que o piloto for aprovado. Encostar a segunda mão no salto final é proposta nossa, a mostrar nas duas formas.
- 24/12/2026: **trocou o estilo gráfico desta demonstração** pelo do vídeo que pôs em `Docs/Refs/grafico` (pintura de anime, noite escura, chuva, neon, energia roxa luminosa). Do vídeo, pediu "apenas o estilo gráfico". O visual Verse fica guardado como variante. Spec: `Docs/specs/D2-b-estilo-anime.md`.
- 24/12/2026: jogou o teste do estilo novo: **gostou**. Quer agora efeitos de raios realistas, como no vídeo de referência. Libera a etapa 2 da `D2-b`. Não respondeu sobre rua ou terraço nem sobre o inimigo.

## Histórico
- 23/12/2026: plano, 13 agents e fluxo criados. Blender 5.3.1 e Python 3.13 instalados.

## Perguntas ao Renan, sem pressa
- Mirar 60 FPS na luta, se a resposta não couber em 50 ms a 30 FPS? Decidir com a medição da fatia A.
- Tem controle para testar a fatia B?

## Pendências para a spec do D2
- Roxo contra roxo: na medição por cor mediana, o casaco (`#41315a`) tem contraste de só 1,10 com os prédios (`#6c1e61`) e 1,58 com o piso. Resolver com valor do casaco, forro magenta, contraluz ou cor da arena, sem mudar o desenho.
- O concept tem detalhe demais para o shader Verse e para 260 a 430 px de altura: definir o que simplificar.
- Casaco comprido e cabelo longo pedem ossos próprios e movimento secundário.
- Confirmar a licença de uso comercial da ferramenta que gerou o concept.
