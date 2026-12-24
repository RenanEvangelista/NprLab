# D1-C Luta completa: do começo ao reinício (versão jogável 4)

**SUSPENSA em 24/12/2026, por decisão do Renan.** Nenhum agent trabalha nesta spec até ele liberar.
**Esboço.** Será detalhado e congelado depois que ele jogar a versão 3. Contratos e decisões em `D1-visao.md`.

## Hipótese
Com um inimigo que ataca e uma segunda fase que muda o ritmo, a luta se sustenta por 2 a 3 minutos e dá vontade de tentar de novo.

## Resultado visível
O Renan joga uma luta inteira: usa o kit de ataque, vê a fase 2, vence ou perde e recomeça em menos de 3 segundos.

## Escopo
- **Heroína:** `H_DEATH`. A rota aérea já vem da versão 2.
- **Inimigo:** `E_PHASE2`, `E_DEATH`, valores e pares de cartas da fase 2.
- **Sistema:** carga do núcleo na fase 2, vitória, derrota, reinício, registro da luta em arquivo.

## Critérios previstos
| Tema | Critério | Como se confere |
| --- | --- | --- |
| Fase 2 | Ocorre uma vez, espera `E_LAUNCHED` e `H_ULT`, e enche o núcleo | Teste EditMode |
| Duração | Perfil iniciante de 120 a 180 s; perfil bom a partir de 90 s | 100 lutas simuladas por perfil |
| Medidas reais | Acertos por minuto, erros e duração de 5 lutas do Renan, comparados com a seção 7 da ficha | Registro da luta |
| Reinício | Controle de volta em menos de 3 s, 20 vezes seguidas, sem resto da luta anterior | Log |
| Desempenho | p99 ≤ 33,33 ms no pior momento (explosão de perto), no protocolo completo | `metrics.json` |
| Marco | Todos os critérios de `D1-visao.md` | Relatório do qa-performance |
| Diversão | O Renan quer jogar outra sem ninguém pedir | **Só o Renan** |

## Donos e pontos de atenção
- Donos e ordem: os mesmos da fatia A. O combat-designer compara o medido com a ficha e muda um valor por vez.
- **Duração e vida do inimigo precisam de conta nova antes de congelar:** a ficha registra que os valores antigos não valem mais, e o teto atual contra alvo parado é de 42 s.
- **Lutas simuladas** usam jogador automático, do qa-performance. Elas provam duração e ausência de travas, não diversão.
- **Confirmar com o Renan:** núcleo cheio de graça na entrada da fase 2.

## Orçamento em ms
Tetos da versão 2. O aceite é o p99 no executável, na tomada, após aquecimento, sem mais nada rodando, inclusive o Blender.

## Condição de parada
Depois de 4 ciclos, ou se a duração só couber na faixa mudando mais de 3 valores da ficha: parar e refazer a conta da luta.

## Fora
Arte e animações finais, menu, dificuldade selecionável, pulo livre, som final e arena nova.
