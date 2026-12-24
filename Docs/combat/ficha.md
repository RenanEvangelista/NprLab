# Ficha de combate da demo (D0)

Dono: combat-designer. Spec: `Docs/specs/D0-combate.md`.
**Todos os valores são (iniciais): saíram de projeto e de conta, nenhum foi testado no jogo.** Mudam no D1, jogando, um por vez e com registro.

**Estado em 24/12/2026, por decisão do Renan:** o foco é o ataque da heroína contra um alvo parado, no ritmo de `ritmo-referencia.md`. O sistema de postura saiu por inteiro. Ataques e IA do inimigo, `H_PARRY`, `H_COUNTER`, esquiva perfeita e fase 2 continuam escritos aqui, mas **parados até ele liberar**.

## 0. Como ler
- Tempos em ms inteiros. Distâncias em m, com ponto decimal, medidas de centro a centro dos corpos. Dano e energia são pontos inteiros.
- Cada linha das tabelas 1 e 3 é um acerto; uma ação pode ter várias. `antecipacao_ms + ativo_ms + recuperacao_ms` é a duração da linha.
- **`contato_ms` conta do início da própria linha**, e fica entre `antecipacao_ms` e `antecipacao_ms + ativo_ms`. Numa ação de vários golpes, a linha seguinte começa quando a anterior termina. A tabela 3b traz os tempos contados do início da ação.
- Na tabela 2, `a_partir_ms` conta do início da **ação** de origem.
- Ação sem golpe: `antecipacao_ms` 0, `ativo_ms` n/a e `recuperacao_ms` igual à duração total.
- `energia`: positivo é ganho por acerto, negativo é custo.
- `avanco_m` é o deslocamento da própria ação; `empurrao_m`, o do alvo. O avanço para a `parada_distancia` do adversário, menos em `H_DODGE`, que o atravessa. Nos leves, em `H_HEAVY` e em `H_LAUNCH`, `avanco_m` só vale além de `avanco_limite`: ver "Avanço até o alvo", na seção 5.
- `invulneravel_ms` conta do início da linha.
- O hitstop para o relógio dos dois lutadores e não está somado nas durações.
- Todo `n/a` tem motivo na nota logo abaixo da tabela.

## Formato de fight.json
Arquivo: `Assets/NprLab/Data/Combat/fight.json`, UTF-8 sem BOM. A raiz é um objeto com quatro listas. Cada linha da tabela vira um objeto, na mesma ordem e com os mesmos nomes de campo.

| lista | tabela | linhas | campos `string` | campos `int` | campos `float` |
| --- | --- | --- | --- | --- | --- |
| `heroina` | 1 | 33 | id, comando | golpe, antecipacao_ms, ativo_ms, recuperacao_ms, contato_ms, dano, energia, hitstop_ms, invulneravel_ms | alcance_m, avanco_m, empurrao_m |
| `cancelamentos` | 2 | 110 | id_origem, id_destino | a_partir_ms | nenhum |
| `inimigo` | 3 | 18 | id, sinal_visual, sinal_sonoro | golpe, fase, sinal_ate_ativo_ms, antecipacao_ms, ativo_ms, recuperacao_ms, contato_ms, dano, energia, hitstop_ms, invulneravel_ms, espera_ms | alcance_m, avanco_m, empurrao_m, distancia_uso_m |
| `sistema` | 5 | 58 | parametro, unidade, regra | nenhum | valor |

- `n/a` vira `-1` nos campos numéricos e `"-1"` nos de texto. Não há null nem campo ausente.
- `heroina.energia` nunca é `n/a`: ali, negativo é sempre custo. Em `inimigo`, `energia` -1 quer dizer "não usa".
- Ação de vários golpes ocupa várias linhas com o mesmo `id`: a chave é `id` + `golpe` em `heroina` e `id` + `golpe` + `fase` em `inimigo`.
- `inimigo.fase`: 1 ou 2 é a linha daquela fase; 0 vale em qualquer fase.
- `H_DEATH` aparece em `cancelamentos` com destino `"-1"` e `a_partir_ms` -1: não cancela em nada. Não converter esse destino em ação.
- Só as tabelas 1, 2, 3 e 5 vão para o arquivo. Mudou a ficha, muda o JSON na mesma tarefa.

## 1. Heroína

| id | golpe | comando | antecipacao_ms | ativo_ms | recuperacao_ms | contato_ms | alcance_m | avanco_m | dano | energia | hitstop_ms | empurrao_m | invulneravel_ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| H_IDLE | n/a | nenhum | n/a | n/a | n/a | n/a | n/a | 0 | n/a | 0 | n/a | n/a | 0 |
| H_RUN | n/a | direcional | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a | 0 |
| H_LIGHT_1 | 1 | Ataque (toque) | 180 | 80 | 180 | 200 | 2.2 | 1.65 | 10 | 1 | 50 | 0.7 | 0 |
| H_LIGHT_2 | 1 | Ataque (toque) | 100 | 80 | 180 | 120 | 2.2 | 1.36 | 11 | 1 | 50 | 0.7 | 0 |
| H_LIGHT_3 | 1 | Ataque (toque) | 165 | 75 | 0 | 185 | 2.4 | 1.82 | 5 | 1 | 40 | 0.2 | 0 |
| H_LIGHT_3 | 2 | automático | 120 | 50 | 150 | 130 | 2.6 | 0 | 8 | 1 | 60 | 0.6 | 0 |
| H_LIGHT_4 | 1 | Ataque (toque) | 600 | 70 | 0 | 620 | 2.6 | 1.56 | 16 | 3 | 130 | 1.3 | 0 |
| H_LIGHT_4 | 2 | automático | 20 | 60 | 370 | 30 | 3.0 | 0 | 6 | 1 | 0 | 0 | 0 |
| H_HEAVY | 1 | Pesado (segurar e soltar) | 420 | 70 | 0 | 450 | 2.8 | 1.0 | 50 | -30 | 110 | 1.5 | 0 |
| H_HEAVY | 2 | automático | 20 | 40 | 0 | 30 | 3.4 | 0 | 10 | 0 | 0 | 0 | 0 |
| H_HEAVY | 3 | automático | 30 | 50 | 370 | 40 | 3.4 | 0 | 10 | 0 | 0 | 0 | 0 |
| H_LAUNCH | 1 | Lançador (toque) | 160 | 60 | 0 | 190 | 2.2 | 0.5 | 8 | 2 | 60 | 0 | 0 |
| H_LAUNCH | 2 | automático | 20 | 50 | 310 | 40 | 2.4 | 0 | 6 | 1 | 0 | 0 | 0 |
| H_AIR_1 | 1 | Ataque (toque) no ar | 120 | 60 | 0 | 140 | 2.2 | 0.3 | 6 | 1 | 50 | 0 | 0 |
| H_AIR_1 | 2 | automático | 20 | 40 | 210 | 30 | 2.4 | 0 | 4 | 1 | 0 | 0 | 0 |
| H_AIR_2 | 1 | Ataque (toque) no ar | 130 | 50 | 0 | 150 | 2.2 | 0.3 | 4 | 1 | 50 | 0 | 0 |
| H_AIR_2 | 2 | automático | 20 | 30 | 0 | 30 | 2.4 | 0 | 4 | 1 | 0 | 0 | 0 |
| H_AIR_2 | 3 | automático | 30 | 40 | 190 | 40 | 2.4 | 0 | 4 | 0 | 0 | 0 | 0 |
| H_SLAM | 1 | Ataque após H_AIR_2, ou Pesado no ar | 200 | 80 | 0 | 240 | 2.5 | 0.5 | 26 | 3 | 100 | 1.0 | 240 |
| H_SLAM | 2 | automático | 30 | 60 | 330 | 50 | 3.0 | 0 | 10 | 1 | 0 | 0 | 0 |
| H_DODGE | n/a | Esquiva + direcional | 0 | n/a | 400 | n/a | n/a | 2.6 | n/a | 0 | n/a | n/a | 250 |
| H_COUNTER | 1 | Ataque após esquiva perfeita | 100 | 100 | 350 | 130 | 2.4 | 3.0 | 20 | 8 | 100 | 0.5 | 230 |
| H_PARRY | 1 | Ataque (toque) na janela do brilho | 0 | n/a | 400 | n/a | 4.1 | 0.5 | 10 | 12 | 120 | 0.5 | 400 |
| H_ULT | 1 | Explosão (toque) | 500 | 60 | 40 | 520 | 4.0 | 0 | 30 | -100 | 90 | 0 | 600 |
| H_ULT | 2 | automático | 90 | 30 | 20 | 100 | 4.0 | 0 | 20 | 0 | 0 | 0 | 140 |
| H_ULT | 3 | automático | 90 | 30 | 20 | 100 | 4.0 | 0 | 20 | 0 | 0 | 0 | 140 |
| H_ULT | 4 | automático | 90 | 30 | 20 | 100 | 4.0 | 0 | 20 | 0 | 0 | 0 | 140 |
| H_ULT | 5 | automático | 90 | 30 | 20 | 100 | 4.0 | 0 | 20 | 0 | 0 | 0 | 140 |
| H_ULT | 6 | automático | 250 | 70 | 30 | 270 | 4.0 | 0.8 | 120 | 0 | 130 | 1.5 | 350 |
| H_ULT | 7 | automático | 40 | 100 | 500 | 50 | 4.0 | 0 | 30 | 0 | 0 | 0 | 640 |
| H_HIT_LIGHT | n/a | nenhum (sofre golpe) | 0 | n/a | 350 | n/a | n/a | 0 | n/a | 0 | n/a | n/a | 200 |
| H_HIT_HEAVY | n/a | nenhum (sofre golpe) | 0 | n/a | 1000 | n/a | n/a | 0 | n/a | 0 | n/a | n/a | 1000 |
| H_DEATH | n/a | nenhum (vida em 0) | 0 | n/a | 1200 | n/a | n/a | 0 | n/a | 0 | n/a | n/a | 1200 |

