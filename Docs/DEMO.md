# Demo jogável: plano

Pedido do Renan em 23/12/2026: uma demo simples e jogável, com uma heroína original e **um** inimigo, combate frenético no estilo de Wuthering Waves e o visual Verse já aprovado.
A complexidade está na pipeline gráfica e no acabamento, não na quantidade de conteúdo.

Este arquivo manda no **escopo**. `Docs/DESIGN.md` continua mandando em técnica de render, orçamento e rubrica visual.
Números marcados com (inicial) são ponto de partida para ajuste, não medições.

## A experiência
Uma luta de 2 a 3 minutos no telhado ao pôr do sol: começar, lutar, vencer ou perder, tentar de novo em menos de 3 segundos.

**Fora do escopo:** troca de personagens, segundo inimigo, exploração, inventário, progressão, história, multijogador. Ideia nova entra em "Depois da demo", no fim deste arquivo.

## Heroína
Original. A Bowa, de *To Be Hero X*, é inspiração de **energia e arquétipo**: mulher ágil com um machado grande e elétrico.

**Direção definida pelo Renan em 23/12/2026**, com concept feito por ele: `Docs/concepts/heroina_escolhida.webp` (corpo, costas, silhueta e machado) e `Docs/concepts/heroina_escolhida_rosto.webp`. São a referência de desenho para malha, cor e animação.
- **Figura:** cyberpunk, atlética, cintura marcada. Cabelo preto longo e solto, com tranças finas de contas magenta. Rosto descoberto, olhar firme, linhas finas de implante na pele, brincos metálicos claros.
- **Roupa:** casaco roxo comprido, com fenda atrás, gola alta e forro magenta aceso. Por baixo, traje preto com recortes no decote e na cintura, cintos e correias, joelheiras, botas altas roxas de sola acesa e luvas sem dedos. Mochila pequena nas costas.
- **Cores:** roxo e preto na roupa, magenta no que acende, vermelho-alaranjado só no machado.

Regras de desenho:
- Não copiar da Bowa: nome, rosto, penteado, roupa, símbolos nem o desenho exato do machado. Se alguém reconhecer a Bowa pela silhueta, o desenho volta.
- **Continua proibido:** elmo pontudo com asas que cobre os olhos, top com ornamento de luas crescentes, saia longa aberta em painéis, manoplas em lâmina, e estrela ou faixa com espinhos no machado.
- **Permitido por escolha do Renan:** paleta roxo e preto e dois gumes curvos. O casaco comprido com fenda faz parte do concept e não é a saia da lista.
- As imagens antigas da Bowa saíram do projeto. A pasta `Docs/Refs/bowa/` guarda hoje os originais do concept do Renan, apesar do nome.
- O que aproveitamos: postura contida de quem não precisa provar nada, arma quase do tamanho dela, formas pontudas contra pele lisa, poucas cores chapadas.
- As imagens da Bowa servem só para olhar. Nunca enviar a gerador de imagem ou de 3D, nem usar o nome dela em prompt.
- Leitura em um segundo: silhueta própria, contraste entre corpo leve e arma pesada, um acento de cor que só ela e o machado usam.
- Adulta, com roupa de combate prática.
- Rosto legível: o rosto escuro do herói atual é um defeito conhecido e não pode se repetir.
- Partes que se movem (cabelo, tecido) ajudam a mostrar velocidade.

**Machado:** segue o concept. Dois gumes opostos em arco, de metal claro, presos por hastes a um centro roxo-escuro com núcleo magenta em losango; ponta de lança no topo. Encaixe vermelho-alaranjado, cabo longo e escuro, ponteira metálica. O núcleo e os raios acendem conforme a energia. O arco do golpe é uma forma desenhada, como o `SwordSmear` atual.

## Combate
O que trazemos de Wuthering Waves, adaptado a uma só personagem:

| Sistema | Regra na demo |
| --- | --- |
| Combo leve | 4 golpes, com mais acertos no fim; cada um cancela em esquiva ou habilidade. Correr ou esquivar não reinicia o combo na hora |
| Golpe pesado | Segurar e soltar; gasta energia, causa muito dano e empurra |
| Ataque aéreo | Lançador, 2 golpes no ar, descida com impacto |
| Energia e explosão | Acertos enchem o núcleo; cheio, libera o ataque final |
| Esquiva perfeita (**suspensa**) | Esquivar no último instante desacelera o tempo e abre contra-ataque |
| Aparo (**suspenso**) | Golpear no brilho do ataque inimigo interrompe e deixa o inimigo parado |

