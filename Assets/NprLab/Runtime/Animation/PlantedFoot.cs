using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Keeps a foot where it landed while the clip has it on the floor, although FightSim moves the body at another pace.
    /// Too far from its place, it takes a short step instead of stretching the leg.
    /// </summary>
    sealed class PlantedFoot
    {
        const float Still = 0.35f, StillTurning = 2.5f, Lifted = 0.035f, Farthest = 0.20f, FarthestTurning = 0.32f, StepSeconds = 0.16f, StepHeight = 0.07f;

        readonly Transform upper, lower, foot, side;
        public readonly Transform Toe;
        readonly float restHeight;
        Vector3 locked, off, stepFrom, lastToe;
        float lastSeconds, step = -1f;
        bool planted, known;

        public bool Stepping => step >= 0f;
        /// <summary>On the floor and not taking a step: the toe must not move.</summary>
        public bool Holds => planted && step < 0f;

        public PlantedFoot(Transform upper, Transform lower, Transform foot, Transform toe, Transform side)
        {
            this.upper = upper; this.lower = lower; this.foot = foot; Toe = toe; this.side = side;
            restHeight = side.InverseTransformPoint(toe.position).y;
        }

        public void Forget() { planted = known = false; off = Vector3.zero; step = -1f; }

        /// <summary>clipToe: the toe in the clip, travel included. A foot that rests there is on the floor. goal: where the clip alone would put it in the world.</summary>
        public void Plant(Vector3 clipToe, Vector3 goal, float seconds, float dt, bool changed, bool free, bool settling, float floor, bool mayStep, bool turning)
        {
            bool rests = clipToe.y < restHeight + Lifted;
            float passed = seconds - lastSeconds;
            if (known && !changed && passed > 1e-4f)
            {
                var d = clipToe - lastToe; d.y = 0f;
                rests &= d.magnitude < (turning ? StillTurning : Still) * passed;
            }
            else if (known && !changed) rests = planted;                       // held by the hitstop, or a loop that went round
            lastToe = clipToe; lastSeconds = seconds; known = true;
            bool late = settling && !planted;                         // while the poses mix, a foot in the air is still on its way: over the floor, not along it
            if (free || late) rests = false;

            Vector3 at = Toe.position;
            float lift = 0f;
            if (rests)
            {
                if (!planted) { locked = at + off; step = -1f; }
                off = locked - at; off.y = 0f;
                if (step < 0f && off.magnitude > (turning ? FarthestTurning : mayStep ? Farthest : Farthest * 2f)) { step = 0f; stepFrom = off; }
                if (step >= 0f)
                {
                    step += dt / StepSeconds;
                    float u = Mathf.Clamp01(step);
                    off = stepFrom * (1f - u * u * (3f - 2f * u)); lift = Mathf.Sin(u * Mathf.PI) * StepHeight;
                    if (step >= 1f) { step = -1f; locked = at; off = Vector3.zero; }
                }
            }
            else { off *= Mathf.Exp(-dt * 16f); step = -1f; }
            planted = rests;
            if (late) { goal.y = at.y; lift = Mathf.Max(0f, Mathf.Min((goal - at).magnitude * 0.3f, 0.12f) - (at.y - floor - restHeight)); }

            lift = Mathf.Max(lift, floor + restHeight - at.y);                 // never under the floor
            if (off.sqrMagnitude < 1e-8f && lift < 1e-4f) return;
            TwoBones.Reach(upper, lower, foot, foot.position + off + Vector3.up * Mathf.Max(lift, 0f), side.right);
        }
    }

    static class TwoBones
    {
        /// <summary>Moves the end of a limb to a point: the joint opens or closes in the plane it already bends in. The end keeps its rotation.</summary>
        public static void Reach(Transform upper, Transform lower, Transform end, Vector3 goal, Vector3 spareAxis)
        {
            var turn = end.rotation;
            Vector3 a = upper.position, b = lower.position, c = end.position, back = a - b, on = c - b;
            float up = back.magnitude, low = on.magnitude, reach = Mathf.Clamp((goal - a).magnitude, Mathf.Abs(up - low) + 0.01f, (up + low) * 0.999f);
            var axis = Vector3.Cross(back, on);
            axis = axis.sqrMagnitude > 1e-8f ? axis.normalized : spareAxis;
            float want = Mathf.Acos(Mathf.Clamp((up * up + low * low - reach * reach) / (2f * up * low), -1f, 1f)) * Mathf.Rad2Deg;
            lower.rotation = Quaternion.AngleAxis(want - Vector3.Angle(back, on), axis) * lower.rotation;
            upper.rotation = Quaternion.FromToRotation(end.position - a, goal - a) * upper.rotation;
            end.rotation = turn;
        }
    }
}