**Motivos dos n/a**

| id | campos | motivo |
| --- | --- | --- |
| H_IDLE, H_RUN | golpe, tempos, alcance, dano, hitstop, empurrão | estado contínuo, sem golpe nem duração fixa |
| H_RUN | avanco_m | depende do tempo correndo; a velocidade está na tabela 5 |
| H_DODGE | golpe, ativo, contato, alcance, dano, hitstop, empurrão | não atinge ninguém; a recompensa vem por H_COUNTER |
| H_PARRY | ativo, contato | não procura contato: o comando dado na janela já é o acerto, em 0 ms |
| H_HIT_LIGHT, H_HIT_HEAVY, H_DEATH | golpe, ativo, contato, alcance, dano, hitstop, empurrão | reação: hitstop, dano e empurrão são os do golpe recebido (tabela 3) |

**Notas**
- **Botões (inicial):** Ataque = clique esquerdo / X. Pesado = clique direito / Y. Lançador = E / RB. Esquiva = Espaço / B. Explosão = Q / RT. Ataque e Pesado são botões separados de propósito: se dividissem o botão, o toque teria de esperar para saber se virou "segurar".
- **Vários acertos por ação:** o primeiro acerto é a lâmina e carrega hitstop e empurrão. Os seguintes, com 0 de hitstop, são o segundo gume, o raio ou a onda do mesmo movimento: vêm 60 a 90 ms depois, dentro da mesma pose, e não pedem animação nova. Duas exceções têm pose e hitstop próprios: o acerto 2 de `H_LIGHT_3`, a segunda volta do machado, e o 6 de `H_ULT`.
- **Hitstop dos quatro leves (inicial):** 50, 50, 40 e 60 no golpe 3, e 130 na pancada do 4, que fecha a frase e carrega o peso.
- **Classe do hitstop dos outros:** leve (40 a 60) no acerto 1 de `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`; pesado (90 a 130) no acerto 1 de `H_HEAVY`, `H_SLAM`, `H_COUNTER`, `H_PARRY`, `H_ULT` e no 6 de `H_ULT`; 0 nos demais.
- **Reação do alvo:** cada acerto reinicia `E_HIT` e soma o empurrão que faltava. Em `E_LAUNCHED` só causa dano, menos `H_SLAM`. Depois do acerto 1 de `H_SLAM`, a onda não reinicia `launched_levanta`.
- **Leves e o clipe do combo (terceira versão):** contatos em 200, 120, 185 e 370, e 620 ms, a até 4 ms dos do clipe. O golpe seguinte abre 2 a 6 ms antes de o trecho do clipe acabar, para a guarda não piscar entre os dois. O 4 volta ao 1 em 850, antes do fim do trecho (1117). Mudou o clipe, refazer esta conta.
- **H_LIGHT_4, o salto:** sobe até 1.62 m só no clipe. Para as regras ela está no chão, com altura 0. Os 620 ms até a pancada são o silêncio da frase: o corpo se mexe desde o começo, e a esquiva corta em qualquer ponto, também no alto.
- **Empurrão dos leves:** 0.7, 0.7, 0.8 (0.2 + 0.6) e 1.3, ou 3.5 m por combo. O clipe pede um alvo que recue uns 1.3 m por golpe (5.2 m por combo), mas o alvo começa a 4 m da borda. Quem impede os corpos de se sobreporem é o avanço, que para em `avanco_destino`.
- **H_HEAVY, para que serve:** muito dano e empurrão forte em troca de 30 de energia. O alvo termina a cerca de 3.3 m, e `H_LIGHT_1` ainda o alcança com o avanço até o alvo. Não gasta energia para nada além disso.
- **H_HEAVY, comando:** apertar entra na pose de carga na hora. A carga mínima é `heavy_carga_min`, e o resto da antecipação da tabela é o golpe descendo. Soltar antes golpeia ao completar a carga mínima. Segurar além disso para o relógio da ação nesse ponto por até `heavy_segura_max`; depois o golpe sai sozinho. Segurar mais não aumenta o dano: serve para escolher o momento.
- **H_LAUNCH:** se o inimigo sobe, a heroína sobe junto a partir do contato. Se erra, ou se ele está com armadura ou imune, ela fica no chão.
- **No ar:** sem novo comando até o fim da ação, ela cai em `queda_duracao` e pode esquivar durante a queda. A esquiva no ar termina no chão. Curvas e limites em "Altura", na seção 5.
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
| H_LIGHT_1 | H_HEAVY | 200 |
| H_LIGHT_1 | H_LAUNCH | 200 |
| H_LIGHT_1 | H_ULT | 200 |
| H_LIGHT_1 | H_LIGHT_2 | 395 |
| H_LIGHT_1 | H_RUN | 400 |
| H_LIGHT_2 | H_DODGE | 0 |
| H_LIGHT_2 | H_PARRY | 0 |
| H_LIGHT_2 | H_HEAVY | 120 |
| H_LIGHT_2 | H_LAUNCH | 120 |
| H_LIGHT_2 | H_ULT | 120 |
| H_LIGHT_2 | H_LIGHT_3 | 315 |
| H_LIGHT_2 | H_RUN | 320 |
| H_LIGHT_3 | H_DODGE | 0 |
| H_LIGHT_3 | H_PARRY | 0 |
| H_LIGHT_3 | H_HEAVY | 370 |
| H_LIGHT_3 | H_LAUNCH | 370 |
| H_LIGHT_3 | H_ULT | 370 |
| H_LIGHT_3 | H_LIGHT_4 | 510 |
| H_LIGHT_3 | H_RUN | 515 |
| H_LIGHT_4 | H_DODGE | 0 |
| H_LIGHT_4 | H_PARRY | 0 |
| H_LIGHT_4 | H_HEAVY | 700 |
| H_LIGHT_4 | H_LAUNCH | 700 |
| H_LIGHT_4 | H_ULT | 700 |
| H_LIGHT_4 | H_LIGHT_1 | 850 |
| H_LIGHT_4 | H_RUN | 890 |
| H_HEAVY | H_DODGE | 0 |
| H_HEAVY | H_PARRY | 0 |
| H_HEAVY | H_LAUNCH | 590 |
| H_HEAVY | H_ULT | 590 |
| H_HEAVY | H_LIGHT_1 | 750 |
| H_HEAVY | H_HEAVY | 750 |
| H_HEAVY | H_RUN | 800 |
| H_LAUNCH | H_DODGE | 0 |
| H_LAUNCH | H_PARRY | 0 |
| H_LAUNCH | H_HEAVY | 260 |
| H_LAUNCH | H_ULT | 260 |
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
| H_SLAM | H_HEAVY | 330 |
| H_SLAM | H_LAUNCH | 330 |
| H_SLAM | H_ULT | 330 |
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
- Cancelamento de ataque em ataque abre no último acerto da ação ou depois: com o buffer, apertar cedo nunca custa um acerto. Só a esquiva corta antes, sempre por escolha.
- A linha de `H_LIGHT_1` em `H_IDLE`, `H_RUN` e `H_DODGE` vale para o golpe leve da vez, dado pela memória de combo (seção 5). Não há linhas extras para isso.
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

