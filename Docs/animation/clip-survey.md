# D0 Animações: levantamento de clipes

Consulta em 23/12/2026. Spec: `Docs/specs/D0-animacoes.md`. Nada foi baixado para o repositório, e nenhum retarget foi testado.

## 1. Resumo
- **Das 30 ações: 3 servem, 23 adaptam, 4 criam.** Heroína: 0, 14 e 4. Inimigo: 3, 9 e 0.
- **Há golpe de machado de duas mãos em fonte CC0 gratuita? De duas mãos, sim; de machado de combate, não.** O Mesh2Motion tem `Two_Handed_Horizontal_Swing`, `Two_Handed_Overhead_Slam` e `Sword_Attack_Air_Vertical`, em corpo adulto e com as duas mãos no cabo. São genéricos e lentos: servem de base, não de entrega.
- O `TreeChopping_Loop` da Quaternius, apesar do nome, é de **uma mão**. Todos os golpes de espada da edição gratuita dela também são.
- **Tamanho do D3: 5 clipes a criar, 34 a adaptar e 3 só de retarget** (seção 5).
- Risco 1: 4 dos 11 golpes da heroína têm base de uma mão. Prender a mão esquerda no cabo muda ombros e tronco, e pode virar "cria".
- Risco 2: contato tardio. As bases de duas mãos batem perto de 470 a 880 ms; o combo leve pede bem menos.
- Risco 3: retarget e origem. Nada foi testado no nosso esqueleto, e a arma do inimigo ainda não está definida.

## 2. Tabela principal
Uma linha e um veredito por ação. Todos os candidatos desta tabela são da **edição gratuita** e **CC0 1.0**.

