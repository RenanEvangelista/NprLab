# D0 Combate: ficha da luta

**Dono:** combat-designer. **Entrega:** `Docs/combat/ficha.md`, arquivo único. **Unity:** não liberada.
Critérios congelados em 23/12/2026. "(inicial)" marca valor de projeto, ainda não testado; muda só no D1, jogando, com registro.

## Hipótese
Se cada ação tiver tempos, cancelamentos e recompensa definidos antes do código, o D1 pode ser programado sem inventar regra, e a luta será frenética por resposta e cancelamento, não por velocidade geral.

## Resultado visível para o jogador
No D1: o comando responde na hora, todo ataque inimigo é reconhecível e tem resposta, e a luta dura de 2 a 3 minutos. No D0 o resultado é só o documento.

## Ações (lista fechada, igual à de `D0-animacoes.md`)
Não renomeie, acrescente nem retire. Se faltar ação, registre em "Pendências" da ficha e no relatório.

| Heroína | O que é | Inimigo | O que é |
| --- | --- | --- | --- |
| `H_IDLE` | guarda | `E_IDLE` | guarda |
| `H_RUN` | correr | `E_MOVE` | aproximar e circular |
| `H_LIGHT_1` | combo leve, golpe 1 | `E_FAST` | ataque rápido |
| `H_LIGHT_2` | combo leve, golpe 2 | `E_COMBO` | sequência de 2 ou 3 golpes |
| `H_LIGHT_3` | combo leve, golpe 3 | `E_HEAVY` | pesado aparável, com brilho |
| `H_LIGHT_4` | combo leve, final | `E_AREA` | ataque em área |
| `H_HEAVY` | pesado: segurar e soltar | `E_PHASE2` | transição com 50% de vida |
| `H_LAUNCH` | lançador | `E_HIT` | reação a golpe |
| `H_AIR_1` | golpe aéreo 1 | `E_LAUNCHED` | subir, cair e levantar |
| `H_AIR_2` | golpe aéreo 2 | `E_PARRIED` | ataque interrompido por aparo |
| `H_SLAM` | descida com impacto | `E_BREAK` | postura vazia: entra, fica, sai |
| `H_DODGE` | esquiva (4 direções) | `E_DEATH` | derrota |
| `H_COUNTER` | contra-ataque da esquiva perfeita | | |
| `H_PARRY` | aparo bem-sucedido | | |
| `H_ULT` | explosão, ataque final | | |
| `H_HIT_LIGHT` | reação leve | | |
| `H_HIT_HEAVY` | derrubada e levantar | | |
| `H_DEATH` | derrota | | |

## Premissas desta spec (a confirmar com o Renan)
- O DEMO.md cita "habilidade" sem defini-la. Aqui significa `H_HEAVY`, `H_LAUNCH` ou `H_ULT`; não há ação extra.
- Só se vai ao ar por `H_LAUNCH`. Não há pulo livre.
- A fase 2 usa os mesmos 4 ataques, com outros valores e sequências. Não há quinto ataque nem clipe novo além de `E_PHASE2`.
- Piso útil atual: 12 × 4,8 m (`roofHalfSize` no `PlayMode.cs`). Alcances e avanços precisam caber nele.

## Estrutura da ficha
Tempos em ms inteiros, distâncias em m. Nada em quadros. Os nomes abaixo são os futuros campos de dados. `n/a` só com motivo.
1. **Heroína:** `id, golpe, comando, antecipacao_ms, ativo_ms, recuperacao_ms, contato_ms, alcance_m, avanco_m, dano, postura, energia, hitstop_ms, empurrao_m, invulneravel_ms`. Uma linha por golpe.
2. **Cancelamentos:** `id_origem, id_destino, a_partir_ms`, contado do início da origem.
3. **Inimigo:** campos da tabela 1 (sem `comando`), mais `fase, sinal_visual, sinal_sonoro, sinal_ate_ativo_ms, distancia_uso_m, espera_ms`. Uma linha por golpe e por fase.
4. **Respostas:** para cada ataque inimigo, como eu vejo, como eu respondo, o que eu ganho.
5. **Sistema:** `parametro, valor, unidade, regra`. Cobre vida, postura (perda, recuperação, duração da quebra), energia (ganho, custo, máximo), buffer, esquiva perfeita (duração e escala da câmera lenta), aparo, prioridade entre comandos simultâneos e ataque fora da tela.
6. **Seleção de ataques:** regra da fase 1 e da fase 2, sem aleatoriedade sem limite.
7. **Conta da luta** e **Pendências**.

