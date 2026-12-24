# Ficha de combate da demo (D0)

Dono: combat-designer. Spec: `Docs/specs/D0-combate.md`.
**Todos os valores são (iniciais): saíram de projeto e de conta, nenhum foi testado no jogo.** Mudam no D1, jogando, um por vez e com registro.

## 0. Como ler
- Tempos em ms inteiros. Distâncias em m, com ponto decimal, medidas de centro a centro dos corpos. Dano, postura e energia são pontos inteiros.
- Cada linha das tabelas 1 e 3 é um golpe. `antecipacao_ms + ativo_ms + recuperacao_ms` é a duração da linha.
- **`contato_ms` conta do início da própria linha**, e fica entre `antecipacao_ms` e `antecipacao_ms + ativo_ms`. Numa ação de vários golpes, a linha seguinte começa quando a anterior termina. A tabela 3b traz os tempos contados do início da ação.
- Na tabela 2, `a_partir_ms` conta do início da **ação** de origem.
- Ação sem golpe: `antecipacao_ms` 0, `ativo_ms` n/a e `recuperacao_ms` igual à duração total.
- `energia`: positivo é ganho por acerto, negativo é custo. `postura`: quanto tira da postura do alvo.
- `avanco_m` é o deslocamento da própria ação; `empurrao_m`, o do alvo. O avanço para a `parada_distancia` do adversário, menos em `H_DODGE`, que o atravessa.
- `invulneravel_ms` conta do início da linha.
- O hitstop para o relógio dos dois lutadores e não está somado nas durações.
- Todo `n/a` tem motivo na nota logo abaixo da tabela.

## Formato de fight.json
Arquivo: `Assets/NprLab/Data/Combat/fight.json`, UTF-8 sem BOM. A raiz é um objeto com quatro listas. Cada linha da tabela vira um objeto, na mesma ordem e com os mesmos nomes de campo.

| lista | tabela | linhas | campos `string` | campos `int` | campos `float` |
| --- | --- | --- | --- | --- | --- |
| `heroina` | 1 | 20 | id, comando | golpe, antecipacao_ms, ativo_ms, recuperacao_ms, contato_ms, dano, postura, energia, hitstop_ms, invulneravel_ms | alcance_m, avanco_m, empurrao_m |
| `cancelamentos` | 2 | 110 | id_origem, id_destino | a_partir_ms | nenhum |
| `inimigo` | 3 | 19 | id, sinal_visual, sinal_sonoro | golpe, fase, sinal_ate_ativo_ms, antecipacao_ms, ativo_ms, recuperacao_ms, contato_ms, dano, postura, energia, hitstop_ms, invulneravel_ms, espera_ms | alcance_m, avanco_m, empurrao_m, distancia_uso_m |
| `sistema` | 5 | 53 | parametro, unidade, regra | nenhum | valor |

- `n/a` vira `-1` nos campos numéricos e `"-1"` nos de texto. Não há null nem campo ausente.
- `heroina.energia` nunca é `n/a`: ali, negativo é sempre custo. Em `inimigo`, `energia` -1 quer dizer "não usa".
- Ação de vários golpes ocupa várias linhas com o mesmo `id`: a chave é `id` + `golpe` em `heroina` e `id` + `golpe` + `fase` em `inimigo`.
- `inimigo.fase`: 1 ou 2 é a linha daquela fase; 0 vale em qualquer fase.
- `H_DEATH` aparece em `cancelamentos` com destino `"-1"` e `a_partir_ms` -1: não cancela em nada. Não converter esse destino em ação.
- Só as tabelas 1, 2, 3 e 5 vão para o arquivo. Mudou a ficha, muda o JSON na mesma tarefa.

## 1. Heroína

| id | golpe | comando | antecipacao_ms | ativo_ms | recuperacao_ms | contato_ms | alcance_m | avanco_m | dano | postura | energia | hitstop_ms | empurrao_m | invulneravel_ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| H_IDLE | n/a | nenhum | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a | 0 | n/a | n/a | 0 |
| H_RUN | n/a | direcional | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a | 0 |
| H_LIGHT_1 | 1 | Ataque (toque) | 110 | 80 | 210 | 130 | 2.2 | 0.6 | 10 | 1 | 1 | 40 | 0.2 | 0 |
| H_LIGHT_2 | 1 | Ataque (toque) | 120 | 80 | 220 | 140 | 2.2 | 0.6 | 11 | 1 | 1 | 40 | 0.2 | 0 |
| H_LIGHT_3 | 1 | Ataque (toque) | 150 | 90 | 240 | 170 | 2.4 | 0.7 | 13 | 2 | 2 | 50 | 0.3 | 0 |
| H_LIGHT_4 | 1 | Ataque (toque) | 220 | 100 | 380 | 250 | 2.6 | 0.9 | 22 | 4 | 4 | 60 | 0.8 | 0 |
| H_HEAVY | 1 | Pesado (segurar e soltar) | 420 | 100 | 480 | 450 | 2.8 | 1.0 | 40 | 30 | -30 | 110 | 1.0 | 0 |
| H_LAUNCH | 1 | Lançador (toque) | 160 | 100 | 340 | 190 | 2.2 | 0.5 | 14 | 4 | 3 | 60 | 0 | 0 |
| H_AIR_1 | 1 | Ataque (toque) no ar | 120 | 80 | 250 | 140 | 2.2 | 0.3 | 10 | 3 | 2 | 50 | 0 | 0 |
| H_AIR_2 | 1 | Ataque (toque) no ar | 130 | 80 | 280 | 150 | 2.2 | 0.3 | 12 | 3 | 2 | 50 | 0 | 0 |
| H_SLAM | 1 | Ataque após H_AIR_2, ou Pesado no ar | 200 | 100 | 400 | 240 | 2.5 | 0.5 | 24 | 10 | 4 | 100 | 1.0 | 240 |
| H_DODGE | n/a | Esquiva + direcional | 0 | n/a | 400 | n/a | n/a | 2.6 | n/a | n/a | 0 | n/a | n/a | 250 |
| H_COUNTER | 1 | Ataque após esquiva perfeita | 100 | 100 | 350 | 130 | 2.4 | 3.0 | 20 | 15 | 8 | 100 | 0.5 | 230 |
| H_PARRY | 1 | Ataque (toque) na janela do brilho | 0 | n/a | 400 | n/a | 4.1 | 0.5 | 10 | 50 | 12 | 120 | 0.5 | 400 |
| H_ULT | 1 | Explosão (toque) | 500 | 100 | 100 | 520 | 4.0 | 0 | 25 | 10 | -100 | 90 | 0 | 700 |
| H_ULT | 2 | automático | 150 | 100 | 100 | 170 | 4.0 | 0 | 25 | 10 | 0 | 90 | 0 | 350 |
| H_ULT | 3 | automático | 350 | 150 | 600 | 380 | 4.0 | 0.8 | 80 | 20 | 0 | 130 | 1.5 | 1100 |
| H_HIT_LIGHT | n/a | nenhum (sofre golpe) | 0 | n/a | 350 | n/a | n/a | 0 | n/a | n/a | 0 | n/a | n/a | 200 |
| H_HIT_HEAVY | n/a | nenhum (sofre golpe) | 0 | n/a | 1000 | n/a | n/a | 0 | n/a | n/a | 0 | n/a | n/a | 1000 |
| H_DEATH | n/a | nenhum (vida em 0) | 0 | n/a | 1200 | n/a | n/a | 0 | n/a | n/a | 0 | n/a | n/a | 1200 |