**Fontes:** [UAL1](https://quaternius.itch.io/universal-animation-library) e [UAL2](https://quaternius.itch.io/universal-animation-library-2) = Quaternius, edição Standard. [M2M](https://github.com/Mesh2Motion/mesh2motion-app) = Mesh2Motion.

**`visto`:** abri o arquivo no Blender 5.3.1 e olhei uma tira de 10 quadros por clipe, com um machado provisório na mão direita. Não assisti em velocidade real.

**Pico:** instante em que a ponta desse machado é mais rápida, com precisão de cerca de 33 ms. É uma estimativa do contato, não uma marcação do autor.

**Regra do veredito:** "adapta" quando pernas, quadril e tronco são aproveitáveis; "cria" quando a pose do corpo também precisa ser nova.

### Heroína
| ID | Clipe candidato | Fonte | Edição | Licença | Mãos | Veredito | Motivo e o que muda | Confiança |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| `H_IDLE` | `Two_Handed_Horizontal_Swing`, só a pose inicial | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | duas | adapta | Boa guarda, mas é pose, não ciclo: acrescentar respiração e o peso da cabeça do machado | visto |
| `H_RUN` | `Polearm_Run` (792 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | duas | adapta | Mãos já no cabo; corpo ereto demais: inclinar, atrasar o machado e acertar a passada com a velocidade | visto |
| `H_LIGHT_1` | `Sword_Regular_A` (433 ms, pico 250) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | **uma** | adapta | Corte de baixo para cima com pose forte; levar a mão esquerda ao cabo (fica a cerca de 30 cm) e encurtar a antecipação | visto |
| `H_LIGHT_2` | `Sword_Regular_B` (533 ms, pico 250) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | **uma** | adapta | Continua o golpe 1; o braço esquerdo abre no fim: refazer braços e acomodação | visto |
| `H_LIGHT_3` | `Two_Handed_Horizontal_Swing` (1625 ms, pico 483) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **duas** | adapta | Mãos já no cabo; cortar a antecipação, aumentar o giro do quadril e encurtar a volta | visto |
| `H_LIGHT_4` | `Sword_Regular_C` (2000 ms, pico 650) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | **uma** | adapta | Salto com golpe descendente, bom final; refazer braços e a entrada, que hoje parte do fim do `Sword_Regular_B` | visto |
| `H_HEAVY` | `Two_Handed_Overhead_Slam` (1792 ms, pico 683) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **duas** | adapta | O recuo entre 400 e 600 ms serve de pose de carga; separar em segurar e soltar, com mais peso | visto |
| `H_LAUNCH` | nenhum; referência: `Golf_Drive` (3317 ms, pico 1483) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **duas** | cria | O golfe sobe a arma com duas mãos, mas tem corpo parado e postura de esporte; o único corte ascendente útil já é o do golpe 1 | visto |
| `H_AIR_1` | nenhum; referência: `Sword_Attack_Air_Vertical` | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **duas** | cria | Não achei golpe horizontal no ar; o vertical já é a base da descida | visto |
| `H_AIR_2` | nenhum; referência: `Staff_Spin` (792 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **uma**, com troca | cria | O giro de bastão é feito parado no chão e a mão esquerda solta; falta corpo no ar | visto |
| `H_SLAM` | `Sword_Attack_Air_Vertical` (4833 ms, pico 883) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **duas** | adapta | Começa no ar com a arma atrás e aterrissa; cortar uns 3,5 s finais e reforçar o impacto. A altura vem do código | visto |
| `H_DODGE` | `Dodge_left`, `Dodge_right`, `Dodge_back` (1000 ms cada) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | nenhuma | adapta | Poses laterais boas; encurtar e prender o machado. **Falta a direção para a frente: criar** | visto |
| `H_COUNTER` | `Sword_Dash` (1567 ms, pico 317) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | **uma** | adapta | Investida baixa e legível; refazer braço esquerdo e cortar a pose final, longa | visto |
| `H_PARRY` | `Weapon_Block` (1875 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | duas | adapta | Cabo acima da cabeça em cerca de 200 ms; falta o tranco do impacto e a saída rápida | visto |
| `H_ULT` | nenhum; referência: `Attack_Jump` (2417 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | **uma** | cria | Assinatura da demo; o salto é genérico e não tem carga elétrica nem pose própria | visto |
| `H_HIT_LIGHT` | `Hit_Chest` (333 ms) | [UAL1](https://quaternius.itch.io/universal-animation-library) | gratuita | CC0 | nenhuma | adapta | Já começa na pose de impacto; prender as mãos ao cabo e voltar para a guarda | visto |
| `H_HIT_HEAVY` | `Hit_Knockback` (833 ms) + `LayToIdle` (1533 ms) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | nenhuma | adapta | As poses de chão são parecidas; unir as duas, resolver o machado na queda e acelerar o levantar | visto |
| `H_DEATH` | `Death_A` (4583 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | nenhuma | adapta | Cai de joelhos e depois de frente; encurtar e soltar o machado | visto |

### Inimigo
Considera uma arma de **uma mão**, como hipótese: o `DEMO.md` só diz "duelista humanoide". Se a arma mudar, estes vereditos mudam.

| ID | Clipe candidato | Fonte | Edição | Licença | Veredito | Motivo e o que muda | Confiança |
| --- | --- | --- | --- | --- | --- | --- | --- |
| `E_IDLE` | `Sword_Idle` (1667 ms, em ciclo) | [UAL1](https://quaternius.itch.io/universal-animation-library) | gratuita | CC0 | serve | Guarda larga de uma mão, diferente da guarda da heroína | visto |
| `E_MOVE` | `Walk`, `Walk_Backwards`, `Strafe_left`, `Strafe_right` | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | adapta | Pernas servem; os braços andam relaxados: aplicar o tronco da guarda e acertar as passadas. | visto |
| `E_FAST` | `Sword_Attack` (1533 ms, pico 383) | [UAL1](https://quaternius.itch.io/universal-animation-library) | gratuita | CC0 | adapta | Arma alta por volta de 340 ms, boa leitura; ajustar o sinal à ficha e encurtar a volta | visto |
| `E_COMBO` | `Sword_Heavy_Combo` (4333 ms, picos por volta de 480, 1130, 1820 e 2600) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | adapta | Longo e com mais golpes do que o pedido: escolher 2 ou 3 e abrir espaço para a esquiva | visto |
| `E_HEAVY` | `Attack_Jump` (2417 ms; desce entre 1070 e 1330) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | adapta | Salto com a arma alta, fácil de reconhecer; criar a pausa do brilho e deixar o contato claro | visto |
| `E_AREA` | `Attack_Ground_Pound` (2958 ms, pico 1550) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | adapta | Soco no chão com os braços abertos; incluir a arma e a volta à guarda, que não existe no clipe | visto |
| `E_PHASE2` | `Power_Burst` (4208 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | adapta | Recolhe e explode, mas é longo e termina em pose aberta: encurtar e voltar à guarda | visto |
| `E_HIT` | `Hit_Chest` (333 ms) | [UAL1](https://quaternius.itch.io/universal-animation-library) | gratuita | CC0 | serve | Curto e já começa no impacto; a volta à guarda fica com a transição do jogo | visto |
| `E_LAUNCHED` | `Hit_Knockback` + `Fall_Tumbling` (1500 ms) + `LayToIdle` | [UAL2](https://quaternius.itch.io/universal-animation-library-2) e [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | adapta | Unir subida, ciclo no ar e levantar; o ciclo gira o corpo inteiro e precisa ser contido | visto |
| `E_PARRIED` | `Idle_Shield_Break` (1067 ms) | [UAL2](https://quaternius.itch.io/universal-animation-library-2) | gratuita | CC0 | adapta | Recuo com o tronco aberto; trocar o braço do escudo pelo da arma, jogada para trás | visto |
| `E_BREAK` | `Kneel` (2917 ms) + `Kneeling Tired` (750 ms, em ciclo) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app) | gratuita | CC0 | adapta | Entrada lenta demais, a pose de joelhos difere entre os dois e falta a saída | visto |
| `E_DEATH` | `Death01` (2400 ms) | [UAL1](https://quaternius.itch.io/universal-animation-library) | gratuita | CC0 | serve | Queda completa de costas; conferir se a arma atravessa o chão | visto |

## 3. Alternativas
Não entram na contagem.

### Gratuitas
| Clipe | Fonte | Licença | Para | Por que não é o principal | Confiança |
| --- | --- | --- | --- | --- | --- |
| `Melee_2H_Attack_Slice` (1100 ms, pico 383), `Melee_2H_Attack_Chop` (1633, pico 817), `Melee_2H_Attack_Spin` (2400), `Melee_2H_Idle` | [KayKit](https://kaylousberg.itch.io/kaykit-character-animations), gratuita | CC0 | golpes e guarda | Duas mãos de verdade, mas corpo infantilizado, de braços curtos e sem dedos: a pegada não sobrevive ao retarget sem ajuste | visto |
| `Dodge_Forward` (400 ms) | [KayKit](https://kaylousberg.itch.io/kaykit-character-animations), gratuita | CC0 | `H_DODGE` | Referência de tempo para a direção que falta | visto |
| `Roll` (1467 ms) | [UAL1](https://quaternius.itch.io/universal-animation-library), gratuita | CC0 | `H_DODGE` | Lento, e anda cerca de 5 m: não cabe nos 4,8 m do piso | visto |
| `Mining` (1458 ms, pico 517), `Chop_Wood` (1625 ms) | [M2M](https://github.com/Mesh2Motion/mesh2motion-app), gratuita | CC0 | `H_HEAVY` | Duas mãos, mas com gesto de trabalho e pernas paradas | visto |

### Pagas, só para informação
Nenhuma ação depende delas. Li os nomes na imagem da página; não vi os clipes.

| Clipe | Fonte | Preço | Licença | Ajudaria em | Confiança |
| --- | --- | --- | --- | --- | --- |
| `Sword_Uppercut_RM` | [UAL2 Source](https://quaternius.itch.io/universal-animation-library-2) | US$ 14,99, pacote inteiro | CC0 | `H_LAUNCH` | lista |
| `Sword_Groundpound_RM` | UAL2 Source | mesmo pacote | CC0 | `H_SLAM`, `E_AREA` | lista |
| `LiftAir_*` (7 clipes: subir, ciclo, golpes no ar, queda) | UAL2 Source | mesmo pacote | CC0 | `E_LAUNCHED` | lista |
| `MonsterTransformation` | UAL2 Source | mesmo pacote | CC0 | `E_PHASE2` | lista |
| Locomoção em 8 direções | [UAL1 Pro](https://quaternius.itch.io/universal-animation-library) | US$ 9,99 | CC0 | `E_MOVE` | lista |

Se o Renan aceitar um gasto, o UAL2 Source é o que mais ajudaria: cobre os pontos fracos do lançador e do inimigo no ar. Pelos nomes, os golpes são de espada, então a adaptação para duas mãos continuaria.

## 4. Fontes
Todas consultadas em 23/12/2026.

| Fonte | Link oficial | Licença | Preço | Formato | Esqueleto |
| --- | --- | --- | --- | --- | --- |
| Projeto | `Assets/NprLab/Art/Hero/mesh.fbx`, `Tools/source/export_hero.py` | própria | sem custo | FBX, 24 quadros/s | Nomes no padrão da Unreal (`hand_r`, `spine_03`) |
| Quaternius UAL1 | [página](https://quaternius.itch.io/universal-animation-library) | CC0, na página e no `License.txt` | Standard grátis (43 clipes no arquivo, com a pose T); Pro US$ 9,99; Source US$ 14,99 (120+) | FBX e GLB; `.blend` só no Source | Humanoide, 65 ossos, com dedos, nomes da Unreal |
| Quaternius UAL2 | [página](https://quaternius.itch.io/universal-animation-library-2) | CC0, na página e no `License.txt` | Standard grátis (43 clipes no arquivo, com a pose T); Source US$ 14,99 (130+) | igual | igual ao UAL1 |
| Mesh2Motion | [repositório](https://github.com/Mesh2Motion/mesh2motion-app), pasta `static/assets/human/animations`, commit `532e247` | CC0 para modelos, rigs e animações (`LICENSE-CC0.MD`); código MIT | grátis, 250 arquivos | GLB, um por clipe | Humanoide, 66 ossos, com dedos, nomes da Unreal |
| KayKit Character Animations 1.1 | [página](https://kaylousberg.itch.io/kaykit-character-animations) | CC0, na página e no `License.txt` | versão gratuita com os clipes; Source com `.blend` de US$ 7,49 a 14,99 (a página se contradiz) | FBX e glTF | Humanoide próprio, 23 ossos, sem dedos |

**Mesh2Motion:** alguns clipes têm o mesmo nome dos da Quaternius e parecem vir de lá. Parte dos modelos de personagem oferecidos no aplicativo pode ter outra licença; usaríamos só as animações. Fixar o commit ao importar.

**Descartada:** [Human Melee Animations FREE](https://kevdev.itch.io/human-melee-animatons-free) anuncia um ataque de duas mãos, com versão feminina, mas a página não declara licença.

### Opções que dependem do Renan
Nenhuma é o único plano de uma ação.

| Opção | Custo | Licença e limite |
| --- | --- | --- |
| [Mixamo](https://helpx.adobe.com/au/creative-cloud/faq/mixamo-faq.html) | grátis, exige conta Adobe | Uso comercial sem royalties. Não entra no repositório (regra do `DEMO.md`). A página principal bloqueou a leitura; li só o resumo da busca |
| [Meshy, texto para movimento](https://docs.meshy.ai/en/api/pricing) | 3 ou 10 créditos por pedido, e a API exige o plano Pro: [R$ 107,90/mês](https://www.meshy.ai/pricing), com 1.000 créditos | No Pro, a tabela diz que o asset é do cliente. Sem chave nem teto definidos |
| [Cascadeur](https://cascadeur.com/plans) | grátis só para uso não comercial | A versão gratuita também não exporta FBX, então não serve ao nosso fluxo |

## 5. Tamanho do D3
Conta em clipes, pois uma ação pode precisar de mais de um. Não é estimativa de prazo.

| Grupo | IDs | Criar | Adaptar | Só retarget |
| --- | --- | --- | --- | --- |
| Heroína, um clipe cada | `H_IDLE`, `H_RUN`, `H_LIGHT_1` a `4`, `H_SLAM`, `H_COUNTER`, `H_PARRY`, `H_HIT_LIGHT`, `H_DEATH` | 0 | 11 | 0 |
| Heroína, dois clipes cada | `H_HEAVY` (segurar, soltar), `H_HIT_HEAVY` (cair, levantar) | 0 | 4 | 0 |
| Esquiva | `H_DODGE` (3 adaptadas, frente criada) | 1 | 3 | 0 |
| Heroína, criação | `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`, `H_ULT` | 4 | 0 | 0 |
| Inimigo, um clipe cada | `E_FAST`, `E_COMBO`, `E_HEAVY`, `E_AREA`, `E_PHASE2`, `E_PARRIED` | 0 | 6 | 0 |
| Inimigo, vários clipes | `E_MOVE` (4), `E_LAUNCHED` (3), `E_BREAK` (3) | 0 | 10 | 0 |
| Inimigo, prontos | `E_IDLE`, `E_HIT`, `E_DEATH` | 0 | 0 | 3 |
| **Total: 42** | 30 | **5** | **34** | **3** |

- **Pior caso:** se as 4 bases de uma mão (`H_LIGHT_1`, `H_LIGHT_2`, `H_LIGHT_4`, `H_COUNTER`) não aceitarem a segunda mão, são 9 a criar e 30 a adaptar.
- **Primeiro teste do D3:** `H_LIGHT_1`. Ele confirma ou derruba essa hipótese com um único clipe.

## 6. Prioridade para o D1
Os clipes atuais são de espada em **uma mão**. As durações abaixo vêm do arquivo, a 24 quadros/s.

| Clipe atual | Duração | Cobre no D1 | Limite |
| --- | --- | --- | --- |
| `Idle` | 1500 ms | `H_IDLE`, `E_IDLE` | Os dois lutadores ficam com a mesma pose |
| `Run` | 667 ms | `H_RUN` | Nenhum para a caixa cinza |
| `Walk` | 1083 ms | `E_MOVE`, para aproximar | Não circula de lado |
| `Slash` | 1292 ms, contato em 417 | `H_HEAVY`, `E_HEAVY` | Lento demais para o combo leve |

Clipes provisórios, nesta ordem:
1. **Sem eles não dá para julgar a luta:** `H_LIGHT_1`, `H_LIGHT_2`, `H_DODGE`, `E_FAST`, `E_HIT`, `H_HIT_LIGHT`.
2. **Fecham as respostas e o combo:** `H_LIGHT_3`, `H_LIGHT_4`, `H_PARRY`, `H_COUNTER`, `E_PARRIED`, `E_COMBO`, `E_AREA`, `E_BREAK`.
3. **Ataque aéreo:** `H_LAUNCH`, `H_AIR_1`, `H_AIR_2`, `H_SLAM`, `E_LAUNCHED`.
4. **Podem começar com pose parada:** `H_ULT`, `E_PHASE2`, `H_HIT_HEAVY`, `H_DEATH`, `E_DEATH`.

Os candidatos gratuitos podem entrar crus como provisórios, mesmo em uma mão, depois de registrados em `Docs/LICENSES.md`.

## 7. Pendências
- **Retarget não testado.** Os nomes de osso da Quaternius e do Mesh2Motion seguem o mesmo padrão do herói atual, mas não comparei a orientação dos ossos. O rig da heroína ainda não existe.
- **Arma do inimigo** a definir. Os vereditos dele supõem uma mão.
- **Possível lacuna na lista de ações:** não há ID para a heroína cair e aterrissar quando `H_AIR_2` não termina em `H_SLAM`. Fica fora da conta do D3.
- **Contato:** os picos são estimativas com um machado provisório. Comparar com a ficha é tarefa do D1.
- **Deslizamento dos pés** não foi medido.
- **Não vistos:** clipes pagos. Dos gratuitos, vi tiras de quadros, não a reprodução em velocidade real.
