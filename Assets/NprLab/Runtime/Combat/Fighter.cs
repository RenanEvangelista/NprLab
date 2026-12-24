using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>State of one fighter inside FightSim. Its clock is separate, so hitstop and slow motion act per fighter.</summary>
    sealed class Fighter
    {
        public readonly FighterId Id;
        public ActionId Action;
        public ActionData Data;
        public int Line, Health, Energy;
        public long ActionUs, ClockUs, HitstopUs;
        public long BusyUntilUs;              // enemy: end of the attack's recovery, which keeps running under E_HIT
        public int ScalePct = 100;            // slow motion
        public bool OwnHitstop, Frozen;       // Frozen: the clock did not move in the last step
        public uint Landed;                   // one bit per strike, so each strike hits once
        public Vector3 Position, Previous, Heading, PushLeft;
        public float FacingDeg;

        public Fighter(FighterId id) { Id = id; }

        public bool Done => ActionUs >= Data.DurationUs;
        public bool Invulnerable => Data.Lines.Length > 0 && ActionUs < Data.Lines[Line].InvulnerableEndUs;
        public bool Armored => ActionUs < Data.ArmorEndUs;

        public void Spawn(Vector3 position, float facing, int health)
        {
            Position = Previous = position; FacingDeg = facing; Health = health; Energy = 0;
            ClockUs = HitstopUs = BusyUntilUs = 0; ScalePct = 100; OwnHitstop = Frozen = false;
        }

        public void Set(ActionId action, ActionData data)
        {
            Action = action; Data = data; Line = 0; ActionUs = 0; Landed = 0; Heading = PushLeft = Vector3.zero;
        }

        /// <summary>Moves the clock one step and returns how far the action went, in microseconds. Hold stops the action, not the clock.</summary>
        public long Tick(long stepUs, bool hold = false)
        {
            Frozen = HitstopUs > 0;
            if (Frozen) { HitstopUs = System.Math.Max(0, HitstopUs - stepUs); return 0; }
            long delta = stepUs * ScalePct / 100;
            ClockUs += delta;
            if (hold) return 0;
            ActionUs += delta;
            while (Line + 1 < Data.Lines.Length && ActionUs >= Data.Lines[Line].EndUs) Line++;
            return delta;
        }

        public void Face(Vector3 direction, float maxDegrees = 360f)
        {
            if (direction.x * direction.x + direction.z * direction.z < 1e-6f) return;
            FacingDeg = Mathf.MoveTowardsAngle(FacingDeg, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg, maxDegrees);
        }

        public Vector3 Forward => new Vector3(Mathf.Sin(FacingDeg * Mathf.Deg2Rad), 0f, Mathf.Cos(FacingDeg * Mathf.Deg2Rad));
    }
}
