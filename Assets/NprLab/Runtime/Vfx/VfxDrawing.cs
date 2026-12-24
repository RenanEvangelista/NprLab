using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Where everything was when a hit landed. Kept, so the drawing does not slide with the bodies.</summary>
    public struct HitPose
    {
        public Vector3 Her, Target, Right, Forward, Axe;
        /// <summary>Real grip and direction of the blade at the contact, when HasBlade.</summary>
        public Vector3 Grip, Blade;
        public bool HasBlade;
        /// <summary>Where the blade pointed a moment before the contact, when HasSwing: arcs and cuts then follow the clip, whatever it is.</summary>
        public Vector3 Before;
        public bool HasSwing;
        public float Floor;
        public int Seed;

        public Vector3 ToWorld(Vector3 v) => Right * v.x + Vector3.up * v.y + Forward * v.z;
    }

    /// <summary>Draws one hit at one drawing of its life. Managed code only: the preview outside Unity runs exactly this.</summary>
    public static class VfxDrawing
    {
        const float AboveFloor = 0.012f;
        const float WidestBurst = 0.24f;                 // radius of a star, share of its distance: right in front of the camera it is drawn smaller

        public static void Draw(InkMesh ink, HitStyle style, in HitPose pose, int drawing, bool muted)
        {
            for (int i = 0; i < style.Marks.Length; i++)
            {
                ref readonly var mark = ref style.Marks[i];
                int k = drawing - mark.Delay;
                if (k >= 0 && k < mark.Life) Draw(ink, mark, pose, k, pose.Seed + i * 17, muted);
            }
        }

        static void Draw(InkMesh ink, in Mark m, in HitPose pose, int k, int seed, bool muted)
        {
            var look = Look(muted && m.Paint == Paint.Hot ? Paint.Flat : m.Paint);
            Vector3 at = At(m.At, pose) + pose.ToWorld(m.Offset), way = pose.ToWorld(m.Way);
            float seconds = k / VfxStyles.DrawingsPerSecond, old = k / (float)m.Life;          // old: 0 at the contact
            switch (m.Shape)
            {
                case Shape.Arc: DrawArc(ink, m, pose, at, k, look); break;

                case Shape.Burst: case Shape.GroundBurst:
                {
                    // solid at the contact, then a hole opens and the outline breaks
                    float size = m.Size * (k == 0 ? 0.92f : 1f + 0.10f * k), hollow = k == 0 ? 0f : k == 1 ? 0.60f : 0.82f, wear = k < 2 ? 0f : 0.34f;
                    if (m.Shape == Shape.Burst) size = Mathf.Min(size, (ink.Eye - at).magnitude * WidestBurst);
                    if (m.Paint == Paint.Scar) { size = m.Size * (k == 0 ? 0.8f : 1f); hollow = 0f; wear = Mathf.Max(0f, old - 0.5f); }      // a stain: it stays and wears off
                    if (m.Shape == Shape.GroundBurst) ink.Burst(at + Vector3.up * AboveFloor, Vector3.right, Vector3.forward, size, m.Count, seed, hollow, wear, 0f, look, m.Pull);
                    else
                    {
                        Vector3 view = (ink.Eye - at).normalized, right = Vector3.Cross(Vector3.up, view).normalized;
                        ink.Burst(at, right, Vector3.Cross(view, right), size, m.Count, seed, hollow, wear, k < 2 ? m.Dots : 0f, look, m.Pull);
                    }
                    break;
                }

                case Shape.Flick:                                              // the tail catches up with the point
                    ink.Flick(at + way * (k * 0.45f), at + way * (1f + k * 0.12f), m.Width * (1f - k * 0.45f), k * 0.15f, look, m.Pull);
                    break;

                case Shape.Sparks:
                {
                    var main = way.normalized;
                    for (int i = 0; i < m.Count; i++)
                    {
                        var stray = new Vector3(InkMesh.Random(seed, i) - 0.5f, InkMesh.Random(seed, i + 40) - 0.5f, InkMesh.Random(seed, i + 80) - 0.5f);
                        var d = (main + stray.normalized * (m.Spread * 1.4f)).normalized;
                        float reach = m.Size * Mathf.Lerp(0.55f, 1f, InkMesh.Random(seed, i + 120)), far = k == 0 ? 0.30f : k == 1 ? 0.72f : 0.95f + 0.1f * k;
                        float length = reach * (k == 0 ? 0.70f : 0.42f / k);
                        var start = at + d * (reach * far) - Vector3.up * (0.5f * m.Fall * seconds * seconds);
                        ink.Flick(start, start + (d - Vector3.up * (m.Fall * seconds * 0.18f)) * length, m.Width * (1f - 0.75f * old), 0f, look, m.Pull);
                    }
                    break;
                }

                case Shape.Lines:                                              // thick end down, point up, all rising
                    for (int i = 0; i < m.Count; i++)
                    {
                        float turn = (i + InkMesh.Random(seed, i)) / m.Count * 2f * Mathf.PI, r = m.Spread * Mathf.Lerp(0.55f, 1f, InkMesh.Random(seed, i + 40));
                        float height = m.Size * Mathf.Lerp(0.45f, 1f, InkMesh.Random(seed, i + 80)), low = k * 0.62f + InkMesh.Random(seed, i + 120) * 0.35f;
                        var foot = at + new Vector3(Mathf.Cos(turn) * r, low, Mathf.Sin(turn) * r);
                        ink.Flick(foot, foot + Vector3.up * (height * (1f - 0.55f * old)), m.Width * (1f - 0.7f * old) * Mathf.Lerp(0.6f, 1.2f, InkMesh.Random(seed, i + 7)), 0f, look, m.Pull);
                    }
                    break;

                case Shape.Bolt:                                               // a new zigzag on each drawing, thinner, letting go of its start
                    ink.Bolt(at + way * (k * 0.22f), at + way, m.Width * (1f - 0.55f * old), m.Spread, m.Count, seed + k * 31, k > 1 ? 0.25f : 0f, false, look, m.Pull);
                    break;

                case Shape.Chips:                                              // thrown up and out, they fall and turn a step per drawing
                    for (int i = 0; i < m.Count; i++)
                    {
                        float turn = (i + InkMesh.Random(seed, i)) / m.Count * 2f * Mathf.PI, high = Mathf.Lerp(0.45f, 1f, InkMesh.Random(seed, i + 40)), wide = m.Spread * Mathf.Lerp(0.5f, 1f, InkMesh.Random(seed, i + 80));
                        float t = seconds + 0.035f, up = m.Size * high * 4f;
                        float height = up * t - 0.5f * m.Fall * t * t;
                        if (height < 0f && k > 1) continue;
                        var p = at + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * (0.15f + wide * t * 4f) + Vector3.up * height;
                        ink.Chip(p, m.Width * Mathf.Lerp(0.5f, 1f, InkMesh.Random(seed, i + 120)) * (1f - 0.4f * old), turn * 3f + k * 1.1f, seed + i, look, m.Pull);
                    }
                    break;

                case Shape.Dust:                                               // a ring of puffs that opens along the floor
                    for (int i = 0; i < m.Count; i++)
                    {
                        float turn = (i + 0.5f * InkMesh.Random(seed, i)) / m.Count * 2f * Mathf.PI, big = Mathf.Lerp(0.6f, 1f, InkMesh.Random(seed, i + 40));
                        float far = m.Spread * (k == 0 ? 0.45f : 1f - 0.45f / (k + 0.6f)) * Mathf.Lerp(0.8f, 1.1f, InkMesh.Random(seed, i + 80));
                        var foot = at + new Vector3(Mathf.Cos(turn) * far, 0.02f + 0.03f * k, Mathf.Sin(turn) * far);
                        ink.Puff(foot, m.Size * big * (k == 0 ? 0.6f : 1f + 0.06f * k), seed + i * 5, Mathf.Clamp01(old * 1.25f - 0.25f), k < 2 ? 0f : 0.42f * old, look, m.Pull);
                    }
                    break;

                case Shape.Cracks:                                             // glow while new, then only ink
                {
                    float fade = m.Life > 6 ? Mathf.Max(0f, old - 0.5f) : k == m.Life - 1 ? 0.35f : 0f;
                    var paint = k < 3 ? look : new InkLook { Line = look.Line, Rim = look.Line, Core = look.Line };
                    for (int i = 0; i < m.Count; i++)
                    {
                        float turn = (i + (InkMesh.Random(seed, i) - 0.5f) * 0.7f) / m.Count * 2f * Mathf.PI, length = m.Size * Mathf.Lerp(0.5f, 1f, InkMesh.Random(seed, i + 40));
                        var d = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                        var start = at + Vector3.up * (AboveFloor * 0.5f) + d * (0.10f * m.Size);
                        ink.Bolt(start, start + d * (length * (k == 0 ? 0.8f : 1f)), m.Width * (1f - 0.35f * old), length * 0.08f, 3, seed + i * 7, fade, true, paint, m.Pull);
                    }
                    break;
                }

                case Shape.FloorBolts:                                         // like Bolt, flat, all around
                    for (int i = 0; i < m.Count; i++)
                    {
                        float turn = (i + (InkMesh.Random(seed, i) - 0.5f) * 0.6f) / m.Count * 2f * Mathf.PI, length = m.Size * Mathf.Lerp(0.6f, 1f, InkMesh.Random(seed, i + 40));
                        var d = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                        var start = at + Vector3.up * AboveFloor + d * (length * 0.22f * k);
                        ink.Bolt(start, at + Vector3.up * AboveFloor + d * (length * (k == 0 ? 0.75f : 1f)), m.Width * (1f - 0.6f * old), length * 0.16f, 5, seed + i * 7 + k * 31, k > 1 ? 0.25f : 0f, true, look, m.Pull);
                    }
                    break;

                case Shape.Column:
                    ink.Column(at, m.Size * (1f + 0.12f * k), m.Width * (k == 0 ? 1f : k == 1 ? 0.72f : 0.40f), seed, k == 0 ? 0f : k == 1 ? 0.35f : 0.6f, k < 2 ? 0f : 0.35f, look, m.Pull);
                    break;
                case Shape.Wave:                                               // stands at the full radius on its last drawings
                {
                    float grown = m.Life > 1 ? Mathf.Min(1f, 0.55f + 0.56f * k / (m.Life - 1f)) : 1f;
                    ink.Wave(at + Vector3.up * AboveFloor, m.Size * grown, m.Width * (1f - 0.5f * old), m.Spread * (1f - 0.3f * old), seed, 0.16f * k, look, m.Pull);
                    break;
                }
            }
        }

        static void DrawArc(InkMesh ink, in Mark m, in HitPose pose, Vector3 grip, int k, in InkLook look)
        {
            var blade = pose.ToWorld(m.Blade).normalized;
            if (m.At == Place.Grip && pose.HasBlade && Vector3.Angle(pose.Blade, blade) <= VfxStyles.BladeTolerance) { blade = pose.Blade; grip = pose.Grip; }
            var from = pose.ToWorld(m.From);
            if (m.At == Place.Grip && pose.HasSwing) { blade = pose.Blade; grip = pose.Grip; from = pose.Before; }
            var axis = ArcPlane.Open(Vector3.Cross(blade, from).normalized, blade, ink.Eye - grip, VfxStyles.ArcOpening);
            if (m.Sweep >= 360f)
                ink.Arc(grip, blade, axis, m.Size * (1f + 0.10f * k), m.Width * (1f - 0.35f * k), 0f, 360f, k == 0 ? 0f : 0.10f + 0.20f * k, m.Filled && k == 0, look, m.Pull);
            // contact: the whole path. Then the tail lets go, the point runs on, and the brush dries
            else if (k == 0) ink.Arc(grip, blade, axis, m.Size, m.Width, 0f, m.Sweep, 0f, m.Filled, look, m.Pull);
            else if (k == 1) ink.Arc(grip, blade, axis, m.Size * 1.02f, m.Width * 0.66f, m.Lead, m.Sweep * 0.55f, 0.10f, m.Filled, look, m.Pull);
            else ink.Arc(grip, blade, axis, m.Size * 1.04f, m.Width * (k == 2 ? 0.30f : 0.16f), m.Lead * (1f + 0.2f * k), m.Sweep * (k == 2 ? 0.12f : 0f), 0.30f, false, look, m.Pull);
        }

        static Vector3 At(Place place, in HitPose pose)
        {
            switch (place)
            {
                case Place.Middle: return pose.Her + Vector3.up * VfxStyles.WaistHeight;
                case Place.Contact: return pose.Target - pose.Forward * VfxStyles.ContactGap + Vector3.up * VfxStyles.ContactHeight;
                case Place.Target: return pose.Target;
                case Place.Ground: return new Vector3(pose.Target.x, pose.Floor, pose.Target.z);
                case Place.HerGround: return new Vector3(pose.Her.x, pose.Floor, pose.Her.z);
                case Place.Axe: return pose.Axe;
                case Place.UnderAxe: return new Vector3(pose.Axe.x, pose.Floor, pose.Axe.z);
                default: return pose.Her;                                      // Grip: the offset is the grip in the contact pose
            }
        }

        static InkLook Look(Paint paint) =>
            paint == Paint.Flat ? InkLook.Flat : paint == Paint.Cool ? InkLook.Cool : paint == Paint.Crack ? InkLook.Crack : paint == Paint.Dead ? InkLook.Dead :
            paint == Paint.Scar ? InkLook.Scar : paint == Paint.Dust ? InkLook.Dust : paint == Paint.Stone ? InkLook.Stone : InkLook.Hot;

        /// <summary>
        /// Electricity of the axe, in its own space: y along the handle, the head at the origin. ready: the ultimate can be used. charge: 0, or how far H_HEAVY
        /// has gathered, 1 to ChargeLevels. The two never look alike: a closed ring is a promise, lightning is a blow on its way.
        /// </summary>
        public static void DrawAxe(InkMesh ink, bool ready, int charge, int drawing)
        {
            var view = ink.Eye.normalized;
            var right = Vector3.Cross(Vector3.up, view).normalized;
            var up = Vector3.Cross(view, right);
            if (ready)
            {
                // the gap of the ring runs round it, and the star beats with the drawings
                float gap = drawing * 40f * Mathf.Deg2Rad;
                ink.Arc(Vector3.zero, right * Mathf.Cos(gap) + up * Mathf.Sin(gap), view, 0.40f, 0.085f, 0f, 330f, 0f, false, InkLook.Cool, 0.12f);
                if (charge == 0) ink.Burst(Vector3.zero, right, up, (drawing & 1) == 0 ? 0.25f : 0.20f, 4, 5, 0f, 0f, 0f, InkLook.Hot, 0.3f);
            }
            if (charge <= 0) return;
            float grown = charge / (float)VfxStyles.ChargeLevels;
            int bolts = 1 + charge;
            for (int i = 0; i < bolts; i++)
            {
                int seed = drawing * 13 + i * 101;
                float turn = (i + 0.8f * InkMesh.Random(seed, 1)) / bolts * 2f * Mathf.PI, reach = Mathf.Lerp(0.22f, 0.72f, grown) * Mathf.Lerp(0.7f, 1f, InkMesh.Random(seed, 2));
                var d = right * Mathf.Cos(turn) + up * Mathf.Sin(turn) + view * (0.5f * (InkMesh.Random(seed, 3) - 0.5f));
                ink.Bolt(d * 0.08f, d * (0.08f + reach), Mathf.Lerp(0.07f, 0.17f, grown), 0.10f, 3, seed, 0f, false, InkLook.Hot, 0.12f);
            }
            if (charge < 3) return;
            ink.Burst(Vector3.zero, right, up, Mathf.Lerp(0.10f, 0.30f, grown) * ((drawing & 1) == 0 ? 1f : 0.8f), 7, drawing, 0f, 0f, 0f, InkLook.Hot, 0.3f);
        }
    }
}