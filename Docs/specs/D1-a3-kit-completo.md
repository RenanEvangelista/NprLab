# D1-A3 Kit completo da arma e queda que bate

Pedido do Renan em 24/12/2026, depois de jogar a versão 6: gostou do avanço, dos golpes e dos efeitos; o combo ainda é um só, e simples. Quer básicos, pesados, skills e ultimate para variar os combos, golpes um pouco mais rápidos ou mais bem interpolados, e a descida do salto muito mais rápida, como em Wuthering Waves.
Substitui a `D1-a2-kit-ataque.md` onde as duas discordarem. Da D1-A2 seguem valendo contratos, altura, regras de efeito e critérios 5, 8 a 13 e 15.

## Hipótese
1. A queda do golpe 4 parece fraca porque ela fica uns 350 ms suspensa e desce em 92. Com suspensão curta e queda quase instantânea, o mesmo golpe passa a bater.
2. Ramificar no meio do combo dá mais variedade do que alongar o combo básico.

## Kit
| Ação | Comando | O que é |
| --- | --- | --- |
| `H_LIGHT_1` a `4` | clique esquerdo | combo atual, mais curto |
| `H_HEAVY` | clique direito; segurar carrega | pancada de cima, a mais pesada fora da ultimate |
| `H_CYCLONE` (novo) | clique direito durante os leves 1 a 3 | giros rasteiros com o machado estendido, 4 acertos; sai para o leve 4 ou para uma skill |
| `H_LAUNCH` | E (skill 1) | corte de baixo para cima; os dois sobem |
| `H_AIR_1`, `H_AIR_2` | clique esquerdo no ar | cortes no ar |
| `H_SLAM` | terceiro clique esquerdo no ar, ou direito no ar | mergulho e pancada |
| `H_COMET` (novo) | Q (skill 2) | arremessa o machado, que gira em volta do alvo, acerta na ida e na volta, e ela o apanha já em pose de golpe |
| `H_ULT` | R (ultimate) | explosão magenta, 7 acertos |
| `H_DODGE` | Espaço | igual |

Reiniciar passa de R para **F5**. F4 enche a energia. A lista de comandos aparece na tela.
- **Pesados são livres:** não gastam energia. Skills têm recarga curta; a ultimate pede 100 de energia. Todo golpe que acerta dá energia, e a primeira ultimate fica pronta em 15 a 25 s de luta normal.
- Pesado, skills e ultimate cancelam os leves a partir do contato. Depois de skill, o combo leve continua de onde parou.

## Alvos de tempo (iniciais; ms do início da ação)
O clipe pode mudar até 40 ms por motivo de peso; o animator informa e a ficha segue o clipe.
| Ação | Contatos | Próximo golpe | Duração |
| --- | --- | --- | --- |
| `H_LIGHT_1` | 170 | 340 | 390 |
| `H_LIGHT_2` | 110 | 275 | 320 |
| `H_LIGHT_3` | 160, 320 | 440 | 490 |
| `H_LIGHT_4` | 450, onda 500 | 680 | 900 |
| `H_HEAVY` (toque) | 320, 380, 440 | 600 | 850 |
| `H_CYCLONE` | 130, 260, 390, 540 | 660 | 850 |
| `H_LAUNCH` | 170, 230 | 280 no ar | 560 |
| `H_AIR_1` | 120, 180 | 240 | 420 |
| `H_AIR_2` | 120, 180, 240 | 280 | 460 |
| `H_SLAM` | 210, onda 260 | 430 | 650 |
| `H_COMET` | 220, 340, 560 | 660 | 850 |
| `H_ULT` | 7, último forte perto de 1400 | 1750 | 2100 |

**Queda do `H_LIGHT_4` e do `H_SLAM`:** suspensão de 100 a 150 ms; descida em até 50 ms (3 quadros a 60), sem começo lento; a lâmina chega antes do corpo; pose de impacto segurada por 100 ms ou mais.

## Entregas
- **Versão 7:** leves mais curtos, queda nova, pesado, lançador, aéreos e mergulho, com reação do alvo (sobe, cai, levanta, sente a pancada final).
- **Versão 8:** ciclone, cometa e ultimate.

## Donos e ordem
| Etapa | Agent | Entrega | Unity |
| --- | --- | --- | --- |
| 1, em paralelo | combat-designer | `ficha.md` e `fight.json` numa proposta fora de `Assets` | não |
| 1, em paralelo | gameplay-engineer | regras, comandos, energia e recargas, numa cópia | não |
| 1, em paralelo | animator | clipes da versão 7, depois os da 8 | não |
| 2 | camera-feel-designer, vfx-artist | resposta e efeito de cada ação nova | não |
| 3 | graphics-engineer | clipes na Unity, cena e executável | sim |
| 4 | qa-performance, visual-critic | testes, capturas e veredito | sim |
| 5 | Renan | joga cada versão | não |

## Critérios
1. Tempos de contato iguais aos da ficha, erro de até 5 ms (teste).
2. Descida de `H_LIGHT_4` e `H_SLAM` em até 50 ms, medida no quadril do clipe tocado no jogo.
3. Pelo menos cinco rotas saem inteiras em 20 de 20 tentativas, com comandos adiantados de 0 a 100 ms, a 30 e a 60 FPS (teste). Uma passa pelo ciclone, uma pelo cometa, uma pelo ar e uma termina na ultimate.
4. Nenhuma sequência aleatória de comandos trava um estado aéreo ou perde o machado (teste).
5. Entre dois golpes encadeados não há salto de pose visível; o corpo nunca fica imóvel na pose segurada.
6. Sem legenda, cada ação se distingue pela silhueta e pelo efeito.
7. A câmera aprovada continua: posição, distância e giro livre. Nada passa do movimento de fundo da versão 6 fora da ultimate.
8. **Renan, jogando:** o salto bate? Os combos têm variedade? O que ainda parece lento?

## Fora
Ataques, IA e defesa contra o inimigo, aparo, esquiva perfeita, contra-ataque, som, controle.

## Parada
Depois de 4 ciclos sem agradar numa ação, registrar o motivo e levar opções ao Renan.