| id | golpe | fase | sinal_visual | sinal_sonoro | sinal_ate_ativo_ms | antecipacao_ms | ativo_ms | recuperacao_ms | contato_ms | alcance_m | avanco_m | dano | energia | hitstop_ms | empurrao_m | invulneravel_ms | distancia_uso_m | espera_ms |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| E_IDLE | n/a | 0 | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_MOVE | n/a | 0 | n/a | passos | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_FAST | 1 | 1 | corpo de lado, arma recuada no quadril; um traço reto | chiado curto e agudo | 450 | 450 | 80 | 500 | 470 | 2.0 | 1.2 | 22 | n/a | 50 | 0.4 | 0 | 3.0 | 900 |
| E_FAST | 1 | 2 | corpo de lado, arma recuada no quadril; um traço reto | chiado curto e agudo | 380 | 380 | 80 | 420 | 400 | 2.0 | 1.2 | 25 | n/a | 50 | 0.4 | 0 | 3.0 | 600 |
| E_COMBO | 1 | 1 | braços abertos, peito à mostra; dois traços paralelos | duas batidas secas | 500 | 500 | 80 | 120 | 520 | 2.0 | 0.8 | 14 | n/a | 50 | 0.3 | 0 | 2.6 | n/a |
| E_COMBO | 2 | 1 | arma cruza para o outro lado; resta um traço | uma batida seca | 330 | 330 | 90 | 600 | 355 | 2.0 | 0.8 | 16 | n/a | 50 | 0.6 | 0 | n/a | 1100 |
| E_COMBO | 1 | 2 | braços abertos, peito à mostra; três traços paralelos | três batidas secas | 420 | 420 | 80 | 100 | 440 | 2.0 | 0.8 | 10 | n/a | 50 | 0.3 | 0 | 2.6 | n/a |
| E_COMBO | 2 | 2 | arma cruza para o outro lado; restam dois traços | uma batida seca | 260 | 260 | 80 | 100 | 280 | 2.0 | 0.8 | 10 | n/a | 50 | 0.3 | 0 | n/a | n/a |
| E_COMBO | 3 | 2 | giro com a arma aberta; resta um traço | batida mais grave | 320 | 320 | 90 | 650 | 345 | 2.0 | 0.8 | 16 | n/a | 50 | 0.6 | 0 | n/a | 800 |
| E_HEAVY | 1 | 1 | arma erguida acima da cabeça com as duas mãos; anel fecha sobre a ponta e estoura em estrela na janela | zumbido que sobe e sino na janela | 900 | 900 | 100 | 900 | 930 | 2.6 | 1.5 | 36 | n/a | 110 | 1.5 | 0 | 3.8 | 1300 |
| E_HEAVY | 1 | 2 | arma erguida acima da cabeça com as duas mãos; anel fecha sobre a ponta e estoura em estrela na janela | zumbido que sobe e sino na janela | 750 | 750 | 100 | 800 | 780 | 2.6 | 1.5 | 38 | n/a | 110 | 1.5 | 0 | 3.8 | 900 |
| E_AREA | 1 | 1 | agachado, arma apontada para o chão; círculo desenhado no piso cresce até o raio real | ronco grave contínuo | 1000 | 1000 | 150 | 900 | 1030 | 2.2 | 0 | 30 | n/a | 100 | 1.5 | 0 | 2.0 | 1300 |
| E_AREA | 1 | 2 | agachado, arma apontada para o chão; círculo desenhado no piso cresce até o raio real | ronco grave contínuo | 850 | 850 | 150 | 750 | 880 | 2.4 | 0 | 34 | n/a | 100 | 1.5 | 0 | 2.2 | 900 |
| E_PHASE2 | n/a | 0 | pose ereta, onda desenhada que afasta a heroína | grito e queda da música | n/a | 0 | n/a | 1800 | n/a | n/a | 0 | n/a | n/a | n/a | 1.5 | 1800 | n/a | n/a |
| E_HIT | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 300 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_LAUNCHED | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 2000 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_PARRIED | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 1200 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | 0 | n/a | n/a |
| E_DEATH | n/a | 0 | n/a | n/a | n/a | 0 | n/a | 1500 | n/a | n/a | 0 | n/a | n/a | n/a | n/a | 1500 | n/a | n/a |

**Motivos dos n/a**

| id | campos | motivo |
| --- | --- | --- |
| todos | energia | o inimigo não usa energia |
| E_IDLE, E_MOVE | golpe, tempos, alcance, dano, hitstop, empurrão | estado contínuo, sem golpe |
| E_MOVE | avanco_m | depende do tempo; a velocidade está na tabela 5 |
| E_IDLE, E_MOVE | sinais ausentes | não ameaçam |
| E_COMBO | espera_ms fora do último golpe | a espera só começa no fim da ação |
| E_COMBO | distancia_uso_m fora do primeiro golpe | a distância só é avaliada ao iniciar a ação |
| E_PHASE2 | golpe, sinal_ate_ativo, ativo, contato, alcance, dano, hitstop | transição sem dano; empurra a heroína se ela estiver a menos de fase2_empurra_raio |
| E_HIT, E_LAUNCHED, E_PARRIED, E_DEATH | sinais, golpe, ativo, contato, alcance, dano, hitstop, empurrão | reação: os valores vêm do golpe da heroína (tabela 1) |
| todos os que não atacam | distancia_uso_m, espera_ms | só ataques são escolhidos por distância e têm espera |

**Notas**
- **fase:** 1 ou 2 é a linha daquela fase; 0 vale em qualquer fase. `E_PHASE2` usa 0 porque é a passagem de uma para a outra.
- **Arma:** espada longa, de uma mão. A segunda mão entra no cabo **só** em `E_HEAVY`; por isso a pose de duas mãos já identifica o ataque aparável.
- **E_LAUNCHED:** etapas `launched_sobe`, `launched_suspenso`, `launched_cai` e `launched_levanta`. `H_SLAM` que acerta o derruba na hora e pula para `launched_levanta`. Altura: `launched_altura`.
  Pela rota mais rápida, `H_SLAM` acerta 110 + 260 + 280 + 240 = 890 ms depois de ele subir. A suspensão vai até 1200, então sobram 310 ms de folga.
- **Reação da heroína:** `E_FAST` e `E_COMBO` causam `H_HIT_LIGHT`; `E_HEAVY` e `E_AREA` causam `H_HIT_HEAVY`.

### 3b. Linha do tempo das ações com vários golpes (contada do início da ação)

