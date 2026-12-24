# Ritmo de referência: Wuthering Waves

Dono: combat-designer. Consulta em 24/12/2026. Serve para copiar **ritmo e princípios**, nunca golpes, poses ou efeitos.

## Medido em fonte
Tempo de cada golpe: [WuWaSim](https://github.com/Philipp-DI/WuWaSim/blob/main/docs/TIMING_MODEL.md), que declara extrair do cliente do jogo, com [os dados aqui](https://raw.githubusercontent.com/Philipp-DI/WuWaSim/main/data/actionable-times.json). Vale até o próximo ataque abrir e já inclui a parada de quem bate. Os nomes saem do código numérico da personagem, que o arquivo não traduz.
Acertos por golpe: multiplicadores em wuthering.gg ([Changli](https://wuthering.gg/characters/changli), [Danjin](https://wuthering.gg/characters/danjin), [Sanhua](https://wuthering.gg/characters/sanhua), [Camellya](https://wuthering.gg/characters/camellya), [Jinhsi](https://wuthering.gg/characters/jinhsi), [Calcharo](https://wuthering.gg/characters/calcharo)).
Golpes/s e acertos/s são contas minhas sobre as duas fontes.

| personagem | arma | golpes | duracao_s | acertos | golpes_por_s | acertos_por_s |
| --- | --- | --- | --- | --- | --- | --- |
| Danjin (1602) | espada | 3 | 1.17 | 3 | 2.56 | 2.6 |
| Changli (1205) | espada | 4 | 2.77 | 12 | 1.44 | 4.3 |
| Sanhua (1102) | espada | 5 | 3.97 | 9 | 1.26 | 2.3 |
| Camellya (1603) | espada | 5 | 4.18 | 15 a 30 | 1.20 | 3.6 a 7.2 |
| Jinhsi (1304) | espadão | 4 | 3.33 | 15 | 1.20 | 4.5 |
| Calcharo (1301) | espadão | 4 | 3.59 | 10 | 1.11 | 2.8 |
| **nossa ficha, antes** | machado | 4 | 1.52 | 4 | **2.63** | **2.6** |

Camellya: quem age assim que pode leva só 5 dos 20 acertos do quarto golpe (WuWaSim).

- **O primeiro golpe é curto e o último é longo:** Danjin 277, 424 e 471 ms; Changli 456, 527, 654 e 1134; Jinhsi 482, 802, 790 e 1253.
- **O primeiro acerto vem cedo:** de 150 a 283 ms no primeiro golpe das seis, com Calcharo em 170 e Jinhsi em 283.
- **Hitstop concentrado** (parada de quem bate, soma do golpe inteiro): Sanhua 57 ms nos golpes 1, 2 e 4, **0 no golpe de 4 acertos** e 159 no último. Jinhsi vai de 81 a 170 e chega a 360 no pesado de 7 acertos.
- **Peso não é atraso:** o espadão da Calcharo acerta em 170 ms; o peso aparece depois, na duração e na parada.
- **Entrada pelo meio do combo:** o contra-ataque de esquiva da Camellya tem os mesmos tempos do golpe 3 dela, e o da Sanhua ocupa a vaga do golpe 2 (WuWaSim).
- **Outras ações entram na sequência:** a habilidade da Calcharo "não interrompe o ciclo de ataque básico", e o pesado da Changli leva ao ataque aéreo 3 (wuthering.gg).
- **Comando adiantado fica guardado** até a janela abrir, e a esquiva não espera essa janela (WuWaSim).

## Relatado por jogadores, sem medição própria
- A esquiva corta o começo e o fim da maioria dos golpes; invulnerabilidade comum de uns 20 quadros, e o texto não diz a taxa ([TapTap](https://www.taptap.cn/moment/586186995710034131)).
- **A esquiva comum não preserva o combo em todas.** Resumos de busca indicam que na Calcharo o avanço reinicia a sequência ([Prydwen](https://www.prydwen.gg/wuthering-waves/characters/calcharo)) e que Encore encadeia 1 a 4 com esquivas no meio ([Game8](https://game8.co/games/Wuthering-Waves/archives/454221)). As duas páginas recusaram a leitura direta: confiança baixa.

## Impressão, sem fonte
- Avanço automático até o alvo, e giro para ele, evitam golpe no vazio e mantêm o fluxo. Não achei distância medida.
- A sensação de frenesi vem de números, faíscas e reações do alvo se sobrepondo, mais do que de apertar rápido.

## Princípios que levamos
1. **Densidade, não pressa.** Já apertamos mais rápido que todas as seis; faltam acertos por golpe.
2. **Crescendo:** poucos acertos no começo, muitos no fim da sequência.
3. **Um acerto carrega o peso.** Só ele tem hitstop; os outros passam por cima, sem travar o ritmo.
4. **Contato cedo, peso depois.** Nenhum comando espera para parecer pesado.
5. **A sequência sobrevive ao movimento.** Correr e esquivar não devolvem a jogadora ao golpe 1. Aqui escolhemos ser mais generosos que a referência.
6. **Cada ação aponta para a próxima**, e o comando adiantado nunca custa um acerto.

## Limites
Não joguei nem medi o jogo; não há vídeo analisado. A extração é de terceiros e muda a cada versão. A arma da nossa heroína é própria: os números servem de faixa, não de meta.
