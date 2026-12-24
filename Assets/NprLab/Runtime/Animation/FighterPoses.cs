using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// One held drawing. Everything is in the fighter's own space: x right, y up, z toward the opponent; metres and degrees.
    /// Turns are (lean forward, turn right, lean right).
    /// </summary>
    public struct Drawing
    {
        /// <summary>Wind-up: share of the way to the contact, 0 to 1. After contact: ms since it. Reactions, dodge: ms since the start.</summary>
        public float At;
        public Vector3 Hips, HipsTurn;
        /// <summary>Added to the hips. The spine shares it, so the chest can lead or lag.</summary>
        public Vector3 ChestTurn;
        /// <summary>Grip of the right hand, and where the blade points.</summary>
        public Vector3 Hand, Blade;
        /// <summary>x, z, toe direction (degrees to the right), heel lift (degrees).</summary>
        public Vector4 FootL, FootR;
        /// <summary>Both feet off the floor: the ankles go to AirL and AirR instead.</summary>
        public bool Loose;
        public Vector3 AirL, AirR;
        /// <summary>Seconds of the base clip. It drives fingers, scarf and coat, and the drawn arc reads it.</summary>
        public float Clip;
        /// <summary>One-handed drawings leave the left hand at Free.</summary>
        public bool OneHand;
        public Vector3 Free;
        /// <summary>Extra head tilt, on top of following the chest.</summary>
        public float Nod;
        /// <summary>Where the body is going, for the scarf. Zero: it streams away from the opponent.</summary>
        public Vector3 Travel;
    }

    public struct Strike
    {
        public Drawing[] WindUp;
        public Drawing Contact;
        public Drawing[] After;
        /// <summary>Where the blade came from: the drawn arc runs from Contact.Blade back toward this direction, for Sweep degrees.</summary>
        public Vector3 ArcFrom;
        public float Sweep;
        /// <summary>What the target does: metres-free strength, and how far the swing turns it (positive: its chest turns to its right).</summary>
        public float Recoil, RecoilTurn;
    }

    /// <summary>The only place with angles, positions and drawing times of the graybox fight. Contact times come from fight.json.</summary>
    public static class FighterPoses
    {
        public const float DrawingsPerSecond = 12f;

        // ---- base clip times, seconds. The arc is full from ArcContact on and shrinks from ArcHold to ArcEnd ----
        public const float Cocked = 0.25f, ArcContact = 10f / 24f, ArcHold = 18f / 24f, ArcEnd = 23f / 24f;
        const float ArcHalf = 0.86f, ArcThin = 0.915f, NoArc = 1.0f;

        // ---- locomotion. RunClipSpeed is measured on the feet of the clip in contact with the floor ----
        public const float RunClipSpeed = 4.03f;

        /// <summary>Where the right hand grips and which way the blade trails while running.</summary>
        public static readonly Vector3 RunHand = new Vector3(0.42f, 0.98f, -0.08f), RunBlade = new Vector3(0.30f, 0.12f, -0.95f), RunLean = new Vector3(12f, 0f, 0f);

        // ---- guard: two hands on the grip, blade between her and him; GuardBreath moves hips and hands once per GuardSeconds ----
        public const float GuardSeconds = 1.5f, GuardBreath = 0.018f;
        public static readonly Drawing Guard = new Drawing
        {
            Hips = V(0, .93f, -.05f), HipsTurn = V(4, 28, 0), ChestTurn = V(8, 12, 0), Hand = V(.30f, 1.08f, .22f), Blade = V(.16f, .78f, .60f),
            FootL = F(-.17f, .26f, -5), FootR = F(.20f, -.30f, 50), Clip = NoArc
        };

        // ---- light combo: every exit is the wind-up of the next strike ----

        /// <summary>High right to low left. Hips open first, the blade stays behind the shoulder.</summary>
        public static readonly Strike Light1 = new Strike
        {
            WindUp = new[]
            {
                new Drawing { At = 0f, Hips = V(.02f, .92f, -.10f), HipsTurn = V(-4, 38, 4), ChestTurn = V(-4, 30, 4), Hand = V(.36f, 1.62f, -.18f), Blade = V(.30f, .72f, -.62f), FootL = F(-.16f, .30f, 0), FootR = F(.20f, -.36f, 55), Clip = Cocked },
                new Drawing { At = .5f, Hips = V(0, .90f, .06f), HipsTurn = V(6, 4, 4), ChestTurn = V(0, 44, 6), Hand = V(.38f, 1.66f, 0f), Blade = V(.45f, .42f, -.79f), FootL = F(-.16f, .42f, -5), FootR = F(.20f, -.36f, 45, 25), Clip = Cocked + .06f },
            },
            Contact = new Drawing { Hips = V(-.02f, .84f, .18f), HipsTurn = V(16, -24, -6), ChestTurn = V(8, -14, -6), Hand = V(.02f, 1.18f, .74f), Blade = V(-.34f, -.22f, .91f), FootL = F(-.20f, .52f, -8), FootR = F(.18f, -.44f, 30, 45), Clip = ArcContact },
            After = new[]
            {
                new Drawing { At = 83f, Hips = V(-.05f, .82f, .20f), HipsTurn = V(16, -44, -8), ChestTurn = V(12, -22, -6), Hand = V(-.40f, .92f, .46f), Blade = V(-.86f, -.40f, -.10f), FootL = F(-.20f, .52f, -8), FootR = F(.16f, -.42f, 10, 50), Clip = ArcHalf },
                new Drawing { At = 145f, Hips = V(-.04f, .88f, .12f), HipsTurn = V(4, -42, -4), ChestTurn = V(0, -26, -2), Hand = V(-.44f, .98f, .24f), Blade = V(-.58f, -.30f, -.76f), FootL = F(-.20f, .52f, -8), FootR = F(.14f, -.30f, 10, 40), Clip = NoArc },
            },
            ArcFrom = V(.52f, .84f, -.15f), Sweep = 150f, Recoil = 1f, RecoilTurn = 26f
        };

        /// <summary>Low left to high right: a rising backhand, stepping through with the right foot while the body opens.</summary>
        public static readonly Strike Light2 = new Strike
        {
            WindUp = new[]
            {
                new Drawing { At = 0f, Hips = V(-.04f, .82f, 0f), HipsTurn = V(12, -46, -8), ChestTurn = V(8, -32, -6), Hand = V(-.44f, .92f, .16f), Blade = V(-.42f, -.34f, -.84f), FootL = F(-.18f, .16f, -25), FootR = F(.16f, -.22f, 5, 30), Clip = Cocked },
                new Drawing { At = .5f, Hips = V(-.02f, .80f, .08f), HipsTurn = V(10, -8, -6), ChestTurn = V(6, -56, -8), Hand = V(-.46f, .96f, .24f), Blade = V(-.72f, -.28f, -.63f), FootL = F(-.18f, -.04f, -30, 10), FootR = F(.18f, .30f, 5, -12), Clip = Cocked + .06f },
            },
            Contact = new Drawing { Hips = V(.03f, .90f, .18f), HipsTurn = V(2, 28, 8), ChestTurn = V(-10, 16, 8), Hand = V(.24f, 1.36f, .70f), Blade = V(.36f, .26f, .90f), FootL = F(-.18f, -.40f, -35, 40), FootR = F(.20f, .50f, 10), Clip = ArcContact },
            After = new[]
            {
                new Drawing { At = 83f, Hips = V(.05f, .96f, .20f), HipsTurn = V(-4, 48, 8), ChestTurn = V(-12, 24, 8), Hand = V(.62f, 1.66f, .22f), Blade = V(.66f, .70f, -.28f), FootL = F(-.16f, -.34f, -15, 50), FootR = F(.20f, .50f, 14), Clip = ArcHalf },
                new Drawing { At = 160f, Hips = V(.05f, .88f, .08f), HipsTurn = V(2, 54, 4), ChestTurn = V(0, 28, 4), Hand = V(.62f, 1.30f, -.12f), Blade = V(.50f, .34f, -.80f), FootL = F(-.16f, -.28f, 0, 35), FootR = F(.20f, .50f, 20), Clip = NoArc },
            },
            ArcFrom = V(-.80f, -.50f, -.30f), Sweep = 150f, Recoil = 1f, RecoilTurn = -26f
        };
        /// <summary>Flat, right to left, from the hips: low stance, widest turn of the three.</summary>
        public static readonly Strike Light3 = new Strike
        {
            WindUp = new[]
            {
                new Drawing { At = 0f, Hips = V(.06f, .80f, -.10f), HipsTurn = V(8, 62, 6), ChestTurn = V(6, 34, 4), Hand = V(.52f, 1.06f, -.30f), Blade = V(.30f, .10f, -.95f), FootL = F(-.20f, .24f, 15), FootR = F(.24f, -.40f, 70), Clip = Cocked },
                new Drawing { At = .5f, Hips = V(.02f, .76f, .04f), HipsTurn = V(10, 14, 4), ChestTurn = V(4, 62, 4), Hand = V(.62f, 1.08f, -.06f), Blade = V(.62f, .06f, -.78f), FootL = F(-.26f, .46f, -5), FootR = F(.24f, -.40f, 55, 20), Clip = Cocked + .06f },
            },
            Contact = new Drawing { Hips = V(-.03f, .74f, .18f), HipsTurn = V(8, -40, -8), ChestTurn = V(6, -18, -4), Hand = V(.04f, 1.14f, .74f), Blade = V(-.42f, .04f, .91f), FootL = F(-.30f, .54f, -20), FootR = F(.24f, -.42f, 15, 50), Clip = ArcContact },
            After = new[]
            {
                new Drawing { At = 95f, Hips = V(-.06f, .76f, .16f), HipsTurn = V(6, -66, -8), ChestTurn = V(4, -30, -2), Hand = V(-.52f, 1.18f, .22f), Blade = V(-.84f, .14f, -.52f), FootL = F(-.30f, .54f, -30), FootR = F(.18f, -.34f, -10, 55), Clip = ArcHalf },
                new Drawing { At = 185f, Hips = V(-.03f, .90f, .10f), HipsTurn = V(-2, -40, -4), ChestTurn = V(-6, -14, -4), Hand = V(-.26f, 1.66f, .26f), Blade = V(-.50f, .78f, -.38f), FootL = F(-.24f, .48f, -20), FootR = F(.16f, -.20f, 0, 40), Clip = NoArc },
            },
            ArcFrom = V(.90f, .10f, -.42f), Sweep = 165f, Recoil = 1.25f, RecoilTurn = 40f
        };

        /// <summary>Straight down with the whole body: rise on the toes, hang, then drop the hips under the axe. The blade stays low before it comes back.</summary>
        public static readonly Strike Light4 = new Strike
        {
            WindUp = new[]
            {
                new Drawing { At = 0f, Hips = V(0, .96f, 0f), HipsTurn = V(-6, -8, 0), ChestTurn = V(-10, 0, 0), Hand = V(.02f, 1.84f, .22f), Blade = V(-.18f, .92f, -.35f), FootL = F(-.18f, .24f, -10), FootR = F(.18f, -.24f, 20, 15), Clip = Cocked },
                new Drawing { At = .34f, Hips = V(0, 1.04f, .02f), HipsTurn = V(-14, 10, 0), ChestTurn = V(-20, 4, 0), Hand = V(.10f, 1.96f, -.10f), Blade = V(.04f, -.10f, -.99f), FootL = F(-.16f, .22f, -5, 30), FootR = F(.18f, -.18f, 20, 40), Clip = Cocked },
                new Drawing { At = .74f, Hips = V(0, .94f, .16f), HipsTurn = V(16, 6, 0), ChestTurn = V(-14, 4, 0), Hand = V(.08f, 1.96f, .14f), Blade = V(.04f, .46f, -.89f), FootL = F(-.16f, -.06f, -10, 30), FootR = F(.18f, .44f, 5, -20), Clip = Cocked + .08f },
            },
            Contact = new Drawing { Hips = V(0, .66f, .20f), HipsTurn = V(26, 4, 0), ChestTurn = V(22, 0, 0), Hand = V(.05f, .96f, .86f), Blade = V(0, -.20f, .98f), FootL = F(-.18f, -.52f, -10, 50), FootR = F(.20f, .56f, 8), Clip = ArcContact, Nod = -18f },
            After = new[]
            {
                new Drawing { At = 100f, Hips = V(0, .58f, .22f), HipsTurn = V(34, 2, 0), ChestTurn = V(26, 0, 0), Hand = V(.05f, .64f, .80f), Blade = V(0, -.42f, .91f), FootL = F(-.18f, -.52f, -10, 55), FootR = F(.20f, .56f, 8), Clip = ArcHalf, Nod = -26f },
                new Drawing { At = 200f, Hips = V(0, .64f, .16f), HipsTurn = V(28, 6, 0), ChestTurn = V(22, 4, 0), Hand = V(.08f, .68f, .72f), Blade = V(.04f, -.44f, .90f), FootL = F(-.18f, -.50f, -10, 45), FootR = F(.20f, .56f, 8), Clip = NoArc, Nod = -22f },
                new Drawing { At = 285f, Hips = V(.02f, .82f, .04f), HipsTurn = V(10, 34, 4), ChestTurn = V(6, 26, 2), Hand = V(.52f, 1.00f, .16f), Blade = V(.62f, -.28f, -.73f), FootL = F(-.18f, -.26f, -5, 25), FootR = F(.20f, .50f, 20), Clip = NoArc },
                new Drawing { At = 370f, Hips = V(.02f, .90f, -.04f), HipsTurn = V(2, 34, 2), ChestTurn = V(2, 22, 2), Hand = V(.40f, 1.24f, .02f), Blade = V(.36f, .52f, -.77f), FootL = F(-.17f, .10f, 0), FootR = F(.20f, -.10f, 45, 10), Clip = NoArc },
            },
            ArcFrom = V(0, .80f, -.60f), Sweep = 158f, Recoil = 1.7f, RecoilTurn = 0f
        };

        // ---- dodge: one set of drawings, turned toward any direction ----

        public struct DodgeDrawing
        {
            public float At, Height, Lean, LeadFoot, TrailFoot, TrailHeel, Drag;
        }

        /// <summary>
        /// Lean is toward the travel. LeadFoot and TrailFoot are metres ahead and behind; Drag is how far the axe lags.
        /// The third drawing brakes: the body leans against the travel.
        /// </summary>
        public static readonly DodgeDrawing[] Dodge =
        {
            new DodgeDrawing { At = 0f, Height = .74f, Lean = 26f, LeadFoot = .16f, TrailFoot = .50f, TrailHeel = 45f, Drag = .16f },
            new DodgeDrawing { At = 83f, Height = .66f, Lean = 42f, LeadFoot = .52f, TrailFoot = .62f, TrailHeel = 60f, Drag = .30f },
            new DodgeDrawing { At = 210f, Height = .64f, Lean = -14f, LeadFoot = .56f, TrailFoot = .30f, TrailHeel = 25f, Drag = .10f },
            new DodgeDrawing { At = 310f, Height = .82f, Lean = 0f, LeadFoot = .34f, TrailFoot = .24f, TrailHeel = 10f, Drag = 0f },
        };

        // ---- being hit: the chest folds back, away from the blow ----

        public struct RecoilDrawing
        {
            public float At, Back, Turn, Drop, StepBack;
            /// <summary>How far the arms fly open, 0 to 1.</summary>
            public float Open;
        }

        /// <summary>Back, Turn, Drop and StepBack are multiplied by the strength of the strike. The first drawing is held through the hitstop.</summary>
        public static readonly RecoilDrawing[] Recoil =
        {
            new RecoilDrawing { At = 0f, Back = 24f, Turn = 1f, Drop = .03f, StepBack = .10f, Open = .7f },
            new RecoilDrawing { At = 60f, Back = 32f, Turn = 1.3f, Drop = .08f, StepBack = .22f, Open = 1f },
            new RecoilDrawing { At = 150f, Back = 15f, Turn = .7f, Drop = .10f, StepBack = .20f, Open = .5f },
            new RecoilDrawing { At = 230f, Back = 4f, Turn = .2f, Drop = .05f, StepBack = .10f, Open = .15f },
        };

        /// <summary>
        /// An extra hit of the same strike. It adds this to the deepest drawing (index 1), as many times as there were extra hits, and holds it;
        /// the recovery (index 2 on) only starts after the last one. Degrees and metres, not multiplied by the strength.
        /// </summary>
        public static readonly RecoilDrawing Jolt = new RecoilDrawing { Back = 6f, Turn = 7f, Drop = .045f, StepBack = .07f };

        // ---- the big blows: he is crushed, thrown off his feet, lands skidding on one knee and stands up again ----

        /// <summary>The first drawing is held through the hitstop. It outlives E_HIT: the rest plays while he is idle again, until BlowEnd.</summary>
        public static readonly Drawing[] Blow =
        {
            new Drawing { At = 0f, Hips = V(0, .64f, -.06f), HipsTurn = V(26, 6, 0), ChestTurn = V(42, 8, 6), OneHand = true, Hand = V(.72f, .92f, -.05f), Blade = V(.85f, -.35f, -.20f), Free = V(-.68f, 1.00f, -.10f), FootL = F(-.26f, .22f, -20), FootR = F(.28f, -.26f, 45, 25), Clip = NoArc, Nod = 25f },
            new Drawing { At = 15f, Hips = V(0, .76f, -.26f), HipsTurn = V(-36, 0, 4), ChestTurn = V(-26, 6, 4), OneHand = true, Hand = V(.50f, 1.12f, .42f), Blade = V(.60f, .30f, .70f), Free = V(-.50f, 1.18f, .46f), Loose = true, AirL = V(-.18f, .34f, .46f), AirR = V(.20f, .20f, .36f), Clip = NoArc, Nod = 24f },
            new Drawing { At = 105f, Hips = V(0, .62f, -.44f), HipsTurn = V(-46, 0, 6), ChestTurn = V(-20, 8, 6), OneHand = true, Hand = V(.62f, 1.22f, .02f), Blade = V(.70f, .65f, .20f), Free = V(-.62f, 1.28f, .05f), Loose = true, AirL = V(-.20f, .40f, .26f), AirR = V(.22f, .11f, .10f), Clip = NoArc, Nod = 10f },
            new Drawing { At = 200f, Hips = V(0, .46f, -.40f), HipsTurn = V(14, 14, 0), ChestTurn = V(34, 4, 0), OneHand = true, Hand = V(.66f, .52f, -.38f), Blade = V(.70f, -.30f, -.60f), Free = V(-.40f, .07f, .06f), FootL = F(-.24f, -.02f, -20), FootR = F(.26f, -.78f, 35, 55), Clip = NoArc, Nod = 8f },
            new Drawing { At = 300f, Hips = V(0, .40f, -.36f), HipsTurn = V(18, 14, 0), ChestTurn = V(38, 4, 0), OneHand = true, Hand = V(.64f, .42f, -.30f), Blade = V(.72f, -.25f, -.62f), Free = V(-.38f, .06f, .10f), FootL = F(-.24f, .02f, -20), FootR = F(.26f, -.74f, 35, 60), Clip = NoArc, Nod = 14f },
            new Drawing { At = 480f, Hips = V(0, .43f, -.34f), HipsTurn = V(14, 16, 0), ChestTurn = V(28, 6, 0), OneHand = true, Hand = V(.62f, .48f, -.26f), Blade = V(.72f, -.20f, -.62f), Free = V(-.36f, .10f, .12f), FootL = F(-.24f, .02f, -20), FootR = F(.26f, -.74f, 35, 60), Clip = NoArc, Nod = -18f },
            new Drawing { At = 640f, Hips = V(0, .66f, -.22f), HipsTurn = V(18, 20, 0), ChestTurn = V(24, 8, 0), OneHand = true, Hand = V(.56f, .78f, -.05f), Blade = V(.60f, .15f, -.30f), Free = V(-.34f, .62f, .16f), FootL = F(-.22f, .12f, -12), FootR = F(.24f, -.58f, 42, 35), Clip = NoArc, Nod = -14f },
            new Drawing { At = 750f, Hips = V(0, .84f, -.10f), HipsTurn = V(8, 24, 0), ChestTurn = V(12, 10, 0), OneHand = true, Hand = V(.38f, 1.00f, .16f), Blade = V(.30f, .62f, .40f), Free = V(-.33f, .96f, .22f), FootL = F(-.18f, .24f, -6), FootR = F(.21f, -.36f, 48, 8), Clip = NoArc, Nod = -4f },
        };
        public const float BlowEnd = 840f;

        // ---- launched: his height comes from FightSim, the drawings only turn him around his hips ----

        public static readonly Drawing[] Launched =
        {
            new Drawing { At = 0f, Hips = V(0, 1.00f, -.05f), HipsTurn = V(-18, 0, 0), ChestTurn = V(-34, 8, 0), OneHand = true, Hand = V(.62f, 1.00f, -.15f), Blade = V(.80f, -.30f, -.30f), Free = V(-.60f, 1.05f, -.10f), Loose = true, AirL = V(-.16f, .20f, .10f), AirR = V(.18f, .13f, -.20f), Clip = NoArc, Nod = -28f },
            new Drawing { At = 90f, Hips = V(0, 1.02f, 0f), HipsTurn = V(-46, 0, 6), ChestTurn = V(-34, 10, 6), OneHand = true, Hand = V(.60f, .75f, -.42f), Blade = V(.55f, -.70f, -.20f), Free = V(-.58f, .80f, -.42f), Loose = true, AirL = V(-.16f, .48f, .42f), AirR = V(.20f, .24f, .22f), Clip = NoArc, Nod = -14f },
            new Drawing { At = 200f, Hips = V(0, 1.02f, .04f), HipsTurn = V(-76, 0, 8), ChestTurn = V(-22, 12, 6), OneHand = true, Hand = V(.54f, .66f, -.66f), Blade = V(.45f, -.80f, -.10f), Free = V(-.52f, .62f, -.62f), Loose = true, AirL = V(-.15f, .98f, .74f), AirR = V(.18f, .68f, .62f), Clip = NoArc, Nod = -10f },
        };

        /// <summary>One after the other while he hangs, FloatMs each.</summary>
        public static readonly Drawing[] Afloat =
        {
            new Drawing { Hips = V(0, 1.00f, .04f), HipsTurn = V(-82, 0, 4), ChestTurn = V(-18, 6, 4), OneHand = true, Hand = V(.56f, .62f, -.62f), Blade = V(.40f, -.85f, 0), Free = V(-.54f, .58f, -.66f), Loose = true, AirL = V(-.17f, .88f, .76f), AirR = V(.19f, .60f, .58f), Clip = NoArc, Nod = -14f },
            new Drawing { Hips = V(0, 1.03f, .03f), HipsTurn = V(-86, 0, -2), ChestTurn = V(-14, -4, -2), OneHand = true, Hand = V(.60f, .68f, -.56f), Blade = V(.48f, -.80f, .08f), Free = V(-.56f, .66f, -.58f), Loose = true, AirL = V(-.18f, .80f, .72f), AirR = V(.20f, .70f, .66f), Clip = NoArc, Nod = -18f },
            new Drawing { Hips = V(0, 1.02f, .02f), HipsTurn = V(-90, 0, -7), ChestTurn = V(-18, -10, -5), OneHand = true, Hand = V(.62f, .64f, -.60f), Blade = V(.52f, -.78f, 0), Free = V(-.52f, .72f, -.62f), Loose = true, AirL = V(-.16f, .66f, .62f), AirR = V(.18f, .84f, .74f), Clip = NoArc, Nod = -12f },
        };
        public const float FloatMs = 170f, JoltMs = 85f;

        /// <summary>A hit up there folds him around the blade. They alternate.</summary>
        public static readonly Drawing[] AirHit =
        {
            new Drawing { Hips = V(0, 1.02f, -.16f), HipsTurn = V(-52, 0, 14), ChestTurn = V(58, 22, 8), OneHand = true, Hand = V(.46f, 1.20f, .46f), Blade = V(.55f, .20f, .75f), Free = V(-.44f, 1.12f, .50f), Loose = true, AirL = V(-.16f, 1.18f, .52f), AirR = V(.20f, .98f, .58f), Clip = NoArc, Nod = 22f },
            new Drawing { Hips = V(0, 1.00f, -.18f), HipsTurn = V(-58, 0, -16), ChestTurn = V(50, -26, -8), OneHand = true, Hand = V(.50f, 1.06f, .48f), Blade = V(.65f, -.10f, .70f), Free = V(-.40f, 1.24f, .42f), Loose = true, AirL = V(-.20f, .94f, .56f), AirR = V(.18f, 1.16f, .50f), Clip = NoArc, Nod = 18f },
        };

        /// <summary>Falling, at ms since the drop began: the limbs stay behind, above him.</summary>
        public static readonly Drawing[] Dropping =
        {
            new Drawing { At = 0f, Hips = V(0, .92f, 0f), HipsTurn = V(-88, 0, 0), ChestTurn = V(-8, 0, 0), OneHand = true, Hand = V(.56f, 1.20f, -.55f), Blade = V(.45f, .75f, .10f), Free = V(-.54f, 1.24f, -.50f), Loose = true, AirL = V(-.18f, 1.18f, .60f), AirR = V(.20f, 1.02f, .66f), Clip = NoArc, Nod = 12f },
            new Drawing { At = 120f, Hips = V(0, .66f, 0f), HipsTurn = V(-90, 0, 2), ChestTurn = V(2, 0, 0), OneHand = true, Hand = V(.54f, 1.10f, -.52f), Blade = V(.35f, .85f, .10f), Free = V(-.52f, 1.14f, -.46f), Loose = true, AirL = V(-.18f, 1.08f, .52f), AirR = V(.20f, .92f, .60f), Clip = NoArc, Nod = 18f },
            new Drawing { At = 215f, Hips = V(0, .34f, 0f), HipsTurn = V(-90, 0, 0), ChestTurn = V(8, 0, 0), OneHand = true, Hand = V(.56f, .84f, -.50f), Blade = V(.35f, .85f, .05f), Free = V(-.54f, .88f, -.45f), Loose = true, AirL = V(-.20f, .84f, .50f), AirR = V(.22f, .68f, .58f), Clip = NoArc, Nod = 20f },
        };

        /// <summary>On the floor and up again, at ms since he landed. The slam holds the first drawing through its hitstop and bounces him; a plain landing skips the bounce, index 1.</summary>
        public static readonly Drawing[] GetUp =
        {
            new Drawing { At = 0f, Hips = V(0, .12f, 0f), HipsTurn = V(-88, 0, 0), ChestTurn = V(6, 0, 0), OneHand = true, Hand = V(.72f, .40f, -.52f), Blade = V(.90f, .25f, -.10f), Free = V(-.70f, .46f, -.46f), Loose = true, AirL = V(-.26f, .56f, .52f), AirR = V(.28f, .42f, .62f), Clip = NoArc, Nod = 14f },
            new Drawing { At = 45f, Hips = V(0, .40f, -.10f), HipsTurn = V(-72, 0, 4), ChestTurn = V(-34, 0, 4), OneHand = true, Hand = V(.66f, .22f, -.66f), Blade = V(.92f, -.10f, .10f), Free = V(-.64f, .24f, -.60f), Loose = true, AirL = V(-.24f, .20f, .56f), AirR = V(.26f, .14f, .48f), Clip = NoArc, Nod = -16f },
            new Drawing { At = 135f, Hips = V(0, .14f, -.14f), HipsTurn = V(-86, 0, 4), ChestTurn = V(-2, 0, 0), OneHand = true, Hand = V(.66f, .14f, -.52f), Blade = V(.98f, -.03f, .20f), Free = V(-.62f, .10f, -.44f), FootL = F(-.26f, .62f, -30, -20), FootR = F(.24f, .42f, 35), Clip = NoArc },
            new Drawing { At = 265f, Hips = V(0, .34f, -.16f), HipsTurn = V(-14, 22, 0), ChestTurn = V(50, 6, 0), OneHand = true, Hand = V(.62f, .40f, -.16f), Blade = V(.75f, -.15f, -.50f), Free = V(-.42f, .07f, -.30f), FootL = F(-.22f, .28f, -14), FootR = F(.24f, -.34f, 40, 55), Clip = NoArc, Nod = 6f },
            new Drawing { At = 380f, Hips = V(0, .62f, -.12f), HipsTurn = V(20, 22, 0), ChestTurn = V(28, 8, 0), OneHand = true, Hand = V(.54f, .76f, 0f), Blade = V(.55f, .20f, -.10f), Free = V(-.34f, .60f, .16f), FootL = F(-.20f, .26f, -10), FootR = F(.22f, -.36f, 44, 30), Clip = NoArc, Nod = -14f },
        };

        /// <summary>What an attack of the enemy does to her, while his strikes have no drawings of their own.</summary>
        public const float HeroineRecoil = 1.2f;

        /// <summary>Falls on the back and stays there.</summary>
        public static readonly Drawing[] Death =
        {
            new Drawing { At = 0f, Hips = V(0, .84f, -.14f), HipsTurn = V(-22, 0, 0), ChestTurn = V(-30, 10, 0), OneHand = true, Hand = V(.66f, 1.30f, -.10f), Blade = V(.75f, .60f, -.25f), Free = V(-.60f, 1.40f, .10f), FootL = F(-.20f, .26f, -15, -15), FootR = F(.22f, -.30f, 30), Clip = NoArc, Nod = -20f },
            new Drawing { At = 140f, Hips = V(0, .60f, -.34f), HipsTurn = V(-38, 0, 4), ChestTurn = V(-20, 6, 4), OneHand = true, Hand = V(.62f, 1.10f, -.50f), Blade = V(.90f, .35f, .20f), Free = V(-.55f, 1.20f, -.30f), FootL = F(-.20f, .30f, -15, -25), FootR = F(.22f, -.06f, 30), Clip = NoArc, Nod = -10f },
            new Drawing { At = 300f, Hips = V(0, .24f, -.52f), HipsTurn = V(-66, 0, 4), ChestTurn = V(-4, 4, 2), OneHand = true, Hand = V(.62f, .40f, -.95f), Blade = V(.95f, -.10f, .20f), Free = V(-.60f, .55f, -.90f), FootL = F(-.24f, .30f, -20, -20), FootR = F(.26f, .10f, 30), Clip = NoArc, Nod = 10f },
            new Drawing { At = 460f, Hips = V(0, .14f, -.58f), HipsTurn = V(-86, 0, 4), ChestTurn = V(-2, 0, 0), OneHand = true, Hand = V(.66f, .14f, -.95f), Blade = V(.98f, -.03f, .20f), Free = V(-.62f, .10f, -.85f), FootL = F(-.26f, .32f, -30, -20), FootR = F(.24f, .02f, 35), Clip = NoArc },
        };

        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
        static Vector4 F(float x, float z, float toe, float heel = 0f) => new Vector4(x, z, toe, heel);

        public static ref readonly Strike Of(ActionId id)
        {
            switch (id)
            {
                case ActionId.H_LIGHT_2: return ref Light2;
                case ActionId.H_LIGHT_3: return ref Light3;
                case ActionId.H_LIGHT_4: return ref Light4;
                default: return ref Light1;
            }
        }
    }
}