| id | golpe | fase | inicio_linha_ms | inicio_ativo_ms | contato_na_acao_ms | fim_ativo_ms | fim_linha_ms |
| --- | --- | --- | --- | --- | --- | --- | --- |
| E_COMBO | 1 | 1 | 0 | 500 | 520 | 580 | 700 |
| E_COMBO | 2 | 1 | 700 | 1030 | 1055 | 1120 | 1720 |
| E_COMBO | 1 | 2 | 0 | 420 | 440 | 500 | 600 |
| E_COMBO | 2 | 2 | 600 | 860 | 880 | 940 | 1040 |
| E_COMBO | 3 | 2 | 1040 | 1360 | 1385 | 1450 | 2100 |
| H_LIGHT_3 | 1 | n/a | 0 | 165 | 185 | 240 | 240 |
| H_LIGHT_3 | 2 | n/a | 240 | 360 | 370 | 410 | 560 |
| H_LIGHT_4 | 1 | n/a | 0 | 600 | 620 | 670 | 670 |
| H_LIGHT_4 | 2 | n/a | 670 | 690 | 700 | 750 | 1120 |
| H_HEAVY | 1 | n/a | 0 | 420 | 450 | 490 | 490 |
| H_HEAVY | 2 | n/a | 490 | 510 | 520 | 550 | 550 |
| H_HEAVY | 3 | n/a | 550 | 580 | 590 | 630 | 1000 |
| H_LAUNCH | 1 | n/a | 0 | 160 | 190 | 220 | 220 |
| H_LAUNCH | 2 | n/a | 220 | 240 | 260 | 290 | 600 |
| H_AIR_1 | 1 | n/a | 0 | 120 | 140 | 180 | 180 |
| H_AIR_1 | 2 | n/a | 180 | 200 | 210 | 240 | 450 |
| H_AIR_2 | 1 | n/a | 0 | 130 | 150 | 180 | 180 |
| H_AIR_2 | 2 | n/a | 180 | 200 | 210 | 230 | 230 |
| H_AIR_2 | 3 | n/a | 230 | 260 | 270 | 300 | 490 |
| H_SLAM | 1 | n/a | 0 | 200 | 240 | 280 | 280 |
| H_SLAM | 2 | n/a | 280 | 310 | 330 | 370 | 700 |
| H_ULT | 1 | n/a | 0 | 500 | 520 | 560 | 600 |
| H_ULT | 2 | n/a | 600 | 690 | 700 | 720 | 740 |
| H_ULT | 3 | n/a | 740 | 830 | 840 | 860 | 880 |
| H_ULT | 4 | n/a | 880 | 970 | 980 | 1000 | 1020 |
| H_ULT | 5 | n/a | 1020 | 1110 | 1120 | 1140 | 1160 |
| H_ULT | 6 | n/a | 1160 | 1410 | 1430 | 1480 | 1510 |
| H_ULT | 7 | n/a | 1510 | 1550 | 1560 | 1650 | 2150 |

`fase` é n/a nas ações da heroína porque só o inimigo tem fases.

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
| E_FAST | corpo de lado, arma no quadril, um traço reto; chiado agudo | esquivar para o lado ou para trás. Bom: esquiva perfeita | 500 ms (fase 1) ou 420 ms (fase 2) de recuperação para bater. Perfeita: H_COUNTER, com 20 de dano e 8 de energia | não |
| E_COMBO | braços abertos; o número de traços é o número de golpes | uma esquiva por golpe, no ritmo das batidas; ou sair do alcance. Bom: esquiva perfeita em qualquer golpe | 600 ou 650 ms de recuperação após o último golpe. Perfeita: H_COUNTER interrompe o resto da sequência | não |
| E_HEAVY | arma acima da cabeça, anel que fecha e estrela na ponta; zumbido e sino | esquivar para o lado. Bom: Ataque quando a estrela estoura (aparo) ou esquiva perfeita | 900 ou 800 ms de recuperação. Aparo: 10 de dano, 12 de energia e o inimigo parado por 1200 ms | sim |
| E_AREA | agachado, arma no chão, círculo no piso que mostra o raio real; ronco grave | sair do círculo correndo ou esquivar para fora. Bom: esquiva perfeita | 900 ou 750 ms de recuperação. Perfeita: H_COUNTER, com 20 de dano e 8 de energia | não |

Os sinais diferem em pose (de lado, aberto, erguido, agachado) e em forma desenhada (um traço, vários traços, anel com estrela, círculo no piso). Funcionam sem cor e sem som. A estrela é exclusiva de `E_HEAVY`.

### 4b. Destaque por acerto (vfx-artist e camera-feel-designer)
Intensidade de 1 (quase nada) a 5 (toma a cena). Guia de apresentação: não vai para o JSON.

| id | golpe | efeito | camera | intensidade |
| --- | --- | --- | --- | --- |
| H_LIGHT_1 | 1 | arco fino e poucas faíscas no ponto do acerto | parada | 1 |
| H_LIGHT_2 | 1 | arco fino para o lado oposto, faíscas subindo | parada | 1 |
| H_LIGHT_3 | 1 | arco largo na horizontal, chapa de cor no contato | toque leve na direção do corte | 2 |
| H_LIGHT_3 | 2 | segunda volta do machado: arco largo e baixo, com faíscas no contato | parada | 2 |
| H_LIGHT_4 | 1 | arco vertical cheio, estouro desenhado no chão | tranco curto para baixo | 3 |
| H_LIGHT_4 | 2 | onda rasteira que abre do estouro até o alcance real de 3.0 m | parada | 1 |
| H_HEAVY | 1 | silhueta do alvo contra uma chapa clara; o maior arco fora da explosão | tranco forte e leve aproximação | 4 |
| H_HEAVY | 2 | raio que persegue o alvo empurrado | assenta | 2 |
| H_HEAVY | 3 | último raio, já apagando | parada | 1 |
| H_LAUNCH | 1 | arco de baixo para cima e linhas verticais | sobe junto, sem tremer | 3 |
| H_LAUNCH | 2 | risco do segundo gume na subida | parada | 1 |
| H_AIR_1 | 1 | arco curto, faíscas que caem | parada | 2 |
| H_AIR_1 | 2 | risco fino | parada | 1 |
| H_AIR_2 | 1 | anel de corte em volta dela | parada | 2 |
| H_AIR_2 | 2 | mesmo anel, mais fino | parada | 1 |
| H_AIR_2 | 3 | anel se abre e some, limpando a cena para a descida | começa a baixar | 1 |
| H_SLAM | 1 | coluna vertical e rachadura desenhada no chão | tranco forte para baixo | 4 |
| H_SLAM | 2 | onda rasteira até o alcance real de 3.0 m | assenta | 2 |
| H_ULT | 1 | núcleo do machado abre; fundo escurece por cor, não por passe novo | aproxima | 3 |
| H_ULT | 2 a 5 | um raio por acerto, cada um de um lado; nunca dois ao mesmo tempo | parada | 2 |
| H_ULT | 6 | o maior estouro do jogo, precedido por 250 ms de quase nada | recua e treme uma vez | 5 |
| H_ULT | 7 | onda no chão e raios que se apagam | assenta | 2 |

- **Um grito por vez:** 5 só em `H_ULT` 6; 4 só em `H_HEAVY` 1 e `H_SLAM` 1. Efeito novo de intensidade 3 ou mais apaga os restos do anterior.
- Acerto de intensidade 1 dura até 120 ms e não mexe na câmera (inicial).
- Os corpos ficam legíveis em todo acerto: o efeito não cobre o contato entre lâmina e alvo nem o rosto dela.
- `H_COUNTER` e `H_PARRY` entram aqui quando forem liberados.

## 5. Sistema

