using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Read-only window on the fight. Events fire inside the simulation step: read, never write back.</summary>
    public interface IFightView
    {
        FighterView Get(FighterId id);
        FightState State { get; }
        int Phase { get; }
        long TimeMs { get; }
        event Action<CombatEvent> ActionStarted, HitLanded, PerfectDodge, Parried, PhaseChanged, Died, CommandRefused, FightReset;
    }

    public interface IEnemyBrain
    {
        void Reset(int seed);
        EnemyIntent Decide(in BrainContext c);
    }

    public interface ICameraRig
    {
        float YawDeg { get; }
        bool IsOnScreen(Vector3 point);
    }

    public interface IFightPresenter
    {
        void Bind(IFightView fight);
        void Present(float dt);
    }

    /// <summary>A presenter that F3 can hide. FightDirector sets it.</summary>
    public interface IFightEffects
    {
        bool Visible { get; set; }
    }
}