**Motivos dos n/a**

| id | campos | motivo |
| --- | --- | --- |
| H_IDLE, H_RUN | golpe, tempos, alcance, dano, postura, hitstop, empurrão | estado contínuo, sem golpe nem duração fixa |
| H_RUN | avanco_m | depende do tempo correndo; a velocidade está na tabela 5 |
| H_DODGE | golpe, ativo, contato, alcance, dano, postura, hitstop, empurrão | não atinge ninguém; a recompensa vem por H_COUNTER |
| H_PARRY | ativo, contato | não procura contato: o comando dado na janela já é o acerto, em 0 ms |
| H_HIT_LIGHT, H_HIT_HEAVY, H_DEATH | golpe, ativo, contato, alcance, dano, postura, hitstop, empurrão | reação: hitstop, dano e empurrão são os do golpe recebido (tabela 3) |

**Notas**
- **Botões (inicial):** Ataque = clique esquerdo / X. Pesado = clique direito / Y. Lançador = E / RB. Esquiva = Espaço / B. Explosão = Q / RT. Ataque e Pesado são botões separados de propósito: se dividissem o botão, o toque teria de esperar para saber se virou "segurar".
- **Classe do hitstop:** leve (40 a 60) para `H_LIGHT_1` a `4`, `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`; pesado (90 a 130) para `H_HEAVY`, `H_SLAM`, `H_COUNTER`, `H_PARRY`, `H_ULT`.
- **H_HEAVY:** apertar entra na pose de carga na hora. A carga mínima é `heavy_carga_min`, e o resto da antecipação da tabela é o golpe descendo. Soltar antes golpeia ao completar a carga mínima. Segurar além disso para o relógio da ação nesse ponto por até `heavy_segura_max`; depois o golpe sai sozinho. Segurar mais não aumenta o dano: serve para escolher o momento.
- **H_LAUNCH:** se o inimigo sobe, a heroína sobe junto a partir do contato. Se erra, ou se ele está com armadura ou imune, ela fica no chão.
- **No ar:** sem novo comando até o fim da ação, ela cai em `queda_duracao` e pode esquivar durante a queda. A esquiva no ar termina no chão.
- **H_ULT:** invulnerável do início ao fim dos 2150 ms.
- **Peso:** vem de hitstop, pose e recuperação cancelável. Nenhum comando espera de propósito.

## 2. Cancelamentos

| id_origem | id_destino | a_partir_ms |
| --- | --- | --- |
| H_IDLE | H_RUN | 0 |
| H_IDLE | H_LIGHT_1 | 0 |
| H_IDLE | H_HEAVY | 0 |
| H_IDLE | H_LAUNCH | 0 |
| H_IDLE | H_DODGE | 0 |
| H_IDLE | H_COUNTER | 0 |
| H_IDLE | H_PARRY | 0 |
| H_IDLE | H_ULT | 0 |
| H_RUN | H_IDLE | 0 |
| H_RUN | H_LIGHT_1 | 0 |
| H_RUN | H_HEAVY | 0 |
| H_RUN | H_LAUNCH | 0 |
| H_RUN | H_DODGE | 0 |
| H_RUN | H_COUNTER | 0 |
| H_RUN | H_PARRY | 0 |
| H_RUN | H_ULT | 0 |
| H_LIGHT_1 | H_DODGE | 0 |
| H_LIGHT_1 | H_PARRY | 0 |
| H_LIGHT_1 | H_HEAVY | 130 |
| H_LIGHT_1 | H_LAUNCH | 130 |
| H_LIGHT_1 | H_ULT | 130 |
| H_LIGHT_1 | H_LIGHT_2 | 240 |
| H_LIGHT_1 | H_RUN | 300 |
| H_LIGHT_2 | H_DODGE | 0 |
| H_LIGHT_2 | H_PARRY | 0 |
| H_LIGHT_2 | H_HEAVY | 140 |
| H_LIGHT_2 | H_LAUNCH | 140 |
| H_LIGHT_2 | H_ULT | 140 |
| H_LIGHT_2 | H_LIGHT_3 | 260 |
| H_LIGHT_2 | H_RUN | 320 |
| H_LIGHT_3 | H_DODGE | 0 |
| H_LIGHT_3 | H_PARRY | 0 |
| H_LIGHT_3 | H_HEAVY | 170 |
| H_LIGHT_3 | H_LAUNCH | 170 |
| H_LIGHT_3 | H_ULT | 170 |
| H_LIGHT_3 | H_LIGHT_4 | 310 |
| H_LIGHT_3 | H_RUN | 380 |
| H_LIGHT_4 | H_DODGE | 0 |
| H_LIGHT_4 | H_PARRY | 0 |
| H_LIGHT_4 | H_HEAVY | 250 |
| H_LIGHT_4 | H_LAUNCH | 250 |
| H_LIGHT_4 | H_ULT | 250 |
| H_LIGHT_4 | H_LIGHT_1 | 520 |
| H_LIGHT_4 | H_RUN | 560 |
| H_HEAVY | H_DODGE | 0 |
| H_HEAVY | H_PARRY | 0 |
| H_HEAVY | H_LAUNCH | 450 |
| H_HEAVY | H_ULT | 450 |
| H_HEAVY | H_LIGHT_1 | 750 |
| H_HEAVY | H_HEAVY | 750 |
| H_HEAVY | H_RUN | 800 |
| H_LAUNCH | H_DODGE | 0 |
| H_LAUNCH | H_PARRY | 0 |
| H_LAUNCH | H_HEAVY | 190 |
| H_LAUNCH | H_ULT | 190 |
| H_LAUNCH | H_AIR_1 | 300 |
| H_LAUNCH | H_SLAM | 300 |
| H_LAUNCH | H_LIGHT_1 | 450 |
| H_LAUNCH | H_RUN | 480 |
| H_AIR_1 | H_DODGE | 0 |
| H_AIR_1 | H_AIR_2 | 260 |
| H_AIR_1 | H_SLAM | 260 |
| H_AIR_2 | H_DODGE | 0 |
| H_AIR_2 | H_SLAM | 280 |
| H_SLAM | H_DODGE | 240 |
| H_SLAM | H_PARRY | 240 |
| H_SLAM | H_HEAVY | 240 |
| H_SLAM | H_LAUNCH | 240 |
| H_SLAM | H_ULT | 240 |
| H_SLAM | H_LIGHT_1 | 500 |
| H_SLAM | H_RUN | 560 |
| H_DODGE | H_COUNTER | 100 |
| H_DODGE | H_PARRY | 200 |
| H_DODGE | H_LIGHT_1 | 200 |
| H_DODGE | H_HEAVY | 200 |
| H_DODGE | H_LAUNCH | 200 |
| H_DODGE | H_ULT | 200 |
| H_DODGE | H_DODGE | 300 |
| H_DODGE | H_RUN | 300 |
| H_COUNTER | H_DODGE | 0 |
| H_COUNTER | H_PARRY | 130 |
| H_COUNTER | H_HEAVY | 130 |
| H_COUNTER | H_LAUNCH | 130 |
| H_COUNTER | H_ULT | 130 |
| H_COUNTER | H_LIGHT_3 | 300 |
| H_COUNTER | H_RUN | 400 |
| H_PARRY | H_DODGE | 0 |
| H_PARRY | H_HEAVY | 100 |
| H_PARRY | H_LAUNCH | 100 |
| H_PARRY | H_ULT | 100 |
| H_PARRY | H_LIGHT_3 | 150 |
| H_PARRY | H_RUN | 250 |
| H_ULT | H_DODGE | 1700 |
| H_ULT | H_PARRY | 1700 |
| H_ULT | H_LIGHT_1 | 1800 |
| H_ULT | H_LAUNCH | 1800 |
| H_ULT | H_RUN | 1900 |
| H_HIT_LIGHT | H_DODGE | 250 |
| H_HIT_LIGHT | H_PARRY | 250 |
| H_HIT_LIGHT | H_ULT | 250 |
| H_HIT_LIGHT | H_LIGHT_1 | 300 |
| H_HIT_LIGHT | H_HEAVY | 300 |
| H_HIT_LIGHT | H_LAUNCH | 300 |
| H_HIT_LIGHT | H_RUN | 300 |
| H_HIT_HEAVY | H_DODGE | 700 |
| H_HIT_HEAVY | H_PARRY | 700 |
| H_HIT_HEAVY | H_ULT | 850 |
| H_HIT_HEAVY | H_LIGHT_1 | 850 |
| H_HIT_HEAVY | H_RUN | 850 |
| H_DEATH | n/a | n/a |