| parametro | valor | unidade | regra |
| --- | --- | --- | --- |
| vida_heroina | 400 | pontos | não recupera durante a luta; em 0, H_DEATH |
| vida_inimigo | 2100 | pontos | em 0, E_DEATH |
| limiar_fase2 | 1050 | pontos | ao chegar aqui, E_PHASE2, uma vez por luta. Se ele estiver em E_LAUNCHED, ou durante H_ULT, a transição espera o fim; o dano continua valendo |
| energia_max | 100 | pontos | começa em 0; o excesso se perde; não diminui com o tempo |
| energia_ganho | n/a | pontos | coluna energia da tabela 1, uma vez por golpe que acerta |
| energia_custo_heavy | 30 | pontos | cobrada ao soltar (a partir de heavy_carga_min), acertando ou não |
| energia_custo_ult | 100 | pontos | exige o núcleo cheio; cobrada no início de H_ULT |
| energia_fase2 | 100 | pontos | E_PHASE2 enche o núcleo até 100, não importa quanto havia |
| buffer | 200 | ms | guarda um comando, o mais recente; executa assim que o cancelamento abrir. O prazo para durante o hitstop |
| esquiva_perfeita_janela | 200 | ms | os 200 ms antes do início do ativo de cada golpe inimigo, no relógio do inimigo |
| esquiva_perfeita_repeticao | 350 | ms | não vale se houve outro comando de esquiva há menos disso; apertar sem parar não dá prêmio |
| camera_lenta_duracao | 700 | ms | tempo real; acaba antes se H_COUNTER acertar |
| camera_lenta_escala | 25 | % | velocidade do inimigo e dos efeitos dele; heroína, comandos, câmera e interface seguem em 100 |
| contra_ataque_janela | 700 | ms | tempo real após a esquiva perfeita em que Ataque vira H_COUNTER |
| aparo_janela | 180 | ms | os 180 ms antes do início do ativo de E_HEAVY |
| aparo_repeticao | 250 | ms | não vale se houve outro toque de Ataque nesse tempo antes de a janela abrir |
| lancamento_imunidade | 2000 | ms | depois de E_LAUNCHED, o inimigo recebe o dano de H_LAUNCH mas não sobe |
| velocidade_heroina | 5.5 | m/s | velocidade cheia de H_RUN. Não há caminhada |
| velocidade_inimigo | 2.5 | m/s | E_MOVE |
| arco_heroina | 120 | graus | arco frontal total de todo golpe da heroína, metade para cada lado; H_PARRY não confere arco, porque o comando já é o acerto |
| arco_inimigo | 100 | graus | arco frontal total de E_FAST, E_COMBO e E_HEAVY, metade para cada lado |
| arco_e_area | 360 | graus | E_AREA acerta em volta toda |
| inimigo_giro_trava | 200 | ms | em cada golpe, o inimigo gira para a heroína até faltar isso para o início do ativo; depois a direção trava até o fim da linha |
| acerto_validade | n/a | ms | o golpe pode acertar do contato_ms ao fim do ativo (antecipacao_ms + ativo_ms), uma vez por linha |
| piso_x | 16 | m | área jogável de x = -8 a 8; nenhum avanço ou empurrão passa da borda; a sobra se perde |
| piso_z | 6 | m | área jogável de z = -1.5 a 4.5; mesma regra da borda |
| piso_centro_z | 1.5 | m | centro da área jogável em z; em x o centro é 0 |
| resposta_visivel_alvo | 50 | ms | alvo do comando à reação visível; ver Pendências |
| reinicio_max | 3000 | ms | do comando de reiniciar até ter controle de novo; o comando é aceito durante H_DEATH e E_DEATH |
| parada_distancia | 1.6 | m | o avanço de qualquer ação para a esta distância do adversário, menos em H_DODGE |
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
| fase2_empurra_raio | 2.4 | m | E_PHASE2 empurra a heroína se ela estiver a menos disso |
| fora_tela_espera | 2500 | ms | tempo tentando entrar no quadro até poder atacar de fora, só com E_FAST ou E_HEAVY |
| fase2_par_espera | 300 | ms | espera entre os dois ataques de um par da fase 2, no lugar da espera_ms do primeiro |
| combo_memoria | 700 | ms | tempo, no relógio da heroína, em que correr, esquivar ou parar não devolve o combo leve ao golpe 1 |
| alvo_distancia_inicial | 4 | m | distância entre os dois no início da luta, centrados no piso |
| alvo_recarga | 700 | ms | tempo com a vida do alvo de treino em 0 até ela encher de novo |
| buffer_light_4 | 350 | ms | prazo do buffer só para Ataque dado durante H_LIGHT_4; os demais comandos seguem buffer |
| altura_acerto_max | 1.0 | m | maior diferença de altura entre os dois para um golpe acertar, inclusive; vale para todos, menos H_ULT |
| altura_acerto_ult | 3.0 | m | o mesmo limite, só para H_ULT; cobre o alvo suspenso |
| slam_descida | 120 | ms | parte final da descida de H_SLAM, que termina no chão no contato_ms da linha 1; antes disso ela segura a altura |
| esquiva_ar_descida | 200 | ms | tempo de H_DODGE iniciada no ar até tocar o chão, de qualquer altura |
| avanco_limite | 6.0 | m | maior distância até o alvo, no início do golpe e inclusive, em que o avanço vai até ele; além dela vale avanco_m |
| avanco_destino | 1.75 | m | distância do alvo a que o avanço leva no contato_ms da linha 1; se ela já está mais perto, não avança |
| avanco_vel_max | 24 | m/s | velocidade máxima do avanço até o alvo, no relógio da heroína |
| corrida_arranque_ms | 200 | ms | tempo de H_RUN para ir de 0 a velocidade_heroina, em linha reta; golpe e esquiva saem na hora, em qualquer ponto da rampa |
| corrida_freada_ms | 250 | ms | tempo para ir de velocidade_heroina a 0 ao soltar a direção; golpe e esquiva saem na hora, em qualquer ponto da rampa |

`energia_ganho` é n/a porque depende do golpe; `acerto_validade`, porque sai dos tempos de cada linha.

As etapas `launched_*` somam a duração de `E_LAUNCHED`, 2000 ms. Mudou uma, muda a soma.

`lancamento_imunidade` baixou de 8000 para 2000 ms: com 8 s, a rota aérea sairia uma vez e travaria. Com 2 s, cabe uma sequência leve no chão entre duas subidas, e o alvo nunca fica preso no ar.

### Corrida
- **Velocidade 5.5 m/s (inicial):** o clipe foi feito a 4.4, então toca a 1.25 vez. Se as passadas parecerem apressadas, o clipe precisa de passo mais longo; o número fica.
- **Rampas lineares:** arrancar anda 0.55 m em 200 ms; frear, 0.69 m em 250 ms. A freada corre dentro de `H_IDLE`.
- **De onde parte:** saindo de um golpe ou parada, de 0; saindo de `H_DODGE`, já na velocidade cheia.
- **Virar:** até 90 graus mantém a velocidade; além disso perde cada vez mais, e dar meia-volta recomeça do 0.
- **Quem corta:** golpe e esquiva saem no mesmo passo do comando, e a sobra de velocidade se perde.

### Memória de combo
Problema: segurando uma direção, `H_RUN` entra em 400 ms e o clique seguinte voltava ao golpe 1.
- **Regra:** quando um golpe leve sai para `H_RUN`, `H_DODGE` ou `H_IDLE`, a heroína guarda o próximo golpe da sequência por `combo_memoria`. Ataque dentro desse tempo dá o golpe guardado, assim que a linha de `H_LIGHT_1` daquela origem permitir: 0 em `H_IDLE` e `H_RUN`, 200 em `H_DODGE`.
- **O que guarda:** se o golpe já passou do `contato_ms` da linha 1, o seguinte, tenha acertado ou não. Se a esquiva o cortou antes, o mesmo golpe, porque ele não saiu. Depois de `H_LIGHT_4`, o golpe 1.
- **Contagem:** começa quando o leve termina ou é cancelado, no relógio da heroína, então para no hitstop. Correr e esquivar não reiniciam a contagem. Vale o instante em que o golpe começa, não o do clique. Aos 700 exatos, já acabou.
- **O que zera:** o tempo acabar; sofrer golpe; começar qualquer outro ataque (`H_HEAVY`, `H_LAUNCH`, aéreos, `H_SLAM`, `H_ULT`); reiniciar a luta. Depois deles vale a tabela 2.
- **Por que 700:** cobre duas esquivas seguidas (300 + 200 = 500 ms) e ainda sobra o tempo do buffer. Entre dois cliques correndo, o limite passa de 450 para 1150 ms depois de `H_LIGHT_1`.

### Buffer nos leves
- **`buffer` subiu de 150 para 200 ms:** do contato até o próximo golpe abrir são 195 ms em `H_LIGHT_1` e `H_LIGHT_2`, e o clique dado no impacto se perderia. Vale para todo comando.
- **`buffer_light_4`, 350 ms:** a pancada é em 620 e o golpe 1 abre em 850. Cobre esses 230 ms e mais 120 antes dela.
- **No ar do golpe 4:** clique antes de 500 ms se perde. Quem clica a cada 350 ms ou menos nunca perde o próximo combo; a cada 400 ms, pode perder um clique, e o seguinte resolve.
- O prazo para no hitstop, e o último instante conta: com a idade exata do limite o comando ainda vale; com mais que isso, não.

