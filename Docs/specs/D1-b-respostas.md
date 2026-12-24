# D1-B Respostas: defesa que vira ataque (versão jogável 3)

**SUSPENSA em 24/12/2026, por decisão do Renan.** Nenhum agent trabalha nesta spec até ele liberar.
**Esboço.** Será detalhado e congelado depois da liberação e de ele jogar a versão 2. Contratos e decisões em `D1-visao.md`.

## Hipótese
Com quatro ataques reconhecíveis e duas recompensas (contra-ataque e aparo), o jogador passa a responder ao inimigo em vez de só bater.

## Resultado visível
O Renan enfrenta os 4 ataques, apara o `E_HEAVY` e faz esquiva perfeita com câmera lenta, usando o kit de ataque da versão 2 para punir.

## Escopo
- **Heroína:** `H_COUNTER`, `H_PARRY`, `H_HIT_LIGHT`, `H_HIT_HEAVY`. O pesado, a explosão e a energia já vêm da versão 2.
- **Inimigo:** `E_MOVE`, `E_FAST`, `E_COMBO`, `E_HEAVY`, `E_AREA`, `E_PARRIED`, armadura e o saco de cartas da fase 1.
- **Sistema:** esquiva perfeita, câmera lenta, aparo, aviso de ataque fora da tela.
- **Comandos:** os da versão 2, mais o controle.

## Critérios previstos
| Tema | Critério | Como se confere |
| --- | --- | --- |
| Critérios suspensos da fatia A | 4, 5, 9 e 13, nas partes que dependem do `E_FAST` | `D1-a-nucleo.md` |
| Janelas | As duas linhas do tempo contra `E_HEAVY` da ficha se repetem, com erro de até 5 ms | Teste EditMode |
| Trava contra repetição | Apertar sem parar não dá aparo nem esquiva perfeita | Teste EditMode |
| Saco de cartas | Em 1.000 sorteios: proporção 2, 2, 1 e 1, e nunca 3 iguais seguidos | Teste EditMode |
| Leitura | Os 4 sinais se distinguem em imagem parada e em tons de cinza, mesmo com os efeitos da versão 2 | Tira de quadros |
| Círculo do `E_AREA` | O raio desenhado é o raio real, com erro de até 5 cm | Captura e log |
| Diversão | Aparo e esquiva perfeita dão vontade de arriscar | **Só o Renan** |

## Donos e pontos de atenção
- Donos e ordem: os mesmos da fatia A. Primeiro os testes das janelas, depois a apresentação. O `EnemyBrain` já escrito está pausado, sem medição.
- **Clipes:** começar por poses de código. Se os 4 sinais não passarem, o animator testa a transferência de um clipe CC0 no Blender e só então traz os outros, já registrados em `Docs/LICENSES.md`.
- **Controle:** botões e gatilho pelo Input Manager antigo; o RT precisa de um eixo novo, criado por código no `LabSetup.cs`. Conferir com o controle físico do Renan. Sem controle, declarar não testado.
- **Confirmar com o Renan, jogando:** aparo pelo toque no brilho, sem encostar, e câmera lenta só no inimigo.

## Orçamento em ms
Os mesmos tetos da versão 2. Sinais e círculo dividem com os efeitos dela os 3 ms do `Docs/DESIGN.md`.

## Condição de parada
Depois de 4 ciclos, ou se um sinal só funcionar com texto ou cor: parar e rever o ataque na ficha.

## Fora
Fase 2, efeitos finais, som final e menu.
