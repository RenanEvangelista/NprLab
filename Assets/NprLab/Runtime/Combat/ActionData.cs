using System;

namespace NprLab.Combat
{
    /// <summary>One row of the action tables. Times are microseconds from the start of the action, not of the row.</summary>
    public struct ActionLine
    {
        public int Hit, Damage, Energy;
        public long StartUs, ActiveUs, ContactUs, ActiveEndUs, EndUs, InvulnerableEndUs, HitstopUs;
        public float Reach, Advance, Push, HalfArc;
        public bool Strikes => ContactUs >= 0;
    }

    /// <summary>One action with all its strikes. Idle and run are continuous: no lines and no end.</summary>
    public sealed class ActionData
    {
        public const long Endless = long.MaxValue;
        public ActionLine[] Lines = Array.Empty<ActionLine>();
        public long DurationUs = Endless;
        /// <summary>End of the last active window: until here an enemy attack cannot be interrupted by common hits.</summary>
        public long ArmorEndUs;
        /// <summary>Enemy attacks only; -1 when n/a.</summary>
        public float UseDistance = -1f;
        public int WaitMs = -1;
    }
}
