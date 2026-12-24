# D1 Caixa cinza: visão, contratos e critérios

Critérios congelados em 24/12/2026. Números de combate vêm de `Docs/combat/ficha.md`. "(inicial)" muda só jogando, com registro.
**Não depende** do modelo da heroína (em refino) nem das animações finais: usa o herói atual, nos dois papéis.

## Hipótese
A luta da ficha é divertida mesmo sem arte. Se não for, descobrimos agora, antes de gastar com o D3 e o D4.

## Fatias, em ordem de risco
| Fatia | O Renan joga | Risco que ela derruba |
| --- | --- | --- |
| `D1-a-nucleo.md` (versão 1) | Combo leve e esquiva contra um alvo parado que reage | Comando sem resposta, poses em 12/s ilegíveis, câmera ruim |
| `D1-a2-kit-ataque.md` (versão 2) | Kit completo de ataque contra o alvo, com efeitos de impacto | Ataque sem frenesi, ou efeito que esconde a ação |
| `D1-b-respostas.md` (versão 3, **suspensa**) | Os 4 ataques do inimigo, aparo, esquiva perfeita e contra-ataque | Defesa que não vira ataque |
| `D1-c-luta-completa.md` (versão 4, **suspensa**) | Fase 2, vitória, derrota e reinício | Luta longa, curta ou sem ritmo |

A versão 2 foi adiantada pelo Renan: o trabalho começa já, e o que ele apontar na versão 1 entra antes da integração. As versões 3 e 4 só começam quando ele liberar.

**Emenda de 24/12/2026, por decisão do Renan:** inimigo parado como alvo; barra de vulnerabilidade do inimigo removida dos contratos e do critério 2; ataques do inimigo e defesas suspensos. As regras abaixo sobre eles ficam guardadas para as versões 3 e 4.

## Contratos (`Runtime/Combat/Contracts/`, namespace `NprLab.Combat`)
O `gameplay-engineer` cria estes tipos primeiro, exatamente assim. Mudança: só ele, avisando no relatório.
```csharp
public enum FighterId { Heroine, Enemy }
public enum ActionId { /* os 29 identificadores da ficha, grafia exata */ }
public enum FightState { Fighting, Won, Lost }
public struct FighterView { public ActionId Action; public int Hit, ActionMs, Health, Energy;   // versão 2: bool Charging
    public Vector3 Position; public float FacingDeg; public bool Airborne, Falling, Invulnerable, InHitstop; }
public struct CombatEvent { public FighterId Source, Target; public ActionId Action;             // versão 2: int Energy
    public int Hit, Damage, HitstopMs; public long TimeMs; public Vector3 Point; }
public interface IFightView { FighterView Get(FighterId id); FightState State { get; } int Phase { get; } long TimeMs { get; }
    event Action<CombatEvent> ActionStarted, HitLanded, PerfectDodge, Parried, PhaseChanged, Died, CommandRefused, FightReset; }
public struct FightInput { public Vector3 Move; public bool AttackDown, HeavyDown, HeavyHeld, LaunchDown, DodgeDown, UltDown, RestartDown; }
public struct BrainContext { public FighterView Self, Target; public int Phase; public long TimeMs; public bool OnScreen, CanAct; }
public struct EnemyIntent { public ActionId Action; public Vector3 Move; }
public interface IEnemyBrain { void Reset(int seed); EnemyIntent Decide(in BrainContext c); }
public interface ICameraRig { float YawDeg { get; } bool IsOnScreen(Vector3 point); }
public interface IFightPresenter { void Bind(IFightView fight); void Present(float dt); }
```
| Quem | Escreve | Lê |
| --- | --- | --- |
| combat-designer | `Data/Combat/fight.json`: as tabelas 1, 2, 3 e 5, com os mesmos nomes de campo; `n/a` vira -1 | ficha |
| gameplay-engineer | Contratos, `FightSim` (regras puras, sem `MonoBehaviour`), `FightDirector`, comandos e HUD | `fight.json`, `IEnemyBrain`, `ICameraRig` |
| enemy-engineer | `Runtime/Enemy/`: `EnemyBrain`, só decisão. Quem executa golpe, dano e reação é o `FightSim` | `BrainContext` |
| animator | `Runtime/Animation/FighterAnimator`, `ClipPlayer.cs`, poses e sinais provisórios | `IFightView` |
| camera-feel-designer | `Runtime/Camera/FightCamera` (`ICameraRig` e `IFightPresenter`), `Runtime/Feel/` | `IFightView` |
| vfx-artist (versão 2) | `Runtime/Vfx/FightVfx` (`IFightPresenter`), `Shaders/Vfx/`, `SwordSmear.cs` | `IFightView` |
| graphics-engineer | `LabSetup.cs` e `FightSetup.cs`: cena, materiais, executável da luta | tipos acima |
| qa-performance | `Assets/NprLab/Tests/`, `Runtime/FightRunner.cs` (roteiro e medição) e `Runtime/FightCapture.cs` (imagens) | tudo |

