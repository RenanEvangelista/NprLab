---
name: demo
description: Conduz o desenvolvimento da demo jogável do NprLab com os agents especialistas do projeto. Use quando o Renan digitar /demo ou pedir para avançar um marco (D0 a D5) ou uma tarefa da demo.
---

# Fluxo da demo

Você, na conversa principal, é quem coordena. Os agents não falam entre si: tudo passa por você e por arquivos.
Leia `Docs/DEMO.md` e `Docs/STATUS.md` primeiro. Só você altera o `STATUS.md`: atualize ao iniciar e ao fechar cada tarefa, com o número do ciclo e o que espera do Renan.
Confira o resultado de cada agent antes de aceitar: abra as imagens e os arquivos, não confie só no relatório. Argumentos: `$ARGUMENTS` (um marco, como `D1`, uma tarefa, ou vazio para continuar do ponto atual).

## Ciclo de uma tarefa
1. **Especificar.** `game-director` escreve `Docs/specs/<marco>-<tarefa>.md`: hipótese, critérios, orçamento em ms, donos e condição de parada. Os critérios congelam aqui.
2. **Implementar.** Chame só os especialistas donos dos arquivos envolvidos.
3. **Integrar.** `gameplay-engineer` liga as partes no jogo; `graphics-engineer` faz a parte que passa pelo `LabSetup.cs`.
4. **Porta técnica e de desempenho.** `qa-performance` compila, testa, captura e mede. É o único que decide se os números passaram.
5. **Porta visual.** `visual-critic` recebe **apenas** imagens, critérios visuais e referência. Não passe código, notas do autor nem desempenho. Salve o veredito em `Docs/specs/<tarefa>-critic.md`.
6. **Porta de combate**, quando a tarefa muda a luta: `combat-designer` compara os tempos medidos com a ficha. Quem aprova a sensação é o Renan, jogando.
7. **Fechar.** Precisa de todas as portas. Nenhuma passa por cima da outra. Faça um commit local por tarefa aprovada. Envio ao GitHub só quando o Renan pedir.

Depois de 4 ciclos sem passar, pare, registre o motivo na spec e leve opções ao Renan.

## Paralelismo
- Em paralelo: pesquisa, fichas, scripts de asset, código em pastas de donos diferentes.
- Em série: tudo que abre a Unity. Escreva "Unity liberada" na tarefa de **um** agent por vez e só passe adiante quando ele terminar.
- No máximo 3 agents ao mesmo tempo. Cada um custa contexto: não chame especialista sem tarefa para ele.
- Durante medição de desempenho, nada mais roda.

## O que mandar a cada agent
Marco e spec, objetivo em uma frase, arquivos que pode alterar, critério de pronto e se a Unity está liberada. Ele não vê esta conversa.

## Quem entra em cada marco
| Marco | Agents |
| --- | --- |
| D0 | game-director, combat-designer, character-artist, animator (só levantamento de clipes) |
| D1 | gameplay-engineer, enemy-engineer, camera-feel-designer, animator, qa-performance |
| D2 | character-artist, graphics-engineer, qa-performance, visual-critic |
| D3 | animator, gameplay-engineer, enemy-engineer, visual-critic |
| D4 | environment-lighting-artist, vfx-artist, camera-feel-designer, audio-designer, graphics-engineer, visual-critic |
| D5 | qa-performance, gameplay-engineer, visual-critic |

## Pare e pergunte ao Renan
Escolha da heroína e da origem da malha, aprovação de cada marco, instalação, compra, mudança de escopo e critério que não dá para cumprir.
Ao parar, mostre imagem ou executável, não só texto. Responda em português do Brasil.
