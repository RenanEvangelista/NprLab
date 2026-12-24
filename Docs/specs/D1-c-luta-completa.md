# D1-C Luta completa: do começo ao reinício

**Esboço.** Será detalhado e congelado depois que o Renan jogar a fatia B. Contratos e decisões em `D1-visao.md`.

## Hipótese
Com a rota aérea e uma segunda fase que muda o ritmo, a luta se sustenta por 2 a 3 minutos e dá vontade de tentar de novo.

## Resultado visível
O Renan joga uma luta inteira: lança o inimigo, bate no ar, vê a fase 2, vence ou perde e recomeça em menos de 3 segundos.

## Escopo
- **Heroína:** `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`, `H_SLAM`, queda sem `H_SLAM`, `H_DEATH`.
- **Inimigo:** `E_LAUNCHED`, `E_PHASE2`, `E_DEATH`, valores e pares de cartas da fase 2.
- **Sistema:** imunidade a novo lançamento, carga do núcleo na fase 2, vitória, derrota, reinício, registro da luta em arquivo.

## Critérios previstos
| Tema | Critério | Como se confere |
| --- | --- | --- |
| Rota aérea | Os 4 golpes acertam na sequência mais rápida, com a folga de 310 ms da ficha | Teste EditMode |
| Queda | Dura 300 ms, aceita esquiva e devolve o controle no chão, sem trava | Teste EditMode |
| Fase 2 | Ocorre uma vez, espera `E_BREAK`, `E_LAUNCHED` e `H_ULT`, e enche o núcleo | Teste EditMode |
| Duração | Perfil iniciante de 120 a 180 s; perfil bom a partir de 90 s | 100 lutas simuladas por perfil |
| Medidas reais | Acertos por minuto, erros, quebras e duração de 5 lutas do Renan, comparados com a seção 7 da ficha | Registro da luta |
| Reinício | Controle de volta em menos de 3 s, 20 vezes seguidas, sem resto da luta anterior | Log |
| Desempenho | p99 ≤ 33,33 ms no pior momento (explosão de perto), no protocolo completo | `metrics.json` |
| Marco | Todos os critérios de `D1-visao.md` | Relatório do qa-performance |
| Diversão | O Renan quer jogar outra sem ninguém pedir | **Só o Renan** |

## Donos e pontos de atenção
- Donos e ordem: os mesmos da fatia A. O combat-designer compara o medido com a ficha e muda um valor por vez.
- **Lutas simuladas** usam jogador automático, do qa-performance. Elas provam duração e ausência de travas, não diversão.
- **Câmera no ar:** manter os dois no quadro até 2 m de altura.
- **Confirmar com o Renan:** núcleo cheio de graça na entrada da fase 2.

## Orçamento em ms
Tetos da fatia A. O aceite é o p99 no executável, na tomada, após aquecimento, sem mais nada rodando, inclusive o Blender.

## Condição de parada
Depois de 4 ciclos, ou se a duração só couber na faixa mudando mais de 3 valores da ficha: parar e refazer a conta da luta.

## Fora
Arte e animações finais, menu, dificuldade selecionável, pulo livre, som final e arena nova.