### Altura
Altura é a distância dos pés ao chão, de 0 a `launched_altura`. Toda curva corre no relógio de quem se move e para no hitstop.
- **Acerto:** alcance e arco continuam medidos no plano do chão. Além deles, a diferença de altura não pode passar de `altura_acerto_max`. Golpe do chão, portanto, só pega o alvo no começo da subida ou no fim da queda (a partir de 212 ms de `launched_cai`): causa dano e hitstop, sem empurrar nem mudar o estado dele. `H_ULT` usa `altura_acerto_ult`, para 100 de energia nunca se perderem num alvo suspenso.
- **Subida dos dois:** começa no contato da linha 1 de `H_LAUNCH`, na mesma curva: `launched_altura` × (1 - (1 - t / `launched_sobe`)²). A dela continua mesmo se `H_AIR_1` ou `H_SLAM` começarem antes do fim.
- **Suspensão:** depois de subir, ela mantém a altura até o fim de `H_LAUNCH`, `H_AIR_1` ou `H_AIR_2`. O alvo mantém a dele por `launched_suspenso`, apanhando ou não.
- **Queda:** altura inicial × (1 - (t / duração)²). Duração: `launched_cai` no alvo, `queda_duracao` nela, sempre inteira. Na queda ela só esquiva; outro comando espera no buffer e sai ao tocar o chão, se o prazo ainda valer.
- **H_SLAM:** ela segura a altura (ou termina de subir) e desce nos últimos `slam_descida` antes do contato, com a curva de queda, chegando a 0 no contato, acerte ou não.
- **O machado leva o alvo:** se, quando a descida começa, o alvo está em `E_LAUNCHED` e dentro do alcance e do arco da linha 1, a altura dele passa a ser a menor entre a dele e a dela até o contato. Os dois chegam juntos ao chão, e o acerto o manda para o início de `launched_levanta`, mesmo que ele já estivesse nessa etapa. Sem isso, ele estaria a 2.0 m no contato e o golpe erraria.
- **Esquiva no ar:** desce em `esquiva_ar_descida` com a curva de queda. Aos 200 ms ela já está no chão, quando abrem os ataques de `H_DODGE`.
- **Só no chão:** `H_ULT`, `H_HEAVY`, `H_LAUNCH`, leves e `H_RUN`. No ar, o botão Pesado é `H_SLAM`, pelas linhas da tabela 2.
- **Empurrão no ar:** não existe. Ao ser lançado, o alvo perde o empurrão que ainda faltava, e nenhum golpe o empurra em `E_LAUNCHED`. A exceção é o 1.0 m da linha 1 de `H_SLAM`, distribuído por `launched_levanta`.
- **Borda e distância:** o alvo sobe e cai na vertical, no ponto em que foi lançado. Borda e `parada_distancia` valem em qualquer altura, medidas no plano; o empurrão que passaria da borda se perde. O alvo só volta andando ao centro depois de `E_LAUNCHED`.
- **Imunidade:** em `E_LAUNCHED` ele não é lançado de novo; `lancamento_imunidade` conta do fim dessa ação, no relógio dele.
- **Ritmo lento também serve:** apertando sempre no último instante, o terceiro acerto de `H_AIR_2` sai 410 + 450 + 270 = 1130 ms depois do lançamento, antes de o alvo começar a cair em 1200. `H_SLAM` ainda o pega em 1590, já no chão.

### Avanço até o alvo
Todo golpe chega ao contato entre 1.6 e 1.9 m do alvo, para a câmera separar os dois corpos e nenhum golpe sair no vazio. Nada disso muda os tempos.
- **Vale para:** linha 1 de `H_LIGHT_1` a `H_LIGHT_4`, `H_HEAVY` e `H_LAUNCH`. Os aéreos, `H_SLAM` e `H_ULT` seguem com o `avanco_m` fixo: já começam perto ou alcançam 4.0 m.
- **Quando gruda:** decide uma vez, no início do golpe (não no clique que esperou no buffer), pela distância no plano. Até `avanco_limite`, inclusive, vai até o alvo. Além dele, ela vira para o alvo e anda `avanco_m`, o arranque natural do clipe: o golpe sai no vazio, mas a aproxima.
- **Quanto anda (regra nova, ainda fora do código):** exatamente o que falta para `avanco_destino`, sem mínimo. Se já está entre 1.6 e 1.75 m, não sai do lugar. Hoje o código usa `avanco_m` como mínimo; com os arranques novos, ela chega cedo a `parada_distancia` e espera ali o contato, a 1.6 m. Acerta igual, mas perde a chegada junto com o golpe.
- **Conta por passo, até o `contato_ms`:** velocidade = (distância atual - `avanco_destino`) / tempo que falta, nunca negativa e limitada a `avanco_vel_max`. Usa a distância atual para acompanhar um alvo que ainda está sendo empurrado. No relógio dela: para no hitstop e com a carga de `H_HEAVY` segurada.
- **Começando dentro do alvo** (a menos de `parada_distancia`; a esquiva o atravessa e pode acabar a 0.1 m): o avanço vira recuo. Ela se vira para ele e se afasta em velocidade constante até `parada_distancia` no contato. Com distância zero, recua para as costas dela.
- **Quanto esse recuo pesa:** no combo ele não acontece. O golpe 2 começa a 2.2 m, e com o alvo preso na borda, a 1.75: sempre fora de 1.6. Só depois de uma esquiva que acaba dentro dele. O pior caso é `H_LIGHT_2` saindo de 0.1 m: 1.5 m em 120 ms, ou 12.5 m/s, metade da velocidade máxima do avanço.
- **Dentro do alvo sem golpe:** em qualquer outra ação, menos `H_DODGE`, ela se afasta a `velocidade_heroina`, sem rampa, até `parada_distancia`. Se a borda impedir o recuo, quem cede é o alvo, no que faltar.
- **Distâncias nos contatos do combo:** 1.75 m em todos, menos o segundo acerto de `H_LIGHT_3`, a 1.87. A onda de `H_LIGHT_4` pega o alvo a 2.1 m.
- **Maior avanço:** 4.25 m, em `H_LIGHT_1` a 21 m/s. `H_LIGHT_2` tem só 120 ms e anda no máximo 2.88 m: acerta de até 5.0 m; entre isso e `avanco_limite`, chega perto mas erra.
- **Direção segurada:** não muda o golpe. Atacar segurando para longe também vira e gruda no alvo, porque ele é um só. Para se afastar, o jogador corre ou esquiva; a direção volta a mandar quando `H_RUN` abre.
- **Alvo na borda:** ela para antes dele, então nunca sai do piso. O empurrão que se perde na borda o deixa parado, e o clipe anda no lugar.
- **Quando ele chega à borda:** batendo sempre na mesma direção, são 3.5 m por combo. Do início da luta (4 m), no primeiro golpe do segundo combo; do centro (6 m), no fim do segundo. Com 1.3 m em todos os golpes, seria antes do fim do primeiro.
- **Alvo no ar:** a distância é a do plano, e ela para embaixo dele. O avanço não muda a regra de altura: golpe do chão continua sem pegar um alvo suspenso.
- **Saída da esquiva:** mede de onde ela está quando o golpe começa. Um golpe aos 200 ms sai a até 4.35 m (1.75 + 1.3 de empurrão + 1.3 de esquiva) e gruda. Com a esquiva inteira depois de `H_LIGHT_4` (5.65 m), também. Duas esquivas seguidas para longe podem passar do que o golpe da vez alcança.
- **Golpe cancelado no meio:** o avanço acaba onde ela está, sem sobra. O golpe seguinte mede de novo.

**Pior caso (inicial, no papel):** ela corre em linha reta para longe desde que `H_RUN` abre, e o golpe anterior acertou. Distância = a do contato anterior + o que o alvo já recuou + corrida a 5.5 m/s, com a rampa de arranque, que tira 0.55 m. O tempo de corrida já desconta o hitstop. A velocidade é a do início do avanço, pela regra sem mínimo.

