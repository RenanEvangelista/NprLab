# D1-B Respostas: defesa que vira ataque

**Esboço.** Será detalhado e congelado depois que o Renan jogar a fatia A. Contratos e decisões em `D1-visao.md`.

## Hipótese
Com quatro ataques reconhecíveis e três recompensas (contra-ataque, aparo e quebra), o jogador passa a responder ao inimigo em vez de só bater.

## Resultado visível
O Renan enfrenta os 4 ataques, apara o `E_HEAVY`, faz esquiva perfeita com câmera lenta, quebra a postura e solta a explosão.

## Escopo
- **Heroína:** `H_HEAVY`, `H_COUNTER`, `H_PARRY`, `H_ULT`, `H_HIT_HEAVY`.
- **Inimigo:** `E_COMBO`, `E_HEAVY`, `E_AREA`, `E_PARRIED`, `E_BREAK`, com o saco de cartas da fase 1.
- **Sistema:** postura, energia, esquiva perfeita, câmera lenta, aparo, aviso de ataque fora da tela.
- **Tela:** barras de postura e energia. **Comandos:** botões da ficha no teclado, no mouse e no controle.

## Critérios previstos
| Tema | Critério | Como se confere |
| --- | --- | --- |
| Janelas | As duas linhas do tempo contra `E_HEAVY` da ficha se repetem, com erro de até 5 ms | Teste EditMode |
| Trava contra repetição | Apertar sem parar não dá aparo nem esquiva perfeita | Teste EditMode |
| Energia e postura | Custos, ganhos, recusas e quebra seguem a seção 5 | Teste EditMode |
| Saco de cartas | Em 1.000 sorteios: proporção 2, 2, 1 e 1, e nunca 3 iguais seguidos | Teste EditMode |
| Leitura | Os 4 sinais se distinguem em imagem parada e em tons de cinza | Tira de quadros |
| Círculo do `E_AREA` | O raio desenhado é o raio real, com erro de até 5 cm | Captura e log |
| Diversão | Aparo e esquiva perfeita dão vontade de arriscar | **Só o Renan** |

## Donos e pontos de atenção
- Donos e ordem: os mesmos da fatia A. Primeiro os testes das janelas, depois a apresentação.
- **Clipes:** começar por poses de código. Se os 4 sinais não passarem, o animator testa a transferência de um clipe CC0 no Blender e só então traz os outros, já registrados em `Docs/LICENSES.md`.
- **Controle:** botões e gatilho pelo Input Manager antigo; o RT precisa de um eixo novo, criado por código no `LabSetup.cs`. Conferir com o controle físico do Renan. Sem controle, declarar não testado.
- **Confirmar com o Renan, jogando:** aparo pelo toque no brilho, sem encostar, e câmera lenta só no inimigo.

## Orçamento em ms
Os mesmos tetos da fatia A. Sinais e círculo contam nos 3 ms de efeitos do `Docs/DESIGN.md`.

## Condição de parada
Depois de 4 ciclos, ou se um sinal só funcionar com texto ou cor: parar e rever o ataque na ficha.

## Fora
Aéreo, fase 2, efeitos finais, som final e menu.