**Nota do n/a:** `H_DEATH` não cancela em nada; só o comando de reinício a encerra.

**Condições**
- Par que não está na tabela não cancela. Toda ação que chega ao fim volta para `H_IDLE` ou `H_RUN`, ou cai se estiver no ar.
- `H_PARRY` e `H_COUNTER` só existem dentro das janelas da seção 5. Fora delas, Ataque segue a sequência normal.
- `H_LAUNCH` que levantou o inimigo só cancela em `H_DODGE`, `H_AIR_1` e `H_SLAM`. Sem levantar, valem as outras linhas, menos `H_AIR_1` e `H_SLAM`.
- Cancelar antes do contato perde o golpe. Cancelar `H_HEAVY` antes de soltar (`heavy_carga_min`) não gasta energia.
- `H_COUNTER` e `H_PARRY` continuam em `H_LIGHT_3`, para o acerto defensivo entrar no meio do combo.

**Maior tempo sem poder esquivar (critério 5)**

| id | sem_esquiva_ms | com_hitstop_ms |
| --- | --- | --- |
| H_IDLE, H_RUN, H_LIGHT_1 a H_LIGHT_4, H_HEAVY, H_LAUNCH, H_AIR_1, H_AIR_2, H_COUNTER | 0 | 0 |
| H_PARRY | 0 | 0 |
| H_SLAM | 240 | 240 |
| H_HIT_LIGHT | 250 | 300 |
| H_DODGE | 300 | 300 |

A esquiva interrompe o hitstop dos golpes da própria heroína, por isso ele não soma. Ao sofrer golpe, o hitstop é cumprido: 50 + 250 = 300. O pior caso é 300 ms, abaixo de 400.

## 3. Inimigo

| id | golpe | fase | sinal_visual | sinal_sonoro | sinal_ate_ativo_ms | antecipacao_ms | ativo_ms | recuperacao_ms | contato_ms | alcance_m | avanco_m | dano | postura | energia | hitstop_ms | empurrao_m | invulneravel_ms | distancia_uso_m | espera_ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| E_IDLE | n/a | 0 | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_MOVE | n/a | 0 | n/a | passos | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_FAST | 1 | 1 | corpo de lado, arma recuada no quadril; um traço reto | chiado curto e agudo | 450 | 450 | 80 | 500 | 470 | 2.0 | 1.2 | 22 | n/a | n/a | 50 | 0.4 | 0 | 3.0 | 900 |
| E_FAST | 1 | 2 | corpo de lado, arma recuada no quadril; um traço reto | chiado curto e agudo | 380 | 380 | 80 | 420 | 400 | 2.0 | 1.2 | 25 | n/a | n/a | 50 | 0.4 | 0 | 3.0 | 600 |
| E_COMBO | 1 | 1 | braços abertos, peito à mostra; dois traços paralelos | duas batidas secas | 500 | 500 | 80 | 120 | 520 | 2.0 | 0.8 | 14 | n/a | n/a | 50 | 0.3 | 0 | 2.6 | n/a |
| E_COMBO | 2 | 1 | arma cruza para o outro lado; resta um traço | uma batida seca | 330 | 330 | 90 | 600 | 355 | 2.0 | 0.8 | 16 | n/a | n/a | 50 | 0.6 | 0 | n/a | 1100 |
| E_COMBO | 1 | 2 | braços abertos, peito à mostra; três traços paralelos | três batidas secas | 420 | 420 | 80 | 100 | 440 | 2.0 | 0.8 | 10 | n/a | n/a | 50 | 0.3 | 0 | 2.6 | n/a |
| E_COMBO | 2 | 2 | arma cruza para o outro lado; restam dois traços | uma batida seca | 260 | 260 | 80 | 100 | 280 | 2.0 | 0.8 | 10 | n/a | n/a | 50 | 0.3 | 0 | n/a | n/a |
| E_COMBO | 3 | 2 | giro com a arma aberta; resta um traço | batida mais grave | 320 | 320 | 90 | 650 | 345 | 2.0 | 0.8 | 16 | n/a | n/a | 50 | 0.6 | 0 | n/a | 800 |
| E_HEAVY | 1 | 1 | arma erguida acima da cabeça com as duas mãos; anel fecha sobre a ponta e estoura em estrela na janela | zumbido que sobe e sino na janela | 900 | 900 | 100 | 900 | 930 | 2.6 | 1.5 | 36 | n/a | n/a | 110 | 1.5 | 0 | 3.8 | 1300 |
| E_HEAVY | 1 | 2 | arma erguida acima da cabeça com as duas mãos; anel fecha sobre a ponta e estoura em estrela na janela | zumbido que sobe e sino na janela | 750 | 750 | 100 | 800 | 780 | 2.6 | 1.5 | 38 | n/a | n/a | 110 | 1.5 | 0 | 3.8 | 900 |
| E_AREA | 1 | 1 | agachado, arma apontada para o chão; círculo desenhado no piso cresce até o raio real | ronco grave contínuo | 1000 | 1000 | 150 | 900 | 1030 | 2.2 | 0 | 30 | n/a | n/a | 100 | 1.5 | 0 | 2.0 | 1300 |
| E_AREA | 1 | 2 | agachado, arma apontada para o chão; círculo desenhado no piso cresce até o raio real | ronco grave contínuo | 850 | 850 | 150 | 750 | 880 | 2.4 | 0 | 34 | n/a | n/a | 100 | 1.5 | 0 | 2.2 | 900 |
| E_PHASE2 | n/a | 0 | pose ereta, onda desenhada que afasta a heroína | grito e queda da música | n/a | 0 | n/a | 1800 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | 1.5 | 1800 | n/a | n/a |
| E_HIT | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 300 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_LAUNCHED | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 2000 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_PARRIED | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 1200 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_BREAK | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 3500 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_DEATH | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 1500 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | n/a | 1500 | n/a | n/a |

