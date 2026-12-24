# D0 Animações: levantamento de clipes

**Dono:** animator. **Entrega:** `Docs/animation/clip-survey.md`, pasta liberada por esta spec. **Unity:** não liberada.
Critérios congelados em 23/12/2026.

## Hipótese
Biblioteca CC0 cobre locomoção e reações. Os golpes de machado são adaptação ou criação própria. O levantamento diz quantos clipes caem em cada caso e, portanto, o tamanho real do D3.

## Resultado visível para o jogador
Nenhum no D0. O Renan vê uma tabela que responde: o que já existe de graça, o que precisa ser feito e o que custaria dinheiro.

## Ações (lista fechada, igual à de `D0-combate.md`)
Não renomeie, acrescente nem retire. Se faltar ação, registre em "Pendências" e no relatório. A ficha de combate está sendo escrita ao mesmo tempo: não espere por ela.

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

## O que entregar em `clip-survey.md`
1. **Resumo**, até 10 linhas: contagem de serve, adapta e cria; os 3 maiores riscos; resposta direta a "há golpe de machado de duas mãos em fonte CC0 gratuita?".
2. **Tabela**, ao menos uma linha por ação: `id, clipe candidato (nome exato na fonte), fonte, edição (gratuita ou paga), licença, veredito, motivo em uma linha, confiança`.
   - **Serve:** só retarget. **Adapta:** diga o que muda (mãos no cabo, antecipação, peso, corte). **Cria:** diga por que nenhum candidato basta.
   - **Confiança:** `visto` (abriu o arquivo ou a prévia em movimento), `lista` (só leu o nome) ou `não confirmado`.
   - Quando medir duração e contato de um clipe, anote em ms. Comparar com a ficha é tarefa do D1.
3. **Fontes:** link oficial, data da consulta, licença, preço, formato e tipo de esqueleto.
4. **Prioridade para o D1:** quais IDs precisam de clipe provisório primeiro e o que os clipes atuais (`Idle`, `Walk`, `Run`, `Slash`) já cobrem. O `Slash` tem contato em 417 ms, lento para o combo leve.
5. **Pendências.**

## Onde procurar, nesta ordem
1. Clipes que já estão no projeto.
2. Quaternius Universal Animation Library 1 e 2. **Atenção:** a edição gratuita (Standard) traz só parte dos clipes; o conjunto completo (Source) é pago, embora a licença seja CC0. Separe as duas em toda linha.
3. Outras fontes CC0 com licença conferida na página de origem.
4. Opções que dependem do Renan: Mixamo (não entra no repositório), texto para movimento do Meshy (sem chave nem teto) e Cascadeur (versão gratuita sem uso comercial). Só citar, com custo e licença; nenhuma pode ser o único plano de uma ação.

## Critérios
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | Os 30 identificadores aparecem, com a grafia exata e um veredito cada | Leitura |
| 2 | Nenhuma linha "serve" com confiança `lista` ou `não confirmado` | Leitura |
| 3 | Todo candidato externo tem link oficial, licença e edição gratuita ou paga | Leitura |
| 4 | Toda ação tem caminho sem gasto; opção paga aparece à parte | Leitura |
| 5 | Os 11 golpes da heroína (`H_LIGHT_1` a `4`, `H_HEAVY`, `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`, `H_SLAM`, `H_COUNTER`, `H_ULT`) dizem se o candidato é de uma ou duas mãos | Leitura |
| 6 | Os totais do resumo batem com a tabela | Contagem |
| 7 | O D3 é estimado em número de clipes a criar e a adaptar, sem prometer dias | Leitura |

## Regras
- Pode baixar arquivo gratuito que não peça conta nem pagamento, para inspecionar com o Blender 5.3.1 já instalado. Guarde **fora** do repositório, na pasta temporária da sessão.
- Nada de terceiros entra no projeto no D0, então `Docs/LICENSES.md` não muda nesta tarefa. Licenças ficam na seção Fontes.
- Não criar conta, comprar nem instalar. Se a página bloquear o download, marque `lista` ou `não confirmado` e siga.

## Orçamento em ms
Não se aplica: a entrega é documento e nada roda.

## Condição de parada
- Se nenhuma fonte gratuita tiver golpe de machado de duas mãos, registre e siga com "cria". É resultado válido, não falha.
- Uma ação sem candidato depois de consultar as fontes 1 a 3 vira "cria". Não continue procurando.
- Depois de 4 ciclos sem passar, registre o motivo e leve opções ao Renan.

## Fora
Produzir, editar ou retargetar clipes, scripts de animação, arquivos em `Assets/`, movimento de cabelo e tecido, tempos de combate (são da ficha) e animação de câmera.
