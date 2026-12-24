using UnityEngine;

namespace NprLab.Combat
{
    public enum FighterId { Heroine, Enemy }

    public enum FightState { Fighting, Won, Lost }

    /// <summary>What a fighter looks like right now. ActionMs is the fighter's own clock: it stops in hitstop.</summary>
    public struct FighterView
    {
        public ActionId Action;
        public int Hit, ActionMs, Health, Energy;
        public Vector3 Position;
        public float FacingDeg;
        public bool Airborne, Falling, Invulnerable, InHitstop;
    }

    /// <summary>TimeMs is fight time, the same clock as IFightView.TimeMs.</summary>
    public struct CombatEvent
    {
        public FighterId Source, Target;
        public ActionId Action;
        public int Hit, Damage, HitstopMs;
        public long TimeMs;
        public Vector3 Point;
    }

    /// <summary>Move is in world space, length up to 1.</summary>
    public struct FightInput
    {
        public Vector3 Move;
        public bool AttackDown, HeavyDown, HeavyHeld, LaunchDown, DodgeDown, UltDown, RestartDown;
    }

    /// <summary>
    /// TimeMs is the enemy's own clock: it stops in hitstop, so waits counted with it follow the ficha.
    /// CanAct during E_HIT means only that a new attack may interrupt the reaction; moving has to wait.
    /// </summary>
    public struct BrainContext
    {
        public FighterView Self, Target;
        public int Phase;
        public long TimeMs;
        public bool OnScreen, CanAct;
    }

    /// <summary>An attack id starts that attack. E_IDLE or E_MOVE keep moving along Move (world space, length up to 1).</summary>
    public struct EnemyIntent
    {
        public ActionId Action;
        public Vector3 Move;
    }
}