**Motivos dos n/a**

| id | campos | motivo |
| --- | --- | --- |
| todos | postura | a heroína não tem barra de postura |
| todos | energia | o inimigo não usa energia |
| E_IDLE, E_MOVE | golpe, tempos, alcance, dano, hitstop, empurrão | estado contínuo, sem golpe |
| E_MOVE | avanco_m | depende do tempo; a velocidade está na tabela 5 |
| E_IDLE, E_MOVE | sinais ausentes | não ameaçam |
| E_COMBO | espera_ms fora do último golpe | a espera só começa no fim da ação |
| E_COMBO | distancia_uso_m fora do primeiro golpe | a distância só é avaliada ao iniciar a ação |
| E_PHASE2 | golpe, sinal_ate_ativo, ativo, contato, alcance, dano, hitstop | transição sem dano; empurra a heroína se ela estiver a menos de fase2_empurra_raio |
| E_HIT, E_LAUNCHED, E_PARRIED, E_BREAK, E_DEATH | sinais, golpe, ativo, contato, alcance, dano, hitstop, empurrão | reação: os valores vêm do golpe da heroína (tabela 1) |
| todos os que não atacam | distancia_uso_m, espera_ms | só ataques são escolhidos por distância e têm espera |

**Notas**
- **fase:** 1 ou 2 é a linha daquela fase; 0 vale em qualquer fase. `E_PHASE2` usa 0 porque é a passagem de uma para a outra.
- **Arma:** espada longa, de uma mão. A segunda mão entra no cabo **só** em `E_HEAVY`; por isso a pose de duas mãos já identifica o ataque aparável.
- **E_LAUNCHED:** etapas `launched_sobe`, `launched_suspenso`, `launched_cai` e `launched_levanta`. `H_SLAM` que acerta o derruba na hora e pula para `launched_levanta`. Altura: `launched_altura`.
  Pela rota mais rápida, `H_SLAM` acerta 110 + 260 + 280 + 240 = 890 ms depois de ele subir. A suspensão vai até 1200, então sobram 310 ms de folga.
- **E_BREAK:** etapas `break_entra`, `break_fica` e `break_sai`.
- **Reação da heroína:** `E_FAST` e `E_COMBO` causam `H_HIT_LIGHT`; `E_HEAVY` e `E_AREA` causam `H_HIT_HEAVY`.

### 3b. Linha do tempo das ações com vários golpes (contada do início da ação)

| id | golpe | fase | inicio_linha_ms | inicio_ativo_ms | contato_na_acao_ms | fim_ativo_ms | fim_linha_ms |
| --- | --- | --- | --- | --- | --- | --- | --- |
| E_COMBO | 1 | 1 | 0 | 500 | 520 | 580 | 700 |
| E_COMBO | 2 | 1 | 700 | 1030 | 1055 | 1120 | 1720 |
| E_COMBO | 1 | 2 | 0 | 420 | 440 | 500 | 600 |
| E_COMBO | 2 | 2 | 600 | 860 | 880 | 940 | 1040 |
| E_COMBO | 3 | 2 | 1040 | 1360 | 1385 | 1450 | 2100 |
| H_ULT | 1 | n/a | 0 | 500 | 520 | 600 | 700 |
| H_ULT | 2 | n/a | 700 | 850 | 870 | 950 | 1050 |
| H_ULT | 3 | n/a | 1050 | 1400 | 1430 | 1550 | 2150 |

`fase` é n/a em `H_ULT` porque só o inimigo tem fases.

**Conta do critério 7.** `H_DODGE` cancela em `H_DODGE` a partir de 300 ms. O intervalo usado é o mais apertado: do fim do ativo de um golpe ao início do ativo do seguinte.

| fase | entre_golpes | conta | intervalo_ms | minimo_ms | folga_ms |
| --- | --- | --- | --- | --- | --- |
| 1 | 1 e 2 | 1030 - 580 | 450 | 300 | 150 |
| 2 | 1 e 2 | 860 - 500 | 360 | 300 | 60 |
| 2 | 2 e 3 | 1360 - 940 | 420 | 300 | 120 |

Quem leva o primeiro golpe também pode esquivar do segundo: o hitstop para os dois, e `H_HIT_LIGHT` libera a esquiva em 250 ms, menos que o menor intervalo.

## 4. Respostas

| id | como_eu_vejo | como_eu_respondo | o_que_eu_ganho | aparavel |
| --- | --- | --- | --- | --- |
| E_FAST | corpo de lado, arma no quadril, um traço reto; chiado agudo | esquivar para o lado ou para trás. Bom: esquiva perfeita | 500 ms (fase 1) ou 420 ms (fase 2) de recuperação para bater. Perfeita: H_COUNTER, com 20 de dano, 15 de postura e 8 de energia | não |
| E_COMBO | braços abertos; o número de traços é o número de golpes | uma esquiva por golpe, no ritmo das batidas; ou sair do alcance. Bom: esquiva perfeita em qualquer golpe | 600 ou 650 ms de recuperação após o último golpe. Perfeita: H_COUNTER interrompe o resto da sequência | não |
| E_HEAVY | arma acima da cabeça, anel que fecha e estrela na ponta; zumbido e sino | esquivar para o lado. Bom: Ataque quando a estrela estoura (aparo) ou esquiva perfeita | 900 ou 800 ms de recuperação. Aparo: 10 de dano, 50 de postura, 12 de energia e o inimigo parado por 1200 ms | sim |
| E_AREA | agachado, arma no chão, círculo no piso que mostra o raio real; ronco grave | sair do círculo correndo ou esquivar para fora. Bom: esquiva perfeita | 900 ou 750 ms de recuperação. Perfeita: H_COUNTER, com 20 de dano, 15 de postura e 8 de energia | não |

Os sinais diferem em pose (de lado, aberto, erguido, agachado) e em forma desenhada (um traço, vários traços, anel com estrela, círculo no piso). Funcionam sem cor e sem som. A estrela é exclusiva de `E_HEAVY`.

## 5. Sistema

