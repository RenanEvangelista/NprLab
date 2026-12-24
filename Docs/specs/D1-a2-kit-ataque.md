# D1-A2 Kit de ataque: versão jogável 2

Leia antes `D1-visao.md`. Números de combate: `Docs/combat/ficha.md`, seções 1, 2, 4b, 5 e 7.1. Critérios congelados em 24/12/2026; "(inicial)" muda só jogando, com registro.

## Hipótese
Com o kit inteiro encadeando sem espera, vários acertos por golpe e **um** impacto forte por vez, bater num alvo parado já é frenético no ritmo de Wuthering Waves, mesmo com o herói provisório.

## Resultado visível
O Renan abre `Builds\Fight\NprLabLuta.exe`, junta energia, solta o pesado, lança o alvo, bate no ar, desce com impacto e fecha com a explosão. Cada golpe se distingue pela forma do efeito.

## Escopo
- **Heroína:** `H_HEAVY`, `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`, `H_SLAM`, `H_ULT`, queda sem `H_SLAM` e esquiva no ar.
- **Alvo parado:** `E_IDLE`, `E_HIT`, `E_LAUNCHED` (sobe, suspenso, cai, levanta) e imunidade a novo lançamento. Não anda, não ataca, não morre; a vida enche de novo.
- **Sistema:** energia (ganho, custo, recusa) e altura dos dois.
- **Apresentação:** poses provisórias, primeira leva de efeitos e câmera por acerto, conforme a 4b.
- **Tela:** barra de energia com marca em 30 e em 100, e a lista de botões.

| Ação | Teclado e mouse |
| --- | --- |
| Ataque: leves no chão; `H_AIR_1`, `H_AIR_2` e `H_SLAM` no ar | Clique esquerdo |
| Pesado: segurar e soltar; no ar, `H_SLAM` sem custo | Clique direito |
| Lançador | E |
| Explosão, com 100 de energia | Q |
| Esquiva, também no ar | Espaço |
| Reiniciar; soltar o cursor | R; Esc |
| Ajuda ao teste: painel; câmera de impacto; efeitos; encher energia | F1; F2; F3; F4 |

## Contratos em C# que mudam
Só o `gameplay-engineer` altera `Runtime/Combat/Contracts/`. Os outros não esperam: usam estes nomes.
- `FighterView`: entra `bool Charging`, verdadeiro com o Pesado segurado e o relógio parado em `heavy_carga_min`. `Airborne`, `Falling` e `Energy`, que já existem, passam a valer. A altura é `Position.y`.
- `CombatEvent`: entra `int Energy`, a energia da heroína depois do evento.
- `HitLanded` sai uma vez **por linha** da tabela 1. A chave de efeito, pose e câmera é `Action` + `Hit`.
- `CommandRefused` sai com a ação recusada por falta de energia.
- Queda: `Action` = `H_IDLE`, `Falling` = verdadeiro e `ActionMs` de 0 a `queda_duracao`. `E_LAUNCHED`: `ActionMs` percorre as quatro etapas; `H_SLAM` que acerta pula para o início de `launched_levanta`.
- `FightSim`: entra `FillEnergy()`, só para treino e testes. Nenhum evento novo.
- **Efeitos:** `Runtime/Vfx/FightVfx` implementa `IFightPresenter`, entra na lista depois dos animadores e tem `bool Visible` (F3). Nunca altera a simulação.
- **Cenário escuro na explosão:** valor global `_VerseDim`, de 0 a 1, escrito pelo `FightVfx` e lido pelos shaders de cidade e céu. Com 0, a imagem é igual à de hoje.

