# D0: de onde virá a malha da heroína

Consulta em 23/12/2026. Preço e licença mudam: conferir de novo antes de pagar. "Ciclo de agent" = gerar, olhar e corrigir uma vez; os números de ciclos são estimativa minha.
"Pinceladas" = `Tools/bake_stroke_map.py`, que funciona em qualquer malha com UV sem sobreposição. O repositório está no GitHub e não confirmei se é público ou privado; isso pesa nas opções 4 e 5.

## Resumo
| | Custo | Pode vender o jogo? | Pode ficar no repositório? | Passos do Renan | Ciclos |
| --- | --- | --- | --- | --- | --- |
| 1. Corpo CC0 + Blender | R$ 0 | Sim | Sim, até público | Aprovar imagens | 6 a 10 |
| 2. Meshy Pro | R$ 107,90/mês | Sim, no plano pago | Sim, a saída é do cliente | Conta, cartão, chave, teto | 5 a 9 |
| 3. VRoid Studio | R$ 0 | Sim, salvo item com regra própria | Não confirmado | Modelar na interface | 4 a 7 |
| 4. Compra pronta | US$ 79,99 (exemplo) | Sim, dentro do jogo | Público: não. Privado: depende da loja | Escolher e comprar | 4 a 8 |
| 5. Artista | US$ 700 a 3.000 (estimativa) | Se o contrato disser | Se o contrato disser | Contratar e revisar | 2 a 4 |

## 1. Corpo CC0 do MakeHuman, com script no Blender
- **Custo:** zero. **Licença:** CC0 para malha, ajustes e rig, com uso livre e redistribuição: [LICENSE.md do MPFB](https://github.com/makehumancommunity/mpfb2/blob/master/LICENSE.md). O código do MPFB é GPL, mas não o usamos.
- **Rig e pinceladas:** já traz esqueleto de jogo com dedos e pesos. O herói atual saiu desta mesma base e passou pelo mapa de pinceladas.
- **Prova já feita:** as imagens 1 a 5 usam este corpo, com pose, mãos fechadas no cabo e roupa por script. A imagem 6 mostra o ponto de partida.
- **Maior risco:** rosto e cabelo com cara de boneco genérico, e roupa sem caimento de perto.
- **Exige do Renan:** só aprovar imagens.

## 2. Meshy, a partir do nosso conceito
- **Custo:** Pro a R$ 107,90/mês, com 1.000 créditos; a página mostrava R$ 53,95/mês em promoção com cobrança anual de R$ 647,40: [preços](https://www.meshy.ai/pricing). A API exige o Pro. Malha com textura 2K custa 30 créditos e rig 5: [créditos](https://docs.meshy.ai/en/api/pricing). São cerca de 28 tentativas por mês.
- **Licença:** no plano pago a saída é do cliente; no gratuito é da Meshy, liberada em CC BY 4.0: [termos, 3.2](https://www.meshy.ai/terms-of-use). Eles também podem treinar com o que enviamos, salvo se recusarmos (2.9).
- **Rig e pinceladas:** tem rig automático, mas a topologia é irregular e precisa de retopologia e UV novas antes das pinceladas.
- **Maior risco:** roupa, cabelo e corpo numa peça só, que rasga em pose extrema de golpe. Não testei: não há chave.
- **Exige do Renan:** conta, pagamento, `MESHY_API_KEY`, teto de gasto e recusar o treino.

## 3. VRoid Studio
- **Custo:** zero, segundo o DEMO.md; não reconfirmei, porque o site recusou o acesso automático (403).
- **Licença:** as [diretrizes oficiais](https://vroid.com/en/studio/guidelines), lidas só por trecho de busca, permitem vender e usar modelos em jogos, salvo item com cláusula própria. Guardar o modelo em repositório público: **não confirmado**.
- **Rig e pinceladas:** exporta VRM humanoide; exige converter e refazer materiais e UV.
- **Maior risco:** rosto e cabelo com a cara conhecida do VRoid, longe do Aranhaverso. A roupa de combate continua por fazer.
- **Exige do Renan:** instalar e modelar na mão, ou liberar o controle da tela.

## 4. Compra de personagem pronta
- **Custo:** exemplo com guerreira de machado, US$ 79,99 mais impostos: [Stylized Warrior Pack 3](https://assetstore.unity.com/packages/3d/characters/humanoids/humans/stylized-warrior-pack-3-female-and-human-elven-warrior-59-308563). Rig humanoide: não confirmado na página.
- **Licença:** a [EULA da Asset Store](https://unity.com/legal/as-terms) permite uso comercial embutido no jogo e proíbe redistribuir o asset; não cita repositório, então público não serve e privado não está confirmado. Na Fab, o [resumo da licença](https://www.fab.com/cla) aceita repositório privado do projeto, também lido só por trecho de busca.
- **Rig e pinceladas:** costuma vir com rig; UV espelhada, comum nesses pacotes, quebra o mapa e teria de ser refeita.
- **Maior risco:** não é original, e o DEMO.md pede heroína original. Trocar cabelo, roupa e machado quase elimina a vantagem.
- **Exige do Renan:** escolher, pagar e decidir a visibilidade do repositório.

## 5. Contratação de artista
- **Custo (estimativa, vista só por trecho de busca):** [Fiverr](https://www.fiverr.com/resources/guides/costs/3d-artist) fala em US$ 45 a 1.260 por trabalho 3D, com modelagem de personagem em média a US$ 106 e hora de US$ 47 a 80. [Upwork](https://www.upwork.com/hire/3d-artists/cost/) mostra US$ 17 a 30/h de mediana e US$ 35 a 60/h em vagas de personagem. Supondo 20 a 50 h, a US$ 35 a 60/h, dá **US$ 700 a 3.000**.
- **Licença:** só o que o contrato disser. Exigir cessão total de direitos, arquivo `.blend` e permissão de publicação.
- **Rig e pinceladas:** pedir por escrito rig humanoide e UV sem sobreposição.
- **Maior risco:** prazo, e entrega fora do estilo ou feita com IA ou peças de terceiros.
- **Exige do Renan:** selecionar, pagar, revisar e responder dúvidas.

## Recomendação: opção 1
Custa zero, a licença é a mais segura, o rig já funciona e o D0 mostrou que o script chega à silhueta e às mãos no cabo. A câmera do jogo fica nas costas, a 3,4 m, onde silhueta e blocos de cor pesam mais que o rosto. O que ela **ainda não provou** é rosto bonito e roupa boa de perto.

**Plano B: Meshy Pro por um mês**, só para as peças que falharem (cabelo, jaqueta ou machado), geradas soltas a partir do nosso conceito e montadas no corpo CC0. O machado gera menos risco: não deforma. Se o problema for o rosto, o plano B não basta: contratar só cabeça e cabelo, com este corpo como base.

**Sinal para trocar no D2:** depois de 2 ciclos completos, se o crítico visual reprovar rosto ou cabelo na câmera de 3,4 m com o shader Verse, ou se a roupa atravessar o corpo em alguma das poses extremas de golpe.