| parametro | valor | unidade | regra |
| --- | --- | --- | --- |
| vida_heroina | 400 | pontos | não recupera durante a luta; em 0, H_DEATH |
| vida_inimigo | 2100 | pontos | em 0, E_DEATH |
| limiar_fase2 | 1050 | pontos | ao chegar aqui, E_PHASE2, uma vez por luta. Se ele estiver em E_BREAK ou E_LAUNCHED, ou durante H_ULT, a transição espera o fim; o dano continua valendo |
| postura_inimigo_max | 180 | pontos | começa cheia; em 0, E_BREAK. Volta a 180 ao fim de E_BREAK e em E_PHASE2 |
| postura_recupera_espera | 3000 | ms | tempo sem perder postura até começar a recuperar |
| postura_recupera_taxa | 2 | pontos/s | até o máximo; não recupera em E_PARRIED nem em E_LAUNCHED |
| quebra_duracao | 3500 | ms | E_BREAK: o inimigo não age e não perde postura |
| quebra_dano_pct | 120 | % | dano recebido durante E_BREAK; arredonda para baixo |
| energia_max | 100 | pontos | começa em 0; o excesso se perde; não diminui com o tempo |
| energia_ganho | n/a | pontos | coluna energia da tabela 1, uma vez por golpe que acerta |
| energia_custo_heavy | 30 | pontos | cobrada ao soltar (a partir de heavy_carga_min), acertando ou não |
| energia_custo_ult | 100 | pontos | exige o núcleo cheio; cobrada no início de H_ULT |
| energia_fase2 | 100 | pontos | E_PHASE2 enche o núcleo até 100, não importa quanto havia |
| buffer | 150 | ms | guarda um comando, o mais recente; executa assim que o cancelamento abrir. O prazo para durante o hitstop |
| esquiva_perfeita_janela | 200 | ms | os 200 ms antes do início do ativo de cada golpe inimigo, no relógio do inimigo |
| esquiva_perfeita_repeticao | 350 | ms | não vale se houve outro comando de esquiva há menos disso; apertar sem parar não dá prêmio |
| camera_lenta_duracao | 700 | ms | tempo real; acaba antes se H_COUNTER acertar |
| camera_lenta_escala | 25 | % | velocidade do inimigo e dos efeitos dele; heroína, comandos, câmera e interface seguem em 100 |
| contra_ataque_janela | 700 | ms | tempo real após a esquiva perfeita em que Ataque vira H_COUNTER |
| aparo_janela | 180 | ms | os 180 ms antes do início do ativo de E_HEAVY |
| aparo_repeticao | 250 | ms | não vale se houve outro toque de Ataque nesse tempo antes de a janela abrir |
| lancamento_imunidade | 8000 | ms | depois de E_LAUNCHED, o inimigo recebe o dano de H_LAUNCH mas não sobe |
| velocidade_heroina | 4.4 | m/s | H_RUN; é o runSpeed atual do PlayMode.cs. Não há caminhada |
| velocidade_inimigo | 2.5 | m/s | E_MOVE |
| arco_heroina | 120 | graus | arco frontal total de todo golpe da heroína, metade para cada lado; H_PARRY não confere arco, porque o comando já é o acerto |
| arco_inimigo | 100 | graus | arco frontal total de E_FAST, E_COMBO e E_HEAVY, metade para cada lado |
| arco_e_area | 360 | graus | E_AREA acerta em volta toda |
| inimigo_giro_trava | 200 | ms | em cada golpe, o inimigo gira para a heroína até faltar isso para o início do ativo; depois a direção trava até o fim da linha |
| acerto_validade | n/a | ms | o golpe pode acertar do contato_ms ao fim do ativo (antecipacao_ms + ativo_ms), uma vez por linha |
| piso_x | 12 | m | área jogável de x = -6 a 6; nenhum avanço ou empurrão passa da borda; a sobra se perde |
| piso_z | 6 | m | área jogável de z = -1.5 a 4.5; mesma regra da borda |
| piso_centro_z | 1.5 | m | centro da área jogável em z; em x o centro é 0 |
| resposta_visivel_alvo | 50 | ms | alvo do comando à reação visível; ver Pendências |
| reinicio_max | 3000 | ms | do comando de reiniciar até ter controle de novo; o comando é aceito durante H_DEATH e E_DEATH |
| parada_distancia | 1.2 | m | o avanço de qualquer ação para a esta distância do adversário, menos em H_DODGE |
| circulo_min | 2.5 | m | menor distância ao circular a heroína durante a espera |
| circulo_max | 3.5 | m | maior distância ao circular a heroína durante a espera |
| aproximacao_max | 2500 | ms | tempo máximo de E_MOVE até a distancia_uso_m; depois troca de carta |
| inimigo_giro_vel | 240 | graus/s | velocidade máxima de giro do inimigo, no relógio dele; não gira depois de inimigo_giro_trava |
| heavy_carga_min | 300 | ms | carga mínima de H_HEAVY; soltar antes golpeia ao completar este tempo |
| heavy_segura_max | 600 | ms | tempo extra que a carga pode ser segurada, com o relógio da ação parado em heavy_carga_min; depois o golpe sai sozinho |
| queda_duracao | 300 | ms | queda da heroína sem H_SLAM; permite esquiva |
| launched_sobe | 300 | ms | primeira etapa de E_LAUNCHED |
| launched_suspenso | 900 | ms | segunda etapa de E_LAUNCHED |
| launched_cai | 300 | ms | terceira etapa de E_LAUNCHED |
| launched_levanta | 500 | ms | última etapa de E_LAUNCHED; H_SLAM que acerta pula direto para ela |
| launched_altura | 2.0 | m | altura de E_LAUNCHED na etapa suspensa |
| break_entra | 400 | ms | primeira etapa de E_BREAK |
| break_fica | 2600 | ms | segunda etapa de E_BREAK |
| break_sai | 500 | ms | última etapa de E_BREAK |
| fase2_empurra_raio | 2.4 | m | E_PHASE2 empurra a heroína se ela estiver a menos disso |
| fora_tela_espera | 2500 | ms | tempo tentando entrar no quadro até poder atacar de fora, só com E_FAST ou E_HEAVY |
| fase2_par_espera | 300 | ms | espera entre os dois ataques de um par da fase 2, no lugar da espera_ms do primeiro |

`energia_ganho` é n/a porque depende do golpe; `acerto_validade`, porque sai dos tempos de cada linha.

As etapas somam a duração da ação: `launched_*` = 2000 ms (`E_LAUNCHED`) e `break_*` = 3500 ms (`E_BREAK` e `quebra_duracao`). Mudou uma, muda a soma.

**Conta de `inimigo_giro_vel` (inicial).** Quem corre em volta a 4.4 m/s pede 4.4 / distância, em radianos por segundo:
- a 3.0 m (`distancia_uso_m` de `E_FAST`): 84 graus/s; a 2.0 m: 126; a 1.2 m (`parada_distancia`): 210. Com 240, ele acompanha a corrida em qualquer distância, com 14% de folga no pior caso.
- Depois da trava ele não gira, então esta velocidade não enfraquece a esquiva lateral feita ali. Com a esquiva em ritmo constante e o avanço completo, a invulnerabilidade acaba (250 ms) com 1.63 m de lado: partindo de 1.5 m, são 54° contra 50°; partindo de 3.0 m, 42°, mas a 2.4 m dele, fora do alcance de 2.0.
- Entre os golpes de `E_COMBO` sobra pouco tempo de giro: 130 ms (31°) na fase 1; 60 ms (14°) e 120 ms (29°) na fase 2. Ver Pendências.

