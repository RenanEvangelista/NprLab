# Andamento da demo

Só o coordenador (a conversa principal) altera este arquivo, ao fim de cada etapa. É por aqui que uma conversa nova retoma o trabalho.

**Marco atual:** D0 Conceito
**Esperando o Renan:** nada por enquanto; D0 em andamento

## Tarefas
| Tarefa | Agent | Ciclo | Situação |
| --- | --- | --- | --- |
| D0 specs | game-director | 1 | prontas em `Docs/specs/`, conferidas pelo coordenador |
| D0 ficha de combate | combat-designer | 1 | pronta em `Docs/combat/ficha.md`, tabelas conferidas por script; valores não testados em jogo |
| D0 três conceitos da heroína e do machado | character-artist | 1 | em andamento |
| D0 levantamento de animações | animator | 1 | pronto em `Docs/animation/clip-survey.md`; retarget não testado |

## Decisões do Renan
- 23/12/2026: demo com uma heroína original de machado, um inimigo, combate no estilo de Wuthering Waves.
- 23/12/2026: ferramentas externas liberadas quando os agents conseguirem operá-las. Sem gasto definido: Meshy fica parado até haver chave e teto.

## Histórico
- 23/12/2026: plano, 13 agents e fluxo criados. Blender 5.3.1 e Python 3.13 instalados.

## Pendências para a spec do D1
- Arma do inimigo: o levantamento supõe uma mão, mas a ficha descreve `E_HEAVY` com a arma erguida nas duas. Definir uma só.
- Falta ação para a heroína cair e aterrissar quando `H_AIR_2` não termina em `H_SLAM`.
- Piso de 12 × 4,8 m e giro limitado da câmera: resolver antes de circular o inimigo.
- Registrar em `Docs/LICENSES.md` os clipes gratuitos antes de importar.