**Decisões do Renan em 24/12/2026:** animações rápidas e efeitos de grande impacto, como em Wuthering Waves. A barra que deixava o inimigo vulnerável foi removida. O que está suspenso só volta quando ele liberar.
Intro e Outro Skills dependem de troca de personagem e ficam fora.

**Sensação (inicial):**
- Do comando ao primeiro quadro visível de reação: até 50 ms, medido no jogo.
- Buffer de comando 150 ms, maior só no fim do combo leve; janela de esquiva perfeita 200 ms; aparo 180 ms.
- Hitstop 40 a 60 ms no leve e 90 a 130 ms no pesado, **só no acerto principal** de cada golpe. Os acertos extras não param o jogo.
- "Frenético" vem de cancelar, responder e acertar várias vezes por golpe, não de acelerar tudo. A ação tem de continuar legível.

**Poses em 12/s:** simulação, comando e colisão são contínuos. A troca de ação força pose nova na hora, e o quadro de contato sempre mostra a pose de contato.

## Inimigo
**Hoje é um alvo parado que reage aos golpes**, por decisão do Renan em 24/12/2026. Ataques, IA e segunda fase, descritos abaixo, ficam suspensos até ele liberar.

Um duelista humanoide, com silhueta e cor opostas às da heroína: 4 ataques (rápido, combo, pesado aparável, área) e uma segunda fase com 50% de vida.
Cada ataque tem antecipação legível e um sinal próprio. Ele nunca ataca fora da tela sem aviso.

## Marcos

| Marco | Entrega | Passa quando |
| --- | --- | --- |
| **D0 Conceito** | Ficha de combate com dados de quadro, 3 direções da heroína e do machado, decisão sobre a origem da malha | Renan escolhe uma direção |
| **D1 Caixa cinza** | Luta completa com o herói atual, machado e inimigo provisórios | É divertida sem arte; vence, perde e reinicia; Renan joga e aprova |
| **D2 Heroína na engine** | Malha, rig, mapa de pinceladas e machado, no shader Verse | Crítico visual aprova parada, correndo e golpeando |
| **D3 Animação** | Conjunto completo da heroína e do inimigo | Contato bate com a colisão; sem pés deslizando à vista |
| **D4 Espetáculo** | Luz, efeitos, câmera, som e arena finais | Crítico visual aprova a sequência da luta |
| **D5 Entrega** | Executável, menu, polimento | p99 ≤ 33,33 ms no pior momento da luta, no protocolo completo |

D1 e D2 podem andar juntos. D3 precisa dos dois. **D1 vem antes de investir em arte final**: combate ruim não se conserta com shader.

**Versões jogáveis do D1, em ordem.** O Renan joga e aprova cada uma.

| Versão | O Renan joga | Spec | Situação |
| --- | --- | --- | --- |
| 1 | Combo leve e esquiva contra o alvo parado | `D1-a-nucleo.md` | em andamento |
| 2 | Kit completo de ataque contra o alvo, com a primeira leva de efeitos | `D1-a2-kit-ataque.md` | liberada |
| 3 | Inimigo que ataca, aparo, esquiva perfeita e contra-ataque | `D1-b-respostas.md` | **suspensa** |
| 4 | Luta completa: fase 2, vitória, derrota e reinício | `D1-c-luta-completa.md` | **suspensa** |

O D1 só fecha com a versão 4. Os efeitos da versão 2 são provisórios; os finais continuam no D4.

## Orçamento
Medição curta de 23/12/2026, só indicativa: Verse com p99 de 2,9 ms e GPU em 1,9 ms, com um personagem.
Há folga, mas ela pertence ao pior caso: dois personagens, efeitos cobrindo a tela e som. Nenhum passe de tela cheia novo sem aprovação do `game-director`.

## Ferramentas externas
Liberadas pelo Renan em 23/12/2026, desde que os agents consigam operá-las. Preços e licenças mudam: conferir na página oficial antes de usar.