A trava de giro coincide com a abertura da esquiva perfeita (200 ms). Depois dela, correr de lado quase não tira a heroína do arco: até o contato de `E_FAST` são 220 ms, ou 0.97 m, e a 1.5 m do inimigo isso dá 33° contra 50° de meio arco. A esquiva de 2.6 m dá 60° e sai.

### Prioridade entre comandos
Se dois comandos valem no mesmo passo de simulação, vence o primeiro desta lista: `H_DODGE`, `H_COUNTER`, `H_PARRY`, `H_ULT`, `H_HEAVY`, `H_LAUNCH`, ataque leve ou aéreo, `H_RUN`. O perdedor é descartado e não vai para o buffer. Defesa vem primeiro porque é o comando que o jogador mais lamenta perder.

### Energia: H_HEAVY contra H_ULT
- As duas usam o mesmo núcleo. O jogador escolhe: gastar 30 agora para tirar postura, ou juntar 100 para a explosão. O jogo nunca escolhe por ele.
- **Menos de 30:** Pesado não sai. O machado solta uma faísca apagada com som seco, a ação atual continua e o comando não vai para o buffer.
- **De 30 a 99:** Pesado sai. Explosão é recusada com o mesmo aviso.
- **100:** as duas saem. Usar Pesado baixa para 70 e adia a explosão.
- `H_SLAM` pelo botão Pesado, no ar, não gasta energia.

### Armadura e reação do inimigo
- Do início do sinal ao fim do último ativo, golpe comum causa dano e postura, mas não interrompe. Só interrompem: `H_PARRY` (em `E_HEAVY`), `H_COUNTER`, `H_ULT` e postura em 0.
- Em `E_IDLE`, `E_MOVE` e na recuperação de um ataque, todo acerto causa `E_HIT`. **A recuperação e a espera entre ataques continuam correndo durante `E_HIT`**: bater não encurta a recuperação dele nem o prende para sempre. Ele só volta a agir quando `E_HIT` e a recuperação acabaram, e um novo sinal pode interromper `E_HIT` quando a espera termina.
- Postura em 0 leva a `E_BREAK` na hora, inclusive em `E_PARRIED`. Em `E_LAUNCHED`, `E_BREAK` começa ao tocar o chão, no lugar de `launched_levanta`.
- `H_LAUNCH` levanta o inimigo em `E_IDLE`, `E_MOVE`, `E_HIT`, `E_PARRIED`, `E_BREAK` ou recuperação, se ele não estiver imune. Levantá-lo encerra `E_PARRIED` ou `E_BREAK`.
- Após `H_COUNTER` ou `H_ULT`: `E_HIT`. Após o aparo: `E_PARRIED`. A `espera_ms` do ataque interrompido começa quando a reação acaba.
- A heroína gira para o inimigo no início de cada golpe.

### Ataque fora da tela
- O inimigo não começa ataque fora do quadro. Primeiro ele entra em cena com `E_MOVE`.
- Se em `fora_tela_espera` não conseguir, só pode usar `E_FAST` ou `E_HEAVY`, com seta na borda na direção dele e o som do sinal vindo desse lado.
- Se sair do quadro durante o sinal, a seta aparece na hora e fica até o fim do ativo, com a forma do ataque (traço, traços, estrela ou círculo).

### Linha do tempo: esquiva perfeita contra E_HEAVY, fase 1
O que dispara é o **comando** (o início de `H_DODGE`), não o contato. Vale se a heroína estiver ao alcance do golpe: `alcance_m` mais o `avanco_m` que falta. O zero é o início de `E_HEAVY`.

| tempo_real_ms | relogio_inimigo_ms | acontece |
| --- | --- | --- |
| 0 | 0 | começa o sinal: arma erguida, anel e zumbido |
| 700 | 700 | **abre a janela de esquiva perfeita** (900 - 200) |
| 800 | 800 | exemplo: comando de esquiva. H_DODGE começa, o golpe deixa de valer contra ela e começa a câmera lenta |
| 900 | 825 | H_COUNTER já é aceito (100 ms de H_DODGE) |
| 1000 | 850 | exemplo: Ataque. Começa H_COUNTER |
| 1130 | 882 | H_COUNTER acerta, E_HEAVY é interrompido e a câmera lenta acaba. Hitstop de 100 ms |
| 1230 | 882 | fim do hitstop; o inimigo entra em E_HIT |

- Sem comando, a **janela fecha em 900**, no início do ativo. Em 900 exato, já fechou.
- Sem contra-ataque, a câmera lenta iria até 1500 real (800 + 700), com o relógio do inimigo em 975. O golpe passaria sem acertar.
- Esquiva antes de 700 ou depois de 900 é comum: 250 ms de invulnerabilidade, sem prêmio.
- Na câmera lenta: ficam lentos o inimigo e os efeitos dele. Heroína, comandos, buffer, câmera e interface não.
- O buffer não alarga a janela: conta o momento em que `H_DODGE` começa.

### Linha do tempo: aparo contra E_HEAVY, fase 1
O que dispara também é o **comando**: toque de Ataque com a heroína no chão, ao alcance do golpe e num estado que cancele em `H_PARRY`. O golpe não precisa encostar antes.

| tempo_real_ms | relogio_inimigo_ms | acontece |
| --- | --- | --- |
| 0 | 0 | começa o sinal: arma erguida, anel fechando e zumbido |
| 470 | 470 | a partir daqui, um toque cedo demais anula o aparo deste golpe (720 - 250) |
| 720 | 720 | **abre a janela de aparo** (900 - 180): o anel fecha, a estrela estoura e toca o sino |
| 800 | 800 | exemplo: toque de Ataque. H_PARRY começa, E_HEAVY é cancelado. Hitstop de 120 ms |
| 920 | 800 | fim do hitstop; E_PARRIED começa e dura 1200 ms |
| 1020 | 900 | heroína já pode cancelar em H_HEAVY, H_LAUNCH ou H_ULT (100 ms de H_PARRY) |
| 2120 | 2000 | fim de E_PARRIED |

- Sem comando, a **janela fecha em 900**.
- **Quais golpes aparam:** só o toque de Ataque no chão, que vai direto para `H_PARRY`, seja qual for o golpe leve da vez. `H_HEAVY`, `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`, `H_SLAM`, `H_COUNTER` e `H_ULT` não aparam. Um golpe leve que já estava em andamento e encosta durante a janela também não.
- **No hitstop** param: relógios de ação, movimento e efeitos dos dois. Não param: leitura de comando, câmera, interface e som. O aparo não tem câmera lenta.
- Na fase 2, com ativo em 750: esquiva perfeita de 550 a 750, aparo de 570 a 750.
- 180 ms é menos que uma reação humana comum ao brilho. Por isso o anel avisa desde o início: o jogador antecipa o fechamento, não reage à estrela.
- Se as duas janelas estão abertas, o botão decide: Esquiva ou Ataque. Durante a câmera lenta, Ataque é sempre `H_COUNTER`.