| clique_a_cada_ms | golpe | correndo_ms | distancia_m | vel_avanco_m_s | distancia_no_contato_m | alcance_m | acerta |
| --- | --- | --- | --- | --- | --- | --- | --- |
| 400 | H_LIGHT_2 | 0 | 2.21 | 3.8 | 1.75 | 2.2 | sim |
| 400 | H_LIGHT_3 | 0 | 2.21 | 2.5 | 1.75 | 2.4 | sim |
| 400 | H_LIGHT_4 | 0 | 2.19 | 0.7 | 1.75 | 2.6 | sim |
| 400 | H_LIGHT_1 | 0 | 2.57 | 4.1 | 1.75 | 2.2 | sim |
| 700 | H_LIGHT_2 | 250 | 3.28 | 12.7 | 1.75 | 2.2 | sim |
| 700 | H_LIGHT_3 | 330 | 3.72 | 10.6 | 1.75 | 2.4 | sim |
| 700 | H_LIGHT_4 | 85 | 2.49 | 1.2 | 1.75 | 2.6 | sim |
| 700 | H_LIGHT_1 | 0 | 2.57 | 4.1 | 1.75 | 2.2 | sim |
| 1000 | H_LIGHT_2 | 550 | 4.93 | 24.0 | 2.05 | 2.2 | sim |
| 1000 | H_LIGHT_3 | 630 | 5.66 | 21.1 | 1.75 | 2.4 | sim |
| 1000 | H_LIGHT_4 | 385 | 4.12 | 3.8 | 1.75 | 2.6 | sim |
| 1000 | H_LIGHT_1 | 0 | 2.64 | 4.4 | 1.75 | 2.2 | sim |

- **O que fica de fora:** mais de uns 1030 ms entre `H_LIGHT_1` e `H_LIGHT_2`, sempre correndo reto para longe. E o alvo que, voltando da borda para o centro, se afasta dela ao mesmo tempo.
- **Por que `avanco_limite` subiu para 6.0:** com a corrida a 5.5 m/s, `H_LIGHT_3` começa a 5.66 m no ritmo de 1000 ms, mesmo com a rampa.
- **Primeiro valor a mexer:** se parecer teletransporte, baixar `avanco_vel_max` para 20. O custo é o ritmo de 1000 ms: `H_LIGHT_2` chegaria a 2.5 m e erraria.

**Conta de `inimigo_giro_vel` (inicial).** Quem corre em volta a 5.5 m/s pede 5.5 / distância, em radianos por segundo:
- a 3.0 m (`distancia_uso_m` de `E_FAST`): 105 graus/s; a 2.0 m: 158; a 1.6 m (`parada_distancia`): 197. Com 240, ele acompanha a corrida em qualquer distância, com 22% de folga no pior caso.
- Depois da trava ele não gira, então esta velocidade não enfraquece a esquiva lateral feita ali. Com a esquiva em ritmo constante e o avanço completo, a invulnerabilidade acaba (250 ms) com 1.63 m de lado: partindo de 1.6 m, são 46° contra 50°, mas a 2.3 m dele, fora do alcance de 2.0; partindo de 3.0 m, 42°, mas a 2.4 m dele, fora do alcance de 2.0.
- Entre os golpes de `E_COMBO` sobra pouco tempo de giro: 130 ms (31°) na fase 1; 60 ms (14°) e 120 ms (29°) na fase 2. Ver Pendências.

A trava de giro coincide com a abertura da esquiva perfeita (200 ms). Depois dela, correr de lado quase não tira a heroína do arco: até o contato de `E_FAST` são 220 ms, ou 1.21 m na velocidade cheia, e a 1.6 m do inimigo isso dá 37° contra 50° de meio arco. A esquiva de 2.6 m dá 58° e sai.

### Prioridade entre comandos
Se dois comandos valem no mesmo passo de simulação, vence o primeiro desta lista: `H_DODGE`, `H_COUNTER`, `H_PARRY`, `H_ULT`, `H_HEAVY`, `H_LAUNCH`, ataque leve ou aéreo, `H_RUN`. O perdedor é descartado e não vai para o buffer. Defesa vem primeiro porque é o comando que o jogador mais lamenta perder.

### Energia: H_HEAVY contra H_ULT
- As duas usam o mesmo núcleo. O jogador escolhe: gastar 30 agora num golpe forte, ou juntar 100 para a explosão. O jogo nunca escolhe por ele.
- **Quanto vale:** descontado o que os leves fariam no mesmo tempo, `H_HEAVY` rende 50 de dano por 30 de energia, e `H_ULT`, 213 por 100. Guardar rende mais; gastar rende antes.
- **Menos de 30:** Pesado não sai. O machado solta uma faísca apagada com som seco, a ação atual continua e o comando não vai para o buffer.
- **De 30 a 99:** Pesado sai. Explosão é recusada com o mesmo aviso.
- **100:** as duas saem. Usar Pesado baixa para 70 e adia a explosão.
- `H_SLAM` pelo botão Pesado, no ar, não gasta energia.

### Armadura e reação do inimigo
- Do início do sinal ao fim do último ativo, golpe comum causa dano, mas não interrompe. Só interrompem: `H_PARRY` (em `E_HEAVY`), `H_COUNTER` e `H_ULT`.
- Em `E_IDLE`, `E_MOVE` e na recuperação de um ataque, todo acerto causa `E_HIT`. **A recuperação e a espera entre ataques continuam correndo durante `E_HIT`**: bater não encurta a recuperação dele nem o prende para sempre. Ele só volta a agir quando `E_HIT` e a recuperação acabaram, e um novo sinal pode interromper `E_HIT` quando a espera termina.
- `H_LAUNCH` levanta o inimigo em `E_IDLE`, `E_MOVE`, `E_HIT`, `E_PARRIED` ou recuperação, se ele não estiver imune. Levantá-lo encerra `E_PARRIED`.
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
- Maior alcance da heroína: 4.0 (`H_ULT`), ou 4.8 com o avanço. Leves, `H_HEAVY` e `H_LAUNCH` alcançam um alvo a até 6.0 m (`H_LIGHT_2`, 5.0). `H_COUNTER` avança até 3.0, mas para a `parada_distancia` do inimigo. O alcance de 4.1 de `H_PARRY` só define onde o comando vale.
- Maior alcance do inimigo: 2.6 (`E_HEAVY`), ou 4.1 com o avanço. A sequência de `E_COMBO` avança no máximo 2.4 (3 golpes de 0.8).
- Tudo cabe em 12 m no comprimento e em 6 m na largura. Se a borda estiver mais perto, o avanço para nela.
- **E_AREA, por onde se escapa.** O raio é 2.2 na fase 1 e 2.4 na fase 2. Com o inimigo no meio da largura, sobram 0.8 m de cada lado na fase 1 e 0.6 m na fase 2. Fora do meio, um dos lados pode fechar, mas o outro tem sempre 3 m ou mais: **há saída pela largura em qualquer posição**. Pelo comprimento, do centro do piso, são 6 m para cada lado.
  - Correndo do centro do círculo: 2.4 / 5.5 = 436 ms, mais 100 da rampa, contra 850 ms de sinal.
  - Esquivando: 2.6 m passam do raio de 2.4 mesmo saindo do centro.
  - Encostada numa borda, com o inimigo a 1.6 m de frente: sair ao longo da borda. São √(2.4² - 1.6²) = 1.79 m, ou 425 ms correndo, com a rampa; uma esquiva basta.
  - Num canto, com o inimigo a 1.6 m na diagonal: são 1.13 + 2.12 = 3.25 m ao longo da borda. Correndo, 691 ms com a rampa, contra os 850; esquivando e depois correndo, 400 + 118 = 518 ms.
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

Só o lado da heroína, contra alvo parado, com todo comando no primeiro instante permitido e todo acerto valendo. É teto de projeto, não medição. Todos os tempos já somam o hitstop e vão até ela poder dar o próximo golpe leve.

### 7.1 Rotas

