using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Practice target: never attacks and stays where it is. Pushed against the border, it walks back to the center once she stops attacking.</summary>
    public sealed class TargetBrain : IEnemyBrain
    {
        const float BorderMargin = 0.3f, Arrived = 0.2f, ClearMargin = 0.4f;
        const long WaitMs = 1000;                        // since her last strike, so it never walks in the middle of a combo

        readonly FightData data;
        bool returning;
        long waitUntilMs;

        public TargetBrain(FightData data) { this.data = data; }

        public void Reset(int seed) { returning = false; waitUntilMs = 0; }

        public EnemyIntent Decide(in BrainContext c)
        {
            var home = new Vector3(0f, 0f, data.FloorCenterZ) - c.Self.Position;
            home.y = 0f;
            if (Mathf.Abs(home.x) > data.FloorHalfX - BorderMargin || Mathf.Abs(home.z) > data.FloorHalfZ - BorderMargin) returning = true;
            else if (home.magnitude < Arrived) returning = false;
            var lines = data.Action(c.Target.Action, 1).Lines;
            if (lines.Length > 0 && lines[0].Strikes) waitUntilMs = c.TimeMs + WaitMs;
            if (!returning || c.TimeMs < waitUntilMs) return new EnemyIntent { Action = ActionId.E_IDLE };

            var move = home.normalized;
            var toTarget = c.Target.Position - c.Self.Position;
            toTarget.y = 0f;
            if (toTarget.magnitude < data.StopDistance + ClearMargin && Vector3.Dot(move, toTarget.normalized) > 0.5f)
            {
                var side = new Vector3(-toTarget.z, 0f, toTarget.x).normalized;      // she is in the way: go around
                move = Vector3.Dot(side, move) < 0f ? -side : side;
            }
            return new EnemyIntent { Action = ActionId.E_MOVE, Move = move };
        }
    }
}
