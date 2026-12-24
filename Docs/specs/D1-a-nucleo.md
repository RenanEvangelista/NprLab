# D1-A Núcleo: bater, esquivar e ler um ataque

Leia antes `D1-visao.md`: contratos, donos e decisões valem aqui. Critérios congelados em 24/12/2026.

## Emenda de 24/12/2026, por decisões do Renan
O texto original abaixo fica como registro; onde divergir, **vale esta emenda**.
- **Alvo parado:** o inimigo só usa `E_IDLE` e `E_HIT`. Não anda, não ataca e não morre: a vida enche de novo. `E_FAST`, IA e `H_HIT_LIGHT` estão suspensos e vão para a versão 3.
- **Memória de combo:** correr, esquivar ou parar guarda o próximo golpe leve por 700 ms.
- **Vários acertos por golpe:** `H_LIGHT_3` tem 2 e `H_LIGHT_4` tem 3. Só o primeiro tem hitstop e empurrão.

| Critério | Efeito da emenda |
| --- | --- |
| 1 | Vale. A linha de `H_LIGHT_1` a partir de parada, corrida e esquiva passa a dar o golpe guardado |
| 2 | Vale para o primeiro acerto. Os extras caem em 240 ms (`H_LIGHT_3`) e em 320 e 390 ms (`H_LIGHT_4`) |
| 3 | Vale como está. A memória maior no fim do combo entra só na versão 2 |
| 4 | Vale só a invulnerabilidade de 250 ms. A parte do `E_FAST` fica **suspensa** |
| 5 | **Suspenso** |
| 6, 7, 10, 11 e 12 | Valem como estão, com o alvo parado |
| 8 | Vale para o primeiro acerto; os extras não pedem pose nova |
| 9 | Vale para os 4 golpes. O sinal do `E_FAST` fica **suspenso** |
| 13 | Valem as duas primeiras perguntas. A do ataque vindo fica **suspensa** |
| 14 (novo) | Memória de combo segue a ficha: golpe guardado certo depois de correr, esquivar e parar; aos 700 ms, volta ao golpe 1. Teste EditMode |
| 15 (novo) | Combo inteiro no primeiro instante permitido: 7 acertos e 56 de dano em 1520 ms, com erro de até 10 ms. Teste EditMode |

## Hipótese
Se o combo leve responde na hora e a esquiva corta tudo, a luta já é gostosa com um só ataque inimigo.

## Resultado visível
O Renan abre `Builds\Fight\NprLabLuta.exe`, corre no telhado, encadeia 4 golpes, vê o inimigo reagir, reconhece o `E_FAST` e esquiva dele.

## Escopo
- **Heroína:** `H_IDLE`, `H_RUN`, `H_LIGHT_1` a `H_LIGHT_4`, `H_DODGE` (4 direções), `H_HIT_LIGHT`.
- **Inimigo:** `E_IDLE`, `E_MOVE`, `E_FAST` da fase 1, `E_HIT`, com a regra de armadura da ficha.
- **Sistema:** vida, buffer, cancelamentos, prioridade, hitstop, limites do piso. Vida em 0 mostra "Venceu" ou "Perdeu"; R reinicia.
- **Tela:** duas barras de vida e a lista de botões. F1 mostra ação, `ActionMs`, distância e janelas abertas.
- **Comandos:** WASD, mouse gira a câmera, clique esquerdo ataca, Espaço esquiva, R reinicia, Esc solta o cursor.

## Tarefas
No máximo 3 agents ao mesmo tempo, **contando o character-artist** do refino. Uma Unity por vez.

| Ordem | Agent | Entrega | Unity |
| --- | --- | --- | --- |
| 1 | combat-designer | `fight.json` completo e as lacunas da ficha listadas abaixo | não |
| 1 | gameplay-engineer | Contratos em C#, só os tipos | não |
| 2 | gameplay-engineer | `FightSim`, `FightDirector`, comandos, HUD | não |
| 2 | enemy-engineer | `EnemyBrain` com aproximação, `E_FAST` e espera | não |
| 3 | animator | `FighterAnimator`, remapeamento do `Slash`, poses e sinal do `E_FAST` | não |
| 3 | camera-feel-designer | `FightCamera` com os dois lutadores no quadro | não |
| 4 | graphics-engineer | Cena, inimigo com cor própria, machado provisório e executável no `LabSetup.cs` | sim |
| 5 | gameplay-engineer | Integração: compila, roda e corrige o que é dele | sim |
| 6 | qa-performance | Testes, `FightRunner`, capturas e medição | sim |

O que a tarefa 5 achar em área alheia volta ao dono pelo coordenador.