### Espaço (critério 14)
- Maior alcance da heroína: 4.0 (`H_ULT`), ou 4.8 com o avanço. `H_COUNTER` avança até 3.0, mas para a `parada_distancia` do inimigo. O alcance de 4.1 de `H_PARRY` só define onde o comando vale.
- Maior alcance do inimigo: 2.6 (`E_HEAVY`), ou 4.1 com o avanço. A sequência de `E_COMBO` avança no máximo 2.4 (3 golpes de 0.8).
- Tudo cabe em 12 m no comprimento e em 6 m na largura. Se a borda estiver mais perto, o avanço para nela.
- **E_AREA, por onde se escapa.** O raio é 2.2 na fase 1 e 2.4 na fase 2. Com o inimigo no meio da largura, sobram 0.8 m de cada lado na fase 1 e 0.6 m na fase 2. Fora do meio, um dos lados pode fechar, mas o outro tem sempre 3 m ou mais: **há saída pela largura em qualquer posição**. Pelo comprimento, do centro do piso, são 6 m para cada lado.
  - Correndo do centro do círculo: 2.4 / 4.4 = 545 ms, contra 850 ms de sinal.
  - Esquivando: 2.6 m passam do raio de 2.4 mesmo saindo do centro.
  - Encostada numa borda, com o inimigo a 1.2 m de frente: sair ao longo da borda. São √(2.4² - 1.2²) = 2.08 m, ou 473 ms correndo; uma esquiva basta.
  - Num canto, com o inimigo a 1.2 m na diagonal: são 0.85 + 2.24 = 3.09 m ao longo da borda. Correndo, 703 ms, apertado contra os 850; esquivando e depois correndo, 400 + 112 = 512 ms.
  - Último recurso: esquivar através do inimigo (`H_DODGE` é a única ação que o atravessa). Os 250 ms de invulnerabilidade cobrem os 150 ms de ativo se o comando sair até 100 ms antes do golpe, e a esquiva perfeita anula o golpe em toda a janela de 200 ms.

## 6. Seleção de ataques

**Regras das duas fases**
1. O inimigo tira cartas de um saco embaralhado. O saco só volta a encher quando esvazia, então a frequência de cada ataque é garantida.
2. Nunca o mesmo ataque 3 vezes seguidas, contando a virada de um saco para o outro. Se a carta violar isso, ela troca de lugar com a próxima que sirva.
3. Com a carta na mão, ele usa `E_MOVE` até `distancia_uso_m`. Se não chegar em `aproximacao_max`, troca pela próxima carta que caiba na distância; se nenhuma couber, continua andando.
4. Depois do ataque, espera `espera_ms`, circulando entre `circulo_min` e `circulo_max`, e tira a próxima carta.
5. Com a heroína em `H_HIT_HEAVY`, ele não começa ataque novo.

**Fase 1:** saco com 6 cartas: `E_FAST` 2, `E_COMBO` 2, `E_HEAVY` 1, `E_AREA` 1. O primeiro ataque da luta é sempre `E_FAST`, e `E_HEAVY` e `E_AREA` não saem entre os dois primeiros.

**Fase 2:** saco com 4 cartas, também 6 ataques: `E_FAST` seguido de `E_COMBO`; `E_FAST` seguido de `E_HEAVY`; `E_COMBO` sozinho; `E_AREA` sozinho. Dentro de um par, a espera é `fase2_par_espera`, no lugar da `espera_ms` de `E_FAST`. A primeira carta da fase é `E_AREA`, para apresentar o raio novo.

**Tempo médio por ataque, com 400 ms (inicial) de aproximação por carta**

| fase | soma_duracoes_ms | soma_esperas_ms | aproximacao_ms | total_saco_ms | por_ataque_ms |
| --- | --- | --- | --- | --- | --- |
| 1 | 9450 | 6600 | 2400 | 18450 | 3075 |
| 2 | 9360 | 4000 | 1600 | 14960 | 2493 |

- Fase 1, durações: 2×1030 + 2×1720 + 1900 + 2050 = 9450. Esperas: 2×900 + 2×1100 + 1300 + 1300 = 6600.
- Fase 2, durações: 2×880 + 2×2100 + 1650 + 1750 = 9360. Esperas: 2×300 + 2×800 + 900 + 900 = 4000.

## 7. Conta da luta

Os perfis são **suposições**, não medições. O D1 mede os valores reais e refaz a conta.

**Base comum**
- Combo completo: 10 + 11 + 13 + 22 = 56 de dano em 4 golpes. Média de **14 de dano, 2 de postura e 2 de energia por acerto leve** (postura e energia: 1 + 1 + 2 + 4 = 8 em 4).
- Combo no ritmo máximo: 240 + 260 + 310 + 520 = 1330 ms, mais 190 de hitstop = 1520 ms. Teto de 2.63 acertos por segundo.
- Acerto leve em `E_BREAK`: 14 × 1.2 = 16.8.
- `H_ULT`: 130 de dano, 40 de postura, 2150 + 310 de hitstop = 2.46 s. `H_HEAVY`: 40 de dano, 30 de postura, cerca de 1.0 s.
- O arredondamento e a recuperação de postura (que exige 3 s sem acertar) ficam fora da conta.

### 7.1 Perfis

| perfil | atacando_pct | defendendo_pct | reposicionando_pct | acertos_por_s_atacando | acertos_leves_por_min |
| --- | --- | --- | --- | --- | --- |
| iniciante | 40 | 45 | 15 | 2.0 | 48 |
| bom | 45 | 40 | 15 | 2.3 | 62 |

Esses acertos por minuto valem fora de `E_BREAK`, `E_PHASE2`, `H_ULT`, `H_HEAVY` e das ações especiais, que têm tempo próprio nas contas abaixo.

### 7.2 Iniciante: sem aparo, sem esquiva perfeita, sem lançador
Usa 2 `H_HEAVY` por fase e 1 `H_ULT` na fase 2. Em cada `E_BREAK` acerta 6 leves (2.0 por segundo durante 3 s): 6 × 16.8 = 100.8.

| item | fase 1 | fase 2 |
| --- | --- | --- |
| vida a tirar | 1050 | 1050 |
| 2 H_HEAVY | 80 | 80 |
| 1 E_BREAK | 100.8 | 100.8 |
| H_ULT | 0 | 130 |
| resta para leves | 869.2 | 739.2 |
| acertos leves (resta / 14) | 62.1 | 52.8 |
| tempo dos leves (acertos / 0.8) | 77.6 s | 66.0 s |
| tempo de H_HEAVY + E_BREAK + H_ULT | 2 + 3.5 + 0 = 5.5 s | 2 + 3.5 + 2.46 = 7.96 s |
| **tempo da fase** | **83.1 s** | **74.0 s** |
| postura tirada (precisa de 180) | 62×2 + 60 = 184 | 52×2 + 60 + 40 = 204 |