**Regras do contrato**
- `FightSim` avança em passos fixos de 5 ms, com relógio por lutador em microssegundos inteiros, para a câmera lenta de 25% ser exata. Hitstop para o relógio dos dois. Mesma semente e mesmos comandos dão a mesma luta.
- Ordem do quadro, dada pelo `FightDirector`: comandos, simulação, animação, câmera, HUD, `LabController.UpdateFrame()`. Quem apresenta nunca altera a simulação.
- A animação segue `ActionMs`; não tem relógio próprio. A pose muda na hora em `ActionStarted`, e o contato força a pose de contato.
- `Decide` é chamado a cada 100 ms, só com `CanAct`. Ataque fora da tela segue a ficha.
- Acerto no D1 é por distância e arco, como na ficha: vale do `contato_ms` ao fim do ativo, uma vez por golpe. Varredura da lâmina fica para o D3, com armas finais.
- Sem alocação por quadro durante a luta.

## Decisões
- **Clipes:** a fatia A usa só `Idle`, `Walk`, `Run` e `Slash`. O `Slash` é remapeado no tempo para o contato cair no `contato_ms`; assim o arco atual do `SwordSmear` também funciona. O resto são poses por código (inclinar, girar, agachar). Clipe externo só a partir da fatia B, se as poses não distinguirem os sinais, e só de fonte CC0 do levantamento. O **animator** registra em `Docs/LICENSES.md` antes de importar; no D1 só ele altera esse arquivo.
- **Arma do inimigo:** espada longa, de uma mão. A mão esquerda entra no cabo **só** em `E_HEAVY`. Isso mantém o sinal da ficha e os vereditos do levantamento, contrasta com o machado de duas mãos e aproveita a espada do herói atual.
- **Machado provisório:** duas placas simples presas à ponta da espada do herói. Nada do modelo novo.
- **Queda sem `H_SLAM`:** não ganha identificador. É `Falling` = verdadeiro: 300 ms, com esquiva permitida, como na ficha. Ao tocar o chão vai direto a `H_IDLE` ou `H_RUN`, sem trava. A pose de aterrissar é só visual.
- **Arena:** o piso desenhado já vai de z = -3,2 a +9,6 m; os 4,8 m são limite de código. A área jogável passa a **12 × 6 m**: x de -6 a 6, z de -1,5 a 4,5. Isso livra os caixotes e alivia `E_AREA`. A câmera continua entre 145° e 245°, com a cidade ao fundo. Arena em 360° e cenário novo ficam para o D4.
- **Comandos:** o projeto usa o Input Manager antigo, e o Input System não está instalado. O D1 fica no antigo, com os botões da ficha: teclado e mouse na fatia A, controle na B. A leitura fica numa classe só, para trocar depois sem mexer nas regras.
- **Laboratório intacto:** a luta é a cena `Generated/Fight.unity` e o executável `Builds/Fight/NprLabLuta.exe`, criados pelo `LabSetup.cs`. `Lab.unity`, `Builds/Release` e `run_lab.ps1` continuam iguais.
- **Testes:** o Test Framework já vem com o URP; nada a instalar. Testes EditMode em `Assets/NprLab/Tests/`.

## Critérios do marco (conferidos ao fim da fatia C)
| # | Critério | Como se confere |
| --- | --- | --- |
| 1 | `fight.json` igual às tabelas da ficha, sem divergência | Teste que lê os dois |
| 2 | Janelas, cancelamentos, energia, buffer e prioridade seguem a ficha, com erro de até 5 ms | Testes EditMode |
| 3 | 100 lutas simuladas terminam, sem estado travado por mais de 5 s | Teste com semente |
| 4 | Resposta do comando à primeira pose nova: p95 ≤ 50 ms. Medir a 30 e a 60 FPS e registrar os dois; se falhar, não afrouxar | `FightRunner` |
| 5 | Contato exibido até 1 quadro depois do contato simulado | Captura e log |
| 6 | Vence, perde e reinicia; controle de volta em menos de 3 s | Log |
| 7 | p99 ≤ 33,33 ms no executável da luta, em roteiro fixo, no protocolo completo | `metrics.json` |
| 8 | O laboratório passa em `run_lab.ps1 -Quick`, com teste parado "pass" | Resultado |
| 9 | É divertido sem arte | **Só o Renan, jogando** |

**Orçamento:** simulação e IA até 1 ms de CPU por quadro (inicial); dois personagens até 4,5 ms de GPU (`Docs/DESIGN.md`). Nenhum passe de tela cheia novo.

## Condição de parada
Depois de 4 ciclos numa fatia, ou se o Renan jogar a fatia A duas vezes e o combo ainda não agradar, parar e rever a ficha antes de seguir. Critério impossível se declara, não se afrouxa.

## Fora do D1
Modelo e animações finais, som além de bipes provisórios, efeitos finais (a versão 2 traz só a primeira leva), arena nova, menu, física de tecido e qualquer item fora do `Docs/DEMO.md`.