## Decisões
- **Hitstop 0 nos acertos extras dos leves: mantido.** Um acerto carrega o peso; parar em todos quebraria a cadência, e a referência também concentra a parada. O `DEMO.md` passa a pedir 40 a 60 ms só no acerto principal.
- **Clique perdido no `H_LIGHT_4`: ampliar a memória do comando só ali.** Quem clica logo após o impacto e espera ficaria sem resposta. O combat-designer cria `buffer_light_4` = 270 ms (inicial), só para Ataque: cobre do contato (250) até abrir o próximo (520). O resto continua em 150.
- **Raios em sequência não são clarões.** Os acertos 2 a 5 da explosão saem a cada 140 ms; por segurança de quem é fotossensível, são riscos finos, sem acender a tela.

## Donos e ordem
Até 3 agents ao mesmo tempo, contando o refino. Uma Unity por vez. O que o Renan apontar na versão 1 entra antes da etapa 3.

| Etapa | Agent | Entrega | Unity |
| --- | --- | --- | --- |
| 1, em paralelo | combat-designer | Ficha e `fight.json`: `buffer_light_4` e as lacunas abaixo | não |
| 1, em paralelo | gameplay-engineer | Contratos acima, só os tipos | não |
| 2, em paralelo | gameplay-engineer | `Runtime/Combat/`, `Runtime/Player/`, `Runtime/UI/`: regras, altura, energia, botões, barra | não |
| 2, em paralelo | animator | `Runtime/Animation/`: poses das 6 ações, queda, `E_LAUNCHED` | não |
| 2, em paralelo | vfx-artist | `Runtime/Vfx/`, `Shaders/Vfx/`, `SwordSmear.cs`: efeitos da 4b | não |
| 2, na vaga que abrir | camera-feel-designer | `Runtime/Camera/`, `Runtime/Feel/`: resposta por `Action` + `Hit`, quadro com até 2 m de altura | não |
| 3 | graphics-engineer | `FightSetup.cs`, `_VerseDim` nos shaders, cena e executável | sim |
| 4 | gameplay-engineer | Integração; defeito alheio volta ao dono | sim |
| 5 | qa-performance | `Tests/`, `FightRunner.cs`, `FightCapture.cs`: roteiro, tiras, medição | sim |
| 6 | visual-critic | Veredito, só com imagens e os critérios visuais | não |
| 7 | Renan | Joga | não |

**Lacunas da ficha para a etapa 1** (sugestões iniciais): diferença de altura máxima para um golpe acertar (1,0 m); curva de subida dela (junto com o alvo, até 2,0 m); altura mantida nos aéreos; descida do `H_SLAM` terminando no contato; tempo para a esquiva no ar tocar o chão. `H_ULT` só começa no chão.

## Poses e efeitos: regras
- Poses por código sobre `Idle`, `Run` e `Slash`, em 12 por segundo, com troca imediata. O contato mostra a pose de contato; acerto extra não pede pose nova. O alvo no ar gira pouco e nunca some do quadro.
- Efeito é forma desenhada de borda dura, em poucas cores chapadas: núcleo quase branco, borda magenta e traço escuro, para não sumir na cidade. Formas e intensidades são as da 4b.
- O efeito nasce no quadro do acerto e segue em 12 por segundo. Intensidade 1 dura até 120 ms. Intensidade 3 ou mais apaga os restos do anterior.
- A eletricidade do machado mostra a energia em três estados: menos de 30, de 30 a 99 e 100.
- Objetos criados antes da luta e reutilizados. Todo material novo respeita o deslocamento das chapas: transparente preserva o alfa, como o `VerseSmear`; opaco escreve por `PageOut`.