| Ferramenta | Uso | Situação |
| --- | --- | --- |
| Blender, por script (`blender -b --python`) | Montar, limpar, vestir, riggar, animar e exportar. É o centro do fluxo | Gratuito |
| MPFB / MakeHuman | Corpo feminino base, com proporção e rig | Assets CC0; código GPL |
| Meshy, por API | Malha a partir de conceito próprio, rig e texto para movimento em FBX | Pago; precisa de conta e chave do Renan |
| Quaternius Animation Library 2 | Locomoção e combos de base | CC0 |
| VRoid Studio | Alternativa anime para rosto e cabelo | Gratuito, mas só por interface: exige o Renan ou controle de tela |
| Cascadeur | Ajuste fino de golpes | Versão gratuita não permite uso comercial; só se o Renan contratar |

Malha gerada por IA é matéria-prima, nunca entrega final: passa por limpeza, UV, rig e pinceladas no Blender.
**Chaves de API** ficam em variável de ambiente (`MESHY_API_KEY`), nunca em arquivo, log ou commit. Antes de gastar créditos, informar o custo estimado e respeitar o teto que o Renan definir.

## Riscos
| Risco | Resposta |
| --- | --- |
| Heroína de qualidade sem artista 3D. **É o maior risco** | D0 compara: base CC0 com script, ferramenta de criação de personagem, compra ou contratação. Renan decide |
| Animações de machado: a biblioteca Quaternius 2 é CC0 e tem combos, mas não confirmamos golpes de machado | Conferir a lista no D0; adaptar e ajustar por script |
| Pontilhado, contorno e efeitos juntos escondem a ação | Critério de legibilidade é eliminatório |
| 12 GB de RAM | Uma Unity por vez |

## Donos dos arquivos
Só o dono altera. Quem precisa de mudança em área alheia pede no relatório.

| Área | Dono |
| --- | --- |
| `Docs/DEMO.md`, `Docs/specs/` | game-director |
| `Docs/combat/`, `Assets/NprLab/Data/Combat/` | combat-designer |
| `Runtime/Combat/`, `Runtime/Player/`, `Runtime/UI/`, `PlayMode.cs` | gameplay-engineer |
| `Runtime/Enemy/` | enemy-engineer |
| `Runtime/Animation/`, `ClipPlayer.cs`, `Art/*/Clips/` | animator |
| `Art/Heroine/`, `Art/Enemy/`, `Art/Weapons/`, `Tools/source/` | character-artist |
| `Shaders/`, `*Feature.cs`, `Editor/LabSetup.cs`, `Editor/FightSetup.cs`, `LabController.cs` | graphics-engineer |
| `Art/City/`, `Art/Arena/`, `Runtime/Lighting/` | environment-lighting-artist |
| `Runtime/Vfx/`, `SwordSmear.cs`, `Art/Vfx/`, `Shaders/Vfx/` | vfx-artist |
| `Runtime/Camera/`, `Runtime/Feel/` | camera-feel-designer |
| `Runtime/Audio/`, `Art/Audio/` | audio-designer |
| `Tools/run_lab.ps1`, `LabRunner.cs`, `Runtime/FightRunner.cs`, `Runtime/FightCapture.cs`, `Assets/NprLab/Tests/` | qa-performance |

Caminhos sem raiz ficam em `Assets/NprLab/`. Pastas novas nascem quando a primeira tarefa precisar delas.

## Regras para todos os agents
1. **Uma Unity por vez.** Só usa a Unity quem recebeu "Unity liberada" na tarefa.
2. Uma mudança por vez, com hipótese e critério escritos antes.
3. Não editar a cena à mão nem `Generated/`: a cena nasce do `LabSetup.cs`.
4. Asset externo só com licença conferida na página de origem e registrada em `Docs/LICENSES.md`. Mixamo não entra no repositório.
5. Instalar programa ou pacote, comprar, enviar ao GitHub e apagar trabalho alheio: parar e pedir ao Renan.
6. Relatar o que foi testado e o que não foi. Compilar não é prova de qualidade.
7. Relatório final em até 25 linhas: o que mudou, evidência (caminhos de imagem ou número), o que falta, pedidos a outros donos.

## Depois da demo
(vazio)