| rota | sequência | conta_ms | total_ms | acertos | dano | energia | acertos_por_s | dano_por_s |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Base | leve 1, 2, 3, 4 | 395 + 315 + 510 + 850, mais 330 | 2400 | 6 | 56 | 8 | 2.5 | 23.3 |
| Martelo | leve 1, 2, 3, 4, pesado | 395 + 315 + 510 + 700 + 750, mais 440 | 3110 | 9 | 126 | -22 | 2.9 | 40.5 |
| Subida | leve 1, 2, 3, lançador, aéreo 1, aéreo 2, descida | 395 + 315 + 370 + 300 + 260 + 280 + 500, mais 460 | 2880 | 13 | 106 | 15 | 4.5 | 36.8 |
| Tempestade | Subida, com explosão na descida | 1920 + 330 + 1800, mais 680 | 4730 | 20 | 366 | -85 | 4.2 | 77.4 |

**Três versões:** a primeira, a de vários acertos e a atual, no ritmo do clipe

| rota | total_ms | acertos_por_s | dano_por_s |
| --- | --- | --- | --- |
| Base | 1520 → 1520 → 2400 | 2.6 → 4.6 → 2.5 | 36.8 → 36.8 → 23.3 |
| Martelo | 2110 → 2250 → 3110 | 2.4 → 4.4 → 2.9 | 45.5 → 56.0 → 40.5 |
| Subida | 2400 → 2470 → 2880 | 2.9 → 5.3 → 4.5 | 39.2 → 42.9 → 36.8 |
| Tempestade | 4250 → 4320 → 4730 | 2.4 → 4.6 → 4.2 | 52.7 → 84.7 → 77.4 |

- **O que mudou de dano:** `H_HEAVY` de 40 para 70, `H_SLAM` de 24 para 36, `H_ULT` de 130 para 260. Leves, lançador e aéreos mantêm o total e dividem entre os acertos.
- **Cadência dos leves:** o combo dura mais, para casar com o clipe. A rapidez vem do corte de 1 a 2 quadros e da pausa depois dele, não de apertar os golpes. São 1.67 golpes por segundo; a Augusta faz os quatro dela em cerca de 3.3 s, ou 1.2 (`Docs/animation/referencia-combo.md`). Com hitstop, os golpes duram 445, 365, 610 e 980 ms.
- **O preço:** 2.5 acertos por segundo, abaixo dos 3.6 a 4.5 de quem bate várias vezes, e 37% menos dano por segundo. O dano por golpe não mudou, porque a vida do alvo de treino ainda não conta.
- **Por que `H_ULT` dobrou:** com 130, na cadência antiga, ela rendia só 52 de dano a mais que bater com leves no mesmo tempo. Agora rende 213.
- **70 a 140 ms a mais** da primeira para a segunda versão, nas rotas com cancelamento: é o preço de o cancelamento abrir depois do último acerto.

**Conferência com as regras de altura:** os totais não mudam.
- **Martelo** (3110 ms, 9, 126): tudo no chão. O alvo está a 1.75 m no contato do pesado e a cerca de 2.4 m no último raio, que alcança 3.4.
- **Subida** (2880 ms, 13, 106): contando do lançamento, sem hitstop, `H_LAUNCH` 2 sai em 70 ms, `H_AIR_1` em 250 e 320, `H_AIR_2` em 520, 580 e 640. Os dois sobem na mesma curva, então a diferença de altura é 0. A descida começa em 770 e o contato vem em 890, antes dos 1200; a onda o pega no chão, a cerca de 1.8 m, com alcance de 3.0.
- **Tempestade** (4730 ms, 20, 366): `H_ULT` começa 90 ms depois do contato da descida, com ela no chão. O primeiro acerto vem 610 ms depois desse contato, quando `launched_levanta` (500) já acabou, com o alvo a cerca de 2.6 m e alcance de 4.0.
- **Avanço até o alvo:** só muda a posição; contatos, cancelamentos e totais ficam iguais.
- **Condições:** começar a até `avanco_limite` do alvo, alvo sem imunidade, 30 de energia para o pesado e 100 para a explosão.

### 7.2 Energia e ciclo
- Alternando Subida e Base, por causa de `lancamento_imunidade`: 23 de energia e 162 de dano a cada 5280 ms.
- Quatro voltas (92) mais uma Subida (15) enchem o núcleo. Ciclo com a explosão no fim: 4 × 5280 + 4730 = 25.9 s e 4 × 162 + 366 = 1014 de dano. São **39 de dano por segundo**.
- Teto contra os 2100 de vida: 54 s assim, 90 s só com leves.

### 7.3 A refazer quando o inimigo voltar a atacar
Dependem do tempo que ele obriga a defender e saíram daqui: perfis do iniciante e do bom, duração de 120 a 180 s, uso de aparo e contra-ataque, e `vida_inimigo`. O limite de 90 s para o jogador bom também.

### 7.4 Sobrevivência (critério 13)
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
- Quantos ataques o iniciante enfrenta e com quanta vida vence: **a refazer**, junto com 7.3.

## 8. Pendências
1. **50 ms de resposta visível.** A 30 FPS, cada quadro dura 33.3 ms. Um comando logo após a leitura espera até 33.3 ms e só aparece no quadro seguinte: 66.7 ms no pior caso, sem contar tela e controle. O alvo continua 50 ms; o D1 mede.
2. **As contas da seção 7 são teto, sem erro humano.** O D1 deve registrar: acertos por minuto, porcentagem de tempo atacando e defendendo, erros por luta, uso de `H_HEAVY` e `H_ULT`, e duração.
3. **Aparo e esquiva perfeita por comando, com trava contra repetição,** são decisões desta ficha. O DEMO.md diz "golpear no brilho"; aqui o toque no brilho já conta como golpe. Confirmar com o Renan jogando.
4. **Carga do núcleo em `E_PHASE2`** é regra nova, criada para cumprir o critério 11. Confirmar com o Renan.
5. **Câmera lenta só no inimigo.** Se parecer estranho, testar o mundo inteiro mais lento.
6. **Ações sem identificador próprio:** a queda da heroína sem `H_SLAM` e a carga segurada de `H_HEAVY`. A ficha usa o fim da ação aérea e a pose parada em `heavy_carga_min`. Nenhuma ação foi acrescentada à lista.
7. **Ritmo dos leves pelo clipe,** que o Renan ainda não julgou no jogo. Se o combo parecer lento, o primeiro valor a mexer é o contato de `H_LIGHT_4`, de 620 para 515 (clipe a 1.2 vez).
8. **Largura de 6 m** deixa só 0.6 m de cada lado de `E_AREA` da fase 2 quando o inimigo está no meio, e o canto é o pior lugar. Observar no D1.
9. **Giro dentro de `E_COMBO`.** Com a trava de 200 ms, ele gira de 14° a 31° entre golpes. Uma esquiva lateral no primeiro pode tirar a heroína do arco dos seguintes, e a seção 4 pede uma esquiva por golpe. Decidir na fatia B, jogando; o primeiro valor a mexer é a trava só nos golpes 2 e 3.
10. **Acertos extras com 0 de hitstop.** Se parecerem fracos, testar 20 ms só na onda de `H_LIGHT_4`, antes de mexer em qualquer outro.
11. **Densidade do combo leve.** Se ainda parecer ralo, dar um segundo acerto a `H_LIGHT_2`; a cadência fica por último.
12. **Vida do inimigo e duração da luta** foram calculadas com postura e com ataques dele. Refazer quando ele voltar a atacar.
13. **Avanço até o alvo:** criado porque o golpe principal errou no executável. Não há medida na referência. Julgar jogando se 24 m/s parece investida ou teletransporte, se 1.6 m de `parada_distancia` parece uma parede invisível, e se correr para longe e voltar a cada golpe incomoda.
14. **Borda e comprimento do piso.** O alvo encosta na borda em pouco mais de um combo na mesma direção, e ali o clipe anda no lugar. Se incomodar, a saída é um `piso_x` maior, não um empurrão menor.
15. **Hitstop dos golpes fortes.** `H_LIGHT_4` (130) passou de `H_SLAM` (100) e `H_HEAVY` (110). Subir os dois quando entrarem no jogo.
