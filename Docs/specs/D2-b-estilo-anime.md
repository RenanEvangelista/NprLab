# D2-B Estilo gráfico do vídeo do Renan

Decisão do Renan em 24/12/2026: para esta demonstração, o visual segue o vídeo que ele pôs em `Docs/Refs/grafico`. Perguntado sobre o que aproveitar do vídeo, respondeu: "apenas o estilo gráfico". Quadros em `Results/estilo_anime/referencia` (fora do Git).
Substitui, nesta demo, o visual Verse e a referência `Docs/approved_frame.png`. O Verse não é apagado: continua no laboratório e como variante da luta.

## Leitura do estilo
| Parte | Como é no vídeo | O que sai do Verse |
| --- | --- | --- |
| Personagem | pintura de anime: 2 a 3 tons por material, com passagem curta e limpa; textura e detalhes do traje visíveis; pele natural; cabelo preto com brilho frio em mechas | rampa de 5 tons coloridos, pinceladas, pontilhado, hachura |
| Contorno | linha fina, escura, de largura quase constante; linhas internas finas | tinta irregular e pesada |
| Luz | principal fria e suave de cima; contraluz fina, azulada ou roxa; o traje, os olhos e o machado emitem roxo e magenta | contraluz laranja larga, sombra violeta |
| Fundo | pintura mais realista, escura, azul-petróleo pouco saturada; névoa e perda de foco com a distância; letreiros pequenos e coloridos | cidade rosa saturada, chapas de cor deslocadas |
| Chão | escuro e molhado, com reflexos verticais borrados das luzes | piso roxo liso |
| Efeitos | energia: núcleo branco, corpo magenta, halo roxo; raios ramificados; fumaça macia; pedras; cúpula translúcida | formas chapadas com borda dura |
| Separação | ela é o que há de mais nítido, contrastado e saturado; o fundo recua | separação por cor e tinta |

Paleta inicial: petróleo `#0f1c26` e `#24424f`, roxo `#4a2a86`, magenta `#d64be8`, halo `#8a3dff`, núcleo `#fff4ff`, neon ciano `#46d6e0`, janela quente `#e0a050`. Medir no vídeo e corrigir.

## Hipótese
Com luz em HDR e brilho (bloom), rampa limpa, linha fina e fundo escuro desfocado, o jogo lê como o vídeo em tempo real, a 1280×720 no notebook, sem trocar a malha.

## Etapa 1: teste de visual (este pedido)
Um quadro parado e uma volta de câmera, na câmera do jogo e em close, antes de mudar o resto.
| Agent | Entrega | Unity |
| --- | --- | --- |
| graphics-engineer | variante nova, separada da Verse: personagem, linha, céu, cidade, chão molhado, névoa, bloom | sim |
| character-artist | textura da heroína e do machado para este estilo, a partir da textura original do modelo dela; máscara do que emite luz | não |
| vfx-artist, só depois do ok do Renan | efeitos luminosos | não |

A arena continua a mesma laje, redesenhada como noite molhada com neon. A rua do vídeo é outra decisão: o Renan pediu só o estilo.

## Critérios visuais
1. Lado a lado com os quadros do vídeo, na mesma distância, lê como o mesmo mundo: nota 3 ou mais em personagem, luz, fundo e cor.
2. Rosto legível e natural em close; cabelo preto; traje com os detalhes do modelo.
3. Nenhum pontilhado, hachura, pincelada ou chapa deslocada na variante nova.
4. A heroína se destaca do fundo a 5 m de costas, inclusive na sombra. O inimigo também, com cor própria.
5. A linha não serrilha nem pisca em movimento.

## Critérios técnicos
1. Troca de estilo por uma chave, com a Verse idêntica à de hoje na captura do laboratório.
2. Executável a 1280×720: p99 ≤ 33,33 ms, com registro do custo de bloom, reflexo e névoa em separado. Meta do conjunto: até 6 ms de GPU a mais que hoje.
3. 0 byte por quadro; 205 testes passando.
4. Reflexo do chão sem segunda câmera completa, a não ser que a medida permita.

## Parada
4 ciclos sem chegar ao critério 1: registrar o motivo e levar opções ao Renan. Pare também se a textura do modelo não sustentar o close: isso é decisão dele.

---

# Etapa 2: efeitos de energia (liberada em 24/12/2026)
O Renan jogou o teste e gostou. Pedido, com as palavras dele: "podemos agora melhorar os efeitos. agora que mudamos os gráficos faz mais sentido efeitos de raios realistas como no vídeo de referência".

**O que se vê no vídeo:** rastro com núcleo quase branco, corpo magenta translúcido com fios por dentro e halo roxo; raios finos e ramificados que correm pelo rastro, pelo machado e pelo chão, mudando de forma a cada um ou dois quadros; faíscas quentes, alaranjadas, só onde a lâmina bate; na pancada, cúpula translúcida, raios que sobem e se espalham, placas de chão que se erguem, pedras no ar, fumaça cinza macia com luz roxa por dentro; a energia ilumina o chão molhado e ela.

| Vale | Regra |
| --- | --- |
| Força | leve: rastro e poucos raios. Pesado, mergulho e salto final: raios no chão, pedras, fumaça. Cúpula só na pancada mais forte e na ultimate |
| Leitura | rosto dela descoberto; o alvo legível; raio não esconde o golpe |
| Cor | paleta da etapa 1; laranja só nas faíscas de contato |
| Luz | cada impacto ilumina chão, heroína e alvo por instantes |
| Segurança | até 3 clarões por segundo; raios em sequência não acendem a tela |
| Custo | até 3 ms de GPU a mais nos efeitos, 0 byte por quadro, sem pacote novo |
| Verse | os efeitos chapados continuam nela, na tecla F6 |

**Critério visual:** lado a lado com `ref_1` e `ref_4`, lê como a mesma energia. **Critério do Renan, jogando:** parece raio de verdade? Dá força ao golpe?