## Critérios técnicos
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | Contatos, cancelamentos, energia, recusas e etapas do lançamento seguem a ficha, com erro de até 5 ms | Teste EditMode |
| 2 | Rotas no primeiro instante permitido: Martelo 2250 ms, 10 acertos, 126 de dano; Subida 2470, 13 e 106; Tempestade 4320, 20 e 366. Tempo com erro de até 10 ms, o resto exato | Teste EditMode |
| 3 | As três rotas saem inteiras em 20 de 20 tentativas, com comandos adiantados de 0 a 100 ms, a 30 e a 60 FPS | Teste EditMode |
| 4 | Clique em qualquer instante de 250 a 520 ms do `H_LIGHT_4` vira `H_LIGHT_1` | Teste EditMode |
| 5 | Nenhum estado aéreo trava: 1.000 sequências aleatórias de comandos terminam com os dois no chão em até 3 s | Teste EditMode |
| 6 | Comando à primeira pose nova: p95 ≤ 50 ms, medido a 30 e a 60 FPS. Se falhar, registrar, não afrouxar | `FightRunner` |
| 7 | Pose de contato, efeito e câmera aparecem até 1 quadro depois do acerto | Tira e log |
| 8 | Executável, 1280×720, na tomada, após aquecimento: p99 ≤ 33,33 ms num roteiro de 60 s, 3 vezes, com as três rotas e a explosão de perto | `metrics.json` |
| 9 | Efeitos custam até 3,0 ms de GPU no p95: mesmo roteiro com F3 ligado e desligado | `metrics.json` |
| 10 | Área dos efeitos, somando camadas: até 0,6 tela; até 1,2 na explosão, acertos 6 e 7. Nenhum ponto com mais de 4 camadas | Contagem no modo de captura |
| 11 | Até 12 desenhos e 8 mil triângulos de efeito ao mesmo tempo; 0 byte alocado por quadro; nenhum passe novo de tela cheia | Contadores e código |
| 12 | Até 3 clarões em qualquer segundo. Clarão = luminância relativa sobe 0,10 ou mais e volta, em mais de 2,5% da tela (inicial) | Script nas capturas |
| 13 | No quadro de cada acerto, o efeito cobre até 25% dela, até 40% do alvo e nada do rosto dela (inicial) | Mesma captura com e sem efeitos |
| 14 | Os dois inteiros no quadro em ≥ 95% do roteiro, inclusive a 2 m de altura | `FightRunner` |
| 15 | `run_lab.ps1 -Quick` passa e as imagens Verse do laboratório não mudam à vista | Comparação |

## Critérios visuais (visual-critic)
Recebe, em 1280×720, tiras de três quadros por ação (antes, acerto, depois) e a sequência da Tempestade, com `Docs/approved_frame.png`. Avisar: corpo, roupa e poses são provisórios e não entram na nota.
- **V1.** Nota mínima 3 em acentos gráficos, cor e luz, movimento e legibilidade, da rubrica do `Docs/DESIGN.md`.
- **V2.** Sem legenda, separa as 6 ações pela forma do efeito.
- **V3.** Ordena por força e chega à ordem da 4b: explosão (6); pesado e descida; lançador e `H_LIGHT_4`; `H_LIGHT_1`.
- **V4.** Os efeitos parecem desenho impresso, do mesmo mundo do arco aprovado, e não partículas genéricas.

## Critério do Renan, jogando
É frenético? O pesado e a explosão têm impacto? Dá para entender o que acontece? Dá vontade de repetir as rotas?

## Orçamento em ms
Efeitos: 3,0 ms de GPU. Dois personagens: 4,5 ms de GPU. Barras: 0,5 ms. Simulação: 1 ms de CPU. São tetos do `Docs/DESIGN.md` e da visão, ainda não medidos aqui.

## Condição de parada
- Passou do teto de custo ou de cobertura: cortar na ordem raios extras, restos, segunda camada. Nunca o impacto principal nem o critério.
- Legibilidade é eliminatória: se V1 falhar nela duas vezes, reduzir os efeitos pela metade antes de outra ideia.
- Se as poses não distinguirem os aéreos em 2 ciclos, o animator testa **um** clipe CC0 do levantamento, registrado em `Docs/LICENSES.md`.
- Depois de 4 ciclos, registrar o motivo e levar opções ao Renan.

## Fora
Ataques, IA e movimento do inimigo, aparo, esquiva perfeita, contra-ataque, câmera lenta, fase 2, vitória e derrota, modelo e animações finais, som final, controle, física de tecido e efeitos finais do D4.