**Lacunas da ficha, para o combat-designer preencher na seção 5 antes do JSON** (valores iniciais sugeridos):
- Arco frontal que cada golpe atinge: 120° nela, 100° nele. `E_AREA` é 360°.
- Até quando o inimigo gira para mirar: para 200 ms antes do ativo.
- Acerto vale do `contato_ms` ao fim do ativo.
- Piso: `piso_z` = 6 e centro em z = 1,5. Revisar o texto de `E_AREA`, que fala em 4,8 m.

## Instruções por área
- **Animação dos leves:** a ação já começa na pose de arma recuada (cerca de 250 ms do `Slash`) e chega a 417 ms do clipe no `contato_ms`. Os 4 golpes diferem por inclinação e giro do corpo: diagonal, diagonal oposta, horizontal e, no quarto, de cima para baixo. A transição entre clipes não pode apagar a pose de contato.
- **Sinal do `E_FAST`:** corpo de lado, arma no quadril e um traço reto desenhado, do início do sinal até o ativo. Bipe curto opcional.
- **Reação e esquiva:** `H_HIT_LIGHT` e `E_HIT` dobram o tronco para trás. `H_DODGE` usa `Run` inclinado para a direção.
- **Câmera:** mira o ponto médio, com mais peso na heroína; distância de 3,4 a 6,5 m conforme a separação; giro de 145° a 245°; olho sempre com z ≤ 9,4 m. Hitstop não para a câmera. Tremor mínimo e desligável por tecla.
- **Gráficos:** reutilizar `VerseHero` e o cenário. Todo material novo escreve o alfa por `PageOut`. O pontilhado dos dois personagens usa a mesma âncora na tela: aceito na caixa cinza, resolver no D2.
- **Desenho:** a cor do inimigo se distingue da dela em 1 segundo, mesmo com o quadro reduzido à metade.

## Critérios
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | Todo cancelamento das ações desta fatia abre no `a_partir_ms`, com erro de até 5 ms; par fora da tabela não cancela | Teste EditMode |
| 2 | Contato de `H_LIGHT_1` a `4` em 130, 140, 170 e 250 ms, sem contar hitstop | Teste EditMode |
| 3 | Buffer guarda o último comando por 150 ms, parado no hitstop. Esquiva e ataque no mesmo passo: sai a esquiva | Teste EditMode |
| 4 | Esquiva invulnerável por 250 ms; `E_FAST` não acerta nesse tempo e acerta depois | Teste EditMode |
| 5 | Leve não interrompe `E_FAST` entre o sinal e o fim do ativo; na recuperação causa `E_HIT` sem encurtá-la | Teste EditMode |
| 6 | Mesma semente e mesmos comandos, a 30 e a 60 FPS, dão a mesma sequência de eventos | Teste EditMode |
| 7 | Comando à primeira pose nova: p50 e p95 em 200 comandos, em instantes variados do quadro, a 30 e a 60 FPS. Alvo p95 ≤ 50 ms | `FightRunner` |
| 8 | Em cada golpe, a pose de contato e o arco aparecem até 1 quadro depois do acerto | Tira de quadros |
| 9 | Os 4 golpes e o sinal do `E_FAST` se reconhecem em imagem parada, sem texto | Tira, 1280×720 |
| 10 | Os dois lutadores ficam inteiros no quadro em ≥ 95% do tempo do roteiro, até 4 m de separação; a borda do piso e o vazio nunca aparecem | `FightRunner` e captura |
| 11 | Medição rápida de 60 s, com os dois: p99 ≤ 33,33 ms; 0 byte alocado por quadro na luta | `metrics.json` |
| 12 | `run_lab.ps1 -Quick` continua passando, e as imagens Verse não mudam à vista em relação às de antes | Comparação |
| 13 | O Renan joga 5 minutos e responde: responde na hora? dá vontade de continuar o combo? dá para ver o ataque vindo? | **Só o Renan** |

**Sobre o critério 7:** mede da chegada do comando ao programa até o fim do quadro que mostra a pose. Não inclui teclado nem tela. A 30 FPS o pior caso teórico é 66,7 ms: é provável que falhe ali. Se falhar, registrar e levar ao Renan a escolha de mirar 60 FPS na luta.

## Orçamento em ms
Simulação e IA até 1 ms de CPU; dois personagens até 4,5 ms de GPU; HUD até 0,5 ms. Medição rápida é indicativa; o aceite é no fim da fatia C.

## Condição de parada
- Se o `Slash` remapeado não ficar legível depois de 2 ciclos, o animator testa **um** clipe CC0 do levantamento antes de insistir.
- Depois de 4 ciclos, registrar o motivo e levar opções ao Renan.

## Fora
Aparo, esquiva perfeita, câmera lenta, energia, pesado, explosão, aéreo, fase 2, controle, menu, som final e clipes externos (salvo a condição de parada).
