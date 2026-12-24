using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>One drawn trail: where its width goes and its bands. Metres, degrees, seconds.</summary>
    public sealed class TrailStyle
    {
        public float Width;
        /// <summary>How far the outer edge runs past the tip of the blade.</summary>
        public float Beyond;
        /// <summary>Milliseconds of the action before which the blade only winds up, and after which it only comes back: no trail starts there.</summary>
        public int StartsMs, UntilMs = int.MaxValue;
        /// <summary>The axis the cut turns around, in her space: x right, y up, z towards the opponent. Settles which way round a half turn in one frame went.</summary>
        public Vector3 Turns;
        /// <summary>Longest piece of the path on screen. In a spin the tail keeps running after the head.</summary>
        public float Sweep = 230f;
        /// <summary>The whole body comes down with the blade, in two or three frames. The drawing then follows the metres of the fall as much as the turn of the blade.</summary>
        public bool Falls;
        /// <summary>How fast the width grows from the tail: lower gives a tail with more body.</summary>
        public float Tail = 0.42f;
        /// <summary>Torn like lightning: share of the width that each tooth takes from the inner edges.</summary>
        public float Teeth;
        /// <summary>Metres to go back in the depth test, so both bodies stand in front of the trail. Not close to the floor, which would swallow it.</summary>
        public float Behind;
        /// <summary>Seconds the whole trail stays after the cut.</summary>
        public float Stays = VfxStyles.TrailStays;
        /// <summary>For a blow against the floor: what the floor shows at MissMs of the action when nobody was hit.</summary>
        public HitStyle Miss;
        public int MissMs;
        public Band[] Bands;
    }

    /// <summary>One flat colour of a trail. From and To: share of the width, from the outer edge in. Begins: share of the length, from the tail.</summary>
    public struct Band
    {
        public float From, To, Begins;
        public Color32 Colour;
        /// <summary>The line of the edge: the only one that stays when the trail passes in front of her.</summary>
        public bool Edge;
        /// <summary>Goes first when the ink dries.</summary>
        public bool Wet;
    }

    /// <summary>
    /// The real path of the blade. Every frame notes where the weapon is; the drawing runs through all those places, along circles, so a cut that
    /// crosses half a turn in two frames is still a smooth arc. Managed code only, nothing is allocated after the constructor.
    /// </summary>
    public sealed class BladeTrail
    {
        const int Kept = 64, StepsPerCut = 72;
        const float StepDegrees = 5f, WideStep = 100f, FallStep = 0.15f;

        readonly Vector3[] grip = new Vector3[Kept], way = new Vector3[Kept];
        readonly float[] seconds = new float[Kept];
        bool falls;
        int newest = -1;                                 // goes up for ever; the place in the arrays is newest % Kept
        int first, last;
        Vector3 turns;                                   // of the style, in world space
        float facing;                                    // which side of the turn looks at the camera; 0 not known yet

        /// <summary>The path to draw, from the tail to the head: grip, direction of the blade and share of the way.</summary>
        public readonly Vector3[] Grips = new Vector3[StepsPerCut], Ways = new Vector3[StepsPerCut];
        public readonly float[] Along = new float[StepsPerCut];
        public int Count { get; private set; }
        /// <summary>Degrees of the path to draw.</summary>
        public float Turned { get; private set; }

        /// <summary>From the right grip to the tip.</summary>
        public float Length { get; private set; }
        /// <summary>Metres per second of the tip in the last frame. Her dash along the floor does not count, her fall does.</summary>
        public float Speed { get; private set; }

        public void Forget() { newest = first = last = -1; Speed = 0f; Count = 0; }

        /// <summary>dash: how far her body moved along the floor since the last call.</summary>
        public void Note(Vector3 grip, Vector3 tip, Vector3 dash, float dt)
        {
            if (dt <= 0f) return;
            Length = (tip - grip).magnitude;
            var d = (tip - grip) / Mathf.Max(Length, 1e-4f);
            Speed = newest < 0 ? 0f : (tip - dash - this.grip[newest % Kept] - way[newest % Kept] * Length).magnitude / dt;
            float now = newest < 0 ? 0f : seconds[newest % Kept] + dt;
            newest++;
            this.grip[newest % Kept] = grip; way[newest % Kept] = d; seconds[newest % Kept] = now;
        }

        /// <summary>
        /// The cut starts at the place before this one: that is where the blade left from. A fall has so few frames that the slow one before it counts too,
        /// so its trail always comes from the top.
        /// </summary>
        public void Begin(Vector3 around, bool falls)
        {
            turns = around.normalized; this.falls = falls; first = Mathf.Max(newest - 1, 0); last = newest; facing = 0f;
            for (int back = 0; falls && back < 2 && first > 0 && Has(first - 1) && Travel(first - 1) > FallStep; back++) first--;
        }
        public void Grow() { last = newest; first = Mathf.Max(first, newest - Kept + 3); }

        /// <summary>Where the blade pointed this long ago, but never half a turn away: past that an arc would be drawn on the other side.</summary>
        public Vector3 Before(float ago)
        {
            if (newest < 0) return Vector3.zero;
            var from = way[newest % Kept];
            float turn = 0f;
            for (int i = newest - 1; i > newest - Kept && i >= 0; i--)
            {
                turn += Vector3.Angle(from, way[i % Kept]);
                if (turn > 160f) break;
                from = way[i % Kept];
                if (seconds[newest % Kept] - seconds[i % Kept] >= ago) break;
            }
            return from;
        }

        /// <summary>Fills Grips, Ways and Along with at most this many degrees of the cut, counted back from the head. drop: share of the tail that is gone.</summary>
        public void Build(float sweep, float drop)
        {
            Count = 0; Turned = 0f;
            if (newest < 1 || last <= first) return;
            float whole = 0f;
            int from = last;
            while (from > first && whole < sweep) { from--; whole += Weight(from); }
            if (whole < 1f) return;
            float skip = Mathf.Max(whole - sweep, 0f) + Mathf.Min(whole, sweep) * drop, left = whole - skip, step = Mathf.Max(StepDegrees, left / (StepsPerCut - 2 - (last - from))), gone = 0f;
            for (int i = from; i < last; i++)
            {
                float turn = Weight(i);
                int parts = Mathf.Max(1, Mathf.CeilToInt(turn / step));
                for (int k = i == from ? 0 : 1; k <= parts; k++)
                {
                    float t = k / (float)parts, here = gone + turn * t;
                    if (here < skip - turn / parts || Count == StepsPerCut) continue;
                    if (here < skip) { t += (skip - here) / Mathf.Max(turn, 1e-3f); here = skip; }        // the tail ends between two steps
                    Grips[Count] = GripAt(i, t); Ways[Count] = WayAt(i, t); Along[Count++] = (here - skip) / left;
                }
                gone += turn;
            }
            Turned = left;
        }

        /// <summary>The axis the built path turns around, on the side of the camera. The side only changes when it is clear, so the drawing does not flip.</summary>
        public Vector3 Axis(Vector3 eye)
        {
            var axis = Vector3.zero;
            for (int i = 1; i < Count; i++) axis += Vector3.Cross(Ways[i - 1], Ways[i]);
            axis = axis.normalized;
            float open = Vector3.Dot(axis, (eye - Grips[Count / 2]).normalized);
            if (facing == 0f || Mathf.Abs(open) > 0.2f) facing = open < 0f ? -1f : 1f;
            return axis * facing;
        }

        bool Has(int i) => i >= 0 && i <= newest && i > newest - Kept;

        /// <summary>Metres of the tip from this frame to the next.</summary>
        float Travel(int i) => (grip[(i + 1) % Kept] + way[(i + 1) % Kept] * Length - grip[i % Kept] - way[i % Kept] * Length).magnitude;

        /// <summary>How much of the drawing a step takes: its degrees, and in a fall also the metres of the hand, as the same length on the edge.</summary>
        float Weight(int i)
        {
            float turn = Step(i, out _);
            if (!falls) return turn;
            float fall = (grip[(i + 1) % Kept] - grip[i % Kept]).magnitude / Mathf.Max(Length, 0.1f) * Mathf.Rad2Deg;
            return Mathf.Sqrt(turn * turn + fall * fall);
        }

        Vector3 GripAt(int i, float t)
        {
            Vector3 a = grip[i % Kept], b = grip[(i + 1) % Kept], before = Has(i - 1) ? grip[(i - 1) % Kept] : a, after = Has(i + 2) ? grip[(i + 2) % Kept] : b;
            Vector3 m0 = (b - before) * 0.5f, m1 = (after - a) * 0.5f;
            float t2 = t * t, t3 = t2 * t;
            return a * (2f * t3 - 3f * t2 + 1f) + m0 * (t3 - 2f * t2 + t) + b * (3f * t2 - 2f * t3) + m1 * (t3 - t2);
        }

        /// <summary>Between two frames the blade follows the circle through them and the frame before, and slides to the circle with the frame after.</summary>
        Vector3 WayAt(int i, float t)
        {
            Vector3 a = way[i % Kept], b = way[(i + 1) % Kept], one = default, two = default;
            float turn = Step(i, out var axis);
            if (turn > WideStep) return InkMesh.Turn(a, axis, turn * t).normalized;
            bool back = Has(i - 1) && Circle(way[(i - 1) % Kept], a, b, a, b, t, out one), front = Has(i + 2) && Circle(a, b, way[(i + 2) % Kept], a, b, t, out two);
            if (back && front) return Vector3.Lerp(one, two, t).normalized;
            if (back) return one;
            if (front) return two;
            return InkMesh.Turn(a, axis, turn * t);
        }

        /// <summary>Degrees and axis from one frame to the next. The short way, or the way the cut is known to turn when the blade crossed too much to tell.</summary>
        float Step(int i, out Vector3 axis)
        {
            Vector3 a = way[i % Kept], b = way[(i + 1) % Kept];
            float turn = Vector3.Angle(a, b);
            axis = Vector3.Cross(a, b).normalized;
            if (turn <= WideStep || turn < 170f && Vector3.Dot(axis, turns) > 0.4f) return turn;
            var chord = (b - a).normalized;
            axis = (turns - chord * Vector3.Dot(turns, chord)).normalized;      // the turn around this axis takes a to b exactly
            turn = About(axis, a, b);
            return turn < 0f ? turn + 360f : turn;
        }

        static bool Circle(Vector3 p, Vector3 q, Vector3 r, Vector3 a, Vector3 b, float t, out Vector3 at)
        {
            at = default;
            Vector3 u = q - p, v = r - q, axis = Vector3.Cross(u, v);
            if (u.sqrMagnitude < 0.0025f || v.sqrMagnitude < 0.0025f || axis.sqrMagnitude < 1e-7f) return false;
            axis = axis.normalized;
            float one = About(axis, p, q), two = About(axis, q, r);
            if (one <= 0f || two <= 0f) return false;                          // it turned back, or went more than half a circle: not one circle
            at = InkMesh.Turn(a, axis, About(axis, a, b) * t);
            return true;
        }

        static float About(Vector3 axis, Vector3 from, Vector3 to)
        {
            from -= axis * Vector3.Dot(axis, from); to -= axis * Vector3.Dot(axis, to);
            return Mathf.Atan2(Vector3.Dot(axis, Vector3.Cross(from, to)), Vector3.Dot(from, to)) * Mathf.Rad2Deg;
        }
    }
}