## Critérios
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | Os 30 identificadores aparecem, com a grafia exata; nenhum campo vazio | Leitura |
| 2 | Buffer 150 ms, esquiva perfeita 200 ms, aparo 180 ms; hitstop de 40 a 60 no leve e 90 a 130 no pesado | Leitura |
| 3 | `H_LIGHT_1`: `contato_ms` ≤ 200 (inicial) | Tabela 1 |
| 4 | Cada `H_LIGHT` cancela em `H_DODGE` e em habilidade, no máximo a partir do `contato_ms` | Tabela 2 |
| 5 | Fora `H_ULT`, `H_HIT_HEAVY` e `H_DEATH`, nenhuma ação deixa a heroína mais de 400 ms (inicial) sem poder esquivar | Tabela 2 |
| 6 | `sinal_ate_ativo_ms` do primeiro golpe ≥ 400 na fase 1 e ≥ 350 na fase 2 (inicial) | Tabela 3 |
| 7 | Entre golpes de `E_COMBO` cabe uma nova esquiva: intervalo ≥ tempo até `H_DODGE` cancelar em `H_DODGE` | Conta escrita |
| 8 | Nenhum `ativo_ms` abaixo de 67, que são 2 quadros a 30 FPS | Tabelas 1 e 3 |
| 9 | Os 4 ataques têm sinais diferentes em forma ou pose, não só em cor; só `E_HEAVY` é aparável | Tabela 4 |
| 10 | Linha do tempo em ms de uma esquiva perfeita e de um aparo contra `E_HEAVY`: início e fim da janela, o que a dispara (comando ou contato), quais golpes aparam, o que para no hitstop e na câmera lenta | Leitura |
| 11 | `H_HEAVY` e `H_ULT` disputam a mesma energia: regra explícita, inclusive com energia insuficiente. O iniciante alcança `H_ULT` ao menos 1 vez por luta | Conta |
| 12 | Iniciante, sem aparo nem esquiva perfeita, vence em 120 a 180 s. Jogador bom vence antes, mas não abaixo de 90 s (inicial) | Conta com acertos por minuto e tempo defendendo declarados |
| 13 | A heroína com vida cheia sobrevive a pelo menos 5 erros (inicial) e nenhum ataque a derrota de uma vez | Conta |
| 14 | Todo alcance e avanço cabe no piso de 12 × 4,8 m, com nota para `E_AREA`: por onde se escapa | Leitura |

## Orçamento em ms
Não se aplica: a entrega é documento e nada roda. Os tempos da ficha são de jogo, não de desempenho.

## Limites conhecidos
- O alvo de 50 ms entre comando e reação visível não é garantido a 30 FPS (33,3 ms por quadro). A ficha repete o alvo e registra o risco; não o afrouxa. Quem mede é o D1.
- O `Slash` atual tem contato em 417 ms. Ele não cumpre o critério 3; a ficha não deve se adaptar a ele.

## Condição de parada
- Dois critérios se contradizem: pare, mostre a conta e devolva. Não mude o critério.
- Depois de 4 ciclos sem passar, registre o motivo e leve opções ao Renan.

## Fora
Código, arquivos em `Assets/`, clipes, câmera, som final, dificuldade selecionável, segundo inimigo, pulo livre, troca de personagem e aprovação da sensação, que é do Renan jogando.