**Total: 83.1 + 1.8 (`E_PHASE2`) + 74.0 = 158.9 s**, entre 120 e 180.
- A quebra da fase 1 cabe por pouco: 60 leves + 2 `H_HEAVY` tiram 180 de postura e 920 de vida. A quebra leva a 1020.8, ainda abaixo de 1050.
- Tempo total = 114.9 / (acertos por segundo) + 15.26. **O critério vale de 42 a 65 acertos por minuto**; o perfil está em 48.
- Se ele nunca usar `H_HEAVY`, junta energia para 3 `H_ULT` (1 na fase 1, 2 na fase 2). Mesmo sem contar nenhuma quebra: (2100 - 390) / 14 / 0.8 + 3×2.46 + 1.8 = 161.9 s.

### 7.3 Energia (critério 11)

| momento | conta | saldo |
| --- | --- | --- |
| fase 1, ganho | 62×2 + 6×2 (quebra) | 136 |
| fase 1, 2 H_HEAVY | 136 - 60 | 76 |
| E_PHASE2 enche | até 100 | 100 |
| H_ULT | 100 - 100 | 0 |
| fase 2, ganho | 52×2 + 6×2 | 116 |
| fase 2, 2 H_HEAVY | 116 - 60 | 56 |

- **Sem a carga de `E_PHASE2`** ele também chega: entra na fase 2 com 76 e completa 100 com mais 12 acertos leves.
- **Pior caso:** quem gasta tudo em `H_HEAVY` nunca juntaria 100 sozinho. A carga de `E_PHASE2` garante o núcleo cheio 1 vez em toda luta que chega à fase 2.

### 7.4 Jogador bom
Usa 4 aparos, 8 contra-ataques, 3 rotas aéreas, 4 `H_HEAVY` e 2 `H_ULT`. Quebra a postura 3 vezes, com 7 leves em cada: 7 × 16.8 = 117.6.

| item | quantidade | dano | postura | energia | tempo_s |
| --- | --- | --- | --- | --- | --- |
| H_PARRY | 4 | 40 | 200 | 48 | 1.6 |
| H_DODGE + H_COUNTER | 8 | 160 | 120 | 64 | 4.8 |
| rota aérea | 3 | 180 | 60 | 33 | 4.8 |
| H_HEAVY | 4 | 160 | 120 | -120 | 4.0 |
| H_ULT | 2 | 260 | 80 | -200 | 4.92 |
| leves em E_BREAK | 21 | 352.8 | 0 | 42 | 10.5 |
| E_PHASE2 | 1 | 0 | 0 | 0 | 1.8 |
| **soma** | n/a (itens diferentes) | **1152.8** | **580** | **-133** | **32.42** |

- Rota aérea: `H_LAUNCH` + `H_AIR_1` + `H_AIR_2` + `H_SLAM` = 14 + 10 + 12 + 24 = 60 de dano, 20 de postura, 11 de energia. Tempo: 300 + 260 + 280 + 500 + 260 de hitstop = 1600 ms.
- Leves: (2100 - 1152.8) / 14 = 67.7 acertos. A 0.45 × 2.3 = 1.035 por segundo, são 65.4 s.
- **Total: 65.4 + 32.4 = 97.8 s**, acima de 90 e 61 s mais rápido que o iniciante.
- Postura: 580 + 67.7×2 = 715. Três quebras usam 540; a quarta exigiria 720.
- Energia: 67.7×2 - 133 = +2, sem contar a carga de `E_PHASE2`.
- Ataques sofridos: (97.8 - 10.5 - 1.8 - 4.92) / 2.78 = 29, dos quais 1 em 6 é `E_HEAVY`, ou seja, 4 a 5. Quatro aparos cabem.
- **Limite:** com mais de 70 acertos leves por minuto, a luta cai abaixo de 90 s. Um jogador quase perfeito (60% do tempo atacando) ficaria perto de 81 s. Se isso aparecer no D1, o primeiro valor a mexer é `vida_inimigo`, conferindo de novo o iniciante.

### 7.5 Sobrevivência (critério 13)
Um erro é levar o ataque inteiro, com todos os golpes de `E_COMBO`.

| ataque | dano_fase_1 | dano_fase_2 |
| --- | --- | --- |
| E_FAST | 22 | 25 |
| E_COMBO | 30 | 36 |
| E_HEAVY | 36 | 38 |
| E_AREA | 30 | 34 |

- Pior erro: 38. Cinco erros: 190, sobram 210. Ela aguenta **10 dos piores erros** (380) e cai no 11º (418).
- Nenhum ataque tira mais de 9.5% da vida cheia.
- Dano médio por ataque: fase 1 (2×22 + 2×30 + 36 + 30) / 6 = 28.3; fase 2 (2×25 + 2×36 + 38 + 34) / 6 = 32.3; média 30.3.
- O iniciante enfrenta (83.1 - 3.5) / 3.075 + (74.0 - 5.96) / 2.493 = 25.9 + 27.3 = 53 ataques. Errando 20%, são 11 erros e 333 de dano: vence com 67 de vida. Perde se errar mais de 13, cerca de 25%.

## 8. Pendências
1. **50 ms de resposta visível.** A 30 FPS, cada quadro dura 33.3 ms. Um comando logo após a leitura espera até 33.3 ms e só aparece no quadro seguinte: 66.7 ms no pior caso, sem contar tela e controle. O alvo continua 50 ms; o D1 mede.
2. **Perfis da seção 7 são suposições.** O D1 deve registrar: acertos por minuto, porcentagem de tempo atacando e defendendo, erros por luta, quebras, uso de `H_HEAVY` e `H_ULT`, e duração.
3. **Aparo e esquiva perfeita por comando, com trava contra repetição,** são decisões desta ficha. O DEMO.md diz "golpear no brilho"; aqui o toque no brilho já conta como golpe. Confirmar com o Renan jogando.
4. **Carga do núcleo em `E_PHASE2`** é regra nova, criada para cumprir o critério 11. Confirmar com o Renan.
5. **Câmera lenta só no inimigo.** Se parecer estranho, testar o mundo inteiro mais lento.
6. **Ações sem identificador próprio:** a queda da heroína sem `H_SLAM` e a carga segurada de `H_HEAVY`. A ficha usa o fim da ação aérea e a pose parada em `heavy_carga_min`. Nenhuma ação foi acrescentada à lista.
7. **`Slash` atual** tem contato em 417 ms e não serve para `H_LIGHT_1` (130 ms). O D1 precisa de clipe provisório ou corte.
8. **Largura de 6 m** deixa só 0.6 m de cada lado de `E_AREA` da fase 2 quando o inimigo está no meio, e o canto é o pior lugar. Observar no D1.
9. **Giro dentro de `E_COMBO`.** Com a trava de 200 ms, ele gira de 14° a 31° entre golpes. Uma esquiva lateral no primeiro pode tirar a heroína do arco dos seguintes, e a seção 4 pede uma esquiva por golpe. Decidir na fatia B, jogando; o primeiro valor a mexer é a trava só nos golpes 2 e 3.
