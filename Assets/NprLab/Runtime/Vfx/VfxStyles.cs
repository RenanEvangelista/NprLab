using UnityEngine;

namespace NprLab.Combat
{
    public enum Shape { Arc, Burst, GroundBurst, Flick, Sparks, Lines, Bolt, Cracks, Column, Wave, Chips, Dust, FloorBolts }

    /// <summary>
    /// Where a shape starts. Target and Contact are where the target was at that hit. Ground: under the target.
    /// Middle: her waist. Axe: the head of the axe. UnderAxe: the floor below it.
    /// </summary>
    public enum Place { Grip, Middle, Contact, Target, Ground, HerGround, Axe, UnderAxe }

    public enum Paint { Hot, Flat, Cool, Crack, Dead, Scar, Dust, Stone }

    /// <summary>One drawn shape of a hit. Vectors are in her space: x to her right, y up, z towards the opponent. Metres, degrees.</summary>
    public struct Mark
    {
        public Shape Shape;
        public Place At;
        public Vector3 Offset;
        public Paint Paint;
        /// <summary>Radius of arcs, bursts and waves; reach of sparks and cracks; height of lines and columns.</summary>
        public float Size;
        public float Width;
        /// <summary>Arc: where the blade points at the contact, and where it came from.</summary>
        public Vector3 Blade, From;
        /// <summary>Direction and length of flicks and bolts; direction of sparks.</summary>
        public Vector3 Way;
        /// <summary>Arc: degrees behind the blade, and degrees it runs on after the contact.</summary>
        public float Sweep, Lead;
        /// <summary>Spikes, sparks, lines, cracks, or corners of a bolt.</summary>
        public int Count;
        /// <summary>Sideways throw of a bolt, spread of sparks (0 to 1), radius of lines and dust, teeth of a wave, reach of chips.</summary>
        public float Spread;
        /// <summary>Sparks and chips, metres per second squared.</summary>
        public float Fall;
        /// <summary>Halftone rim of a burst, share of the radius.</summary>
        public float Dots;
        /// <summary>In drawings of 1/12 s: when it appears and how many it stays.</summary>
        public int Delay, Life;
        /// <summary>Metres towards the camera, in the depth test only. Negative puts it behind the bodies, which keep their silhouette.</summary>
        public float Pull;
        /// <summary>Arc: the wide version, with the cyan inside of the approved picture.</summary>
        public bool Filled;
    }

    public sealed class HitStyle
    {
        /// <summary>1 almost nothing, 5 takes the scene. From 3 on it wipes what is left of the hits before.</summary>
        public int Strength;
        /// <summary>It lights a good part of the picture, so it counts for the limit of flashes per second.</summary>
        public bool Flash;
        /// <summary>Hard end, whatever the shapes ask for.</summary>
        public int EndMs;
        public Mark[] Marks;
    }

    /// <summary>The only place with sizes and times of the effect of each hit. Follows section 4b of Docs/combat/ficha.md.</summary>
    public static class VfxStyles
    {
        public const float DrawingsPerSecond = 12f;
        /// <summary>For photosensitive players: over this, a flash loses its white.</summary>
        public const int FlashesPerSecond = 3;
        /// <summary>How open an arc is to the camera, at least: 0 is edge on, 1 is face on.</summary>
        public const float ArcOpening = 0.62f;
        /// <summary>The drawn arc snaps to the real blade when the pose is at most this far from the table, degrees.</summary>
        public const float BladeTolerance = 45f;
        public const float WaistHeight = 1.02f, ContactHeight = 1.12f, ContactGap = 0.24f, FaceRadius = 0.17f;
        /// <summary>Strength 1 never lasts longer.</summary>
        public const int WeakEndMs = 120;

        // H_ULT darkens the city by colour. Steps are per drawing
        public const float DarkScene = 0.70f, DarkIn = 0.35f, DarkOut = 0.18f;

        // electricity of the axe. The charge starts with the action and goes on while the button is held
        public const int EnergyFull = 100, ChargeLevels = 5, ChargeEndsMs = 180;
        public const float ChargeStepSeconds = 0.155f;

        const int HitsPerAction = 8;
        static readonly HitStyle[] table = new HitStyle[((int)ActionId.H_COMET + 1) * HitsPerAction];
        static readonly TrailStyle[] trails = new TrailStyle[(int)ActionId.H_COMET + 1];
        /// <summary>Null when this hit has no effect of its own.</summary>
        public static HitStyle Of(ActionId action, int hit) =>
            action <= ActionId.H_COMET && hit > 0 && hit < HitsPerAction ? table[(int)action * HitsPerAction + hit] : null;

        /// <summary>Command refused for lack of energy: the axe coughs.</summary>
        public static readonly HitStyle Refused = new HitStyle
        {
            Strength = 1, EndMs = 170, Marks = new[]
            {
                new Mark { Shape = Shape.Burst, At = Place.Axe, Paint = Paint.Dead, Size = .20f, Count = 6, Life = 2, Pull = .3f },
                new Mark { Shape = Shape.Sparks, At = Place.Axe, Paint = Paint.Dead, Size = .32f, Width = .05f, Way = V(0, -1, 0), Spread = .8f, Count = 3, Fall = 4f, Life = 2, Pull = .3f },
            }
        };

        static VfxStyles()
        {
            // ---- light combo ----
            // The cut itself is the trail of the blade (see Trails below). A hit adds what the blow does: a burst behind both bodies, whose points come
            // out around them, and sparks thrown the way the axe goes. She stays in front of all of it.
            Set(ActionId.H_LIGHT_1, 1, new HitStyle                        // low sweep: everything flies to her left, close to the floor
            {
                Strength = 2, EndMs = 230, Marks = new[]
                {
                    Behind(Paint.Cool, .85f, 9),
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Offset = V(0, -.2f, 0), Way = V(-1f, .05f, .1f), Size = 1.15f, Width = .12f, Count = 7, Spread = .45f, Fall = 2f, Life = 2, Pull = .9f },
                }
            });
            Set(ActionId.H_LIGHT_2, 1, new HitStyle                        // rising cut: everything goes up with it
            {
                Strength = 2, EndMs = 250, Marks = new[]
                {
                    Behind(Paint.Cool, .90f, 10),
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(.5f, 1f, .1f), Size = 1.15f, Width = .12f, Count = 7, Spread = .45f, Life = 2, Pull = .9f },
                }
            });
            // one spin, two hits: the first opens, the second is the strong one and wipes it
            Set(ActionId.H_LIGHT_3, 1, new HitStyle
            {
                Strength = 2, EndMs = 200, Marks = new[]
                {
                    Behind(Paint.Cool, .95f, 9),
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(1f, .1f, .5f), Size = .8f, Width = .08f, Count = 5, Spread = .35f, Life = 2, Pull = .35f },
                }
            });
            Set(ActionId.H_LIGHT_3, 2, new HitStyle
            {
                Strength = 3, Flash = true, EndMs = 280, Marks = new[]
                {
                    Behind(Paint.Hot, 1.20f, 12),
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(1f, .25f, .5f), Size = 1.2f, Width = .12f, Count = 8, Spread = .65f, Fall = 2f, Life = 3, Pull = .9f },
                }
            });
            // the slam: the floor takes it. The mark stays about a second, after everything else is gone
            Set(ActionId.H_LIGHT_4, 1, new HitStyle
            {
                Strength = 3, Flash = true, EndMs = 1100, Marks = new[]
                {
                    Behind(Paint.Hot, 1.45f, 13),
                    new Mark { Shape = Shape.GroundBurst, At = Place.UnderAxe, Delay = 1, Paint = Paint.Scar, Size = .80f, Count = 12, Life = 12 },
                    new Mark { Shape = Shape.Cracks, At = Place.UnderAxe, Paint = Paint.Crack, Size = 1.9f, Width = .15f, Count = 8, Life = 13 },
                    new Mark { Shape = Shape.GroundBurst, At = Place.UnderAxe, Size = 1.35f, Count = 12, Life = 2 },
                    new Mark { Shape = Shape.Dust, At = Place.UnderAxe, Delay = 1, Paint = Paint.Dust, Size = .42f, Spread = 1.75f, Count = 11, Life = 6 },
                    new Mark { Shape = Shape.Chips, At = Place.UnderAxe, Paint = Paint.Stone, Size = 1.15f, Width = .19f, Spread = .55f, Count = 14, Fall = 11f, Life = 8, Pull = .1f },
                }
            });
            // the ground answers a moment later: a ring from where the axe fell. No white, so it is not one more flash
            Set(ActionId.H_LIGHT_4, 2, new HitStyle { Strength = 2, EndMs = 300, Marks = new[] { new Mark { Shape = Shape.Wave, At = Place.UnderAxe, Paint = Paint.Flat, Size = 2.5f, Width = .32f, Spread = .40f, Life = 4 } } });

            // ---- heavy: the target is a silhouette on a pale plate, and lightning runs over the floor. No rubble: that is of the falls ----
            Set(ActionId.H_HEAVY, 1, new HitStyle
            {
                Strength = 4, Flash = true, EndMs = 420, Marks = new[]
                {
                    new Mark { Shape = Shape.Burst, At = Place.Target, Offset = V(0, 1.10f, .1f), Size = 1.75f, Count = 13, Dots = .30f, Life = 2, Pull = -1.1f },
                    FloorBolts(1.9f),
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(-.3f, .5f, 1f), Size = 1.4f, Width = .12f, Count = 8, Spread = .75f, Fall = 2f, Life = 3, Pull = .35f },
                }
            });
            Set(ActionId.H_HEAVY, 2, new HitStyle
            {
                Strength = 2, EndMs = 200, Marks = new[]
                {
                    new Mark { Shape = Shape.Bolt, At = Place.Ground, Offset = V(.25f, .05f, -1.45f), Way = V(-.25f, .95f, 1.6f), Width = .30f, Spread = .30f, Count = 5, Life = 2, Pull = .5f },
                    new Mark { Shape = Shape.Bolt, At = Place.Target, Offset = V(0, 1.0f, .15f), Way = V(.35f, .75f, .75f), Width = .19f, Spread = .16f, Count = 3, Life = 2, Pull = -.6f },
                }
            });
            Set(ActionId.H_HEAVY, 3, Ray(V(-.2f, .05f, -.35f), V(.35f, .60f, 1.55f), .18f, .20f, 5, Paint.Flat));

            // ---- launcher: everything goes up ----
            Set(ActionId.H_LAUNCH, 1, new HitStyle
            {
                Strength = 3, Flash = true, EndMs = 340, Marks = new[]
                {
                    new Mark { Shape = Shape.Lines, At = Place.Ground, Paint = Paint.Cool, Size = 3.6f, Width = .26f, Spread = 1.05f, Count = 9, Life = 4, Pull = -.5f },
                    new Mark { Shape = Shape.GroundBurst, At = Place.Ground, Offset = V(0, 0, -.2f), Size = .75f, Count = 9, Life = 2 },
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(0, 1f, .1f), Size = 1.3f, Width = .10f, Count = 6, Spread = .3f, Life = 3, Pull = .35f },
                }
            });
            Set(ActionId.H_LAUNCH, 2, SecondEdge(V(.12f, -.85f, -.12f), V(-.2f, 1.9f, .30f), .12f));

            // ---- in the air: small and quick, nothing touches the floor ----
            // a chop, then the same swing goes round her: sparks fall, and the second hit crosses the first
            Set(ActionId.H_AIR_1, 1, new HitStyle
            {
                Strength = 2, EndMs = 230, Marks = new[]
                {
                    Behind(Paint.Cool, .75f, 7),
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(-.2f, -.8f, .5f), Size = .85f, Width = .09f, Count = 6, Spread = .6f, Fall = 9f, Life = 3, Pull = .35f },
                }
            });
            Set(ActionId.H_AIR_1, 2, SecondEdge(V(.75f, .25f, -.10f), V(-1.5f, -.35f, .20f), .14f));
            // a wheel over the target: the trail is the ring. The last hit opens it and lets the scene breathe before the dive
            Set(ActionId.H_AIR_2, 1, new HitStyle
            {
                Strength = 2, EndMs = 200, Marks = new[]
                {
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(0, -1f, .3f), Size = 1.0f, Width = .10f, Count = 7, Spread = .4f, Fall = 4f, Life = 2, Pull = .35f },
                }
            });
            Set(ActionId.H_AIR_2, 2, SecondEdge(V(.1f, .75f, -.1f), V(-.1f, -1.35f, .15f), .10f));
            Set(ActionId.H_AIR_2, 3, new HitStyle
            {
                Strength = 1, EndMs = WeakEndMs, Marks = new[] { new Mark { Shape = Shape.Arc, At = Place.Middle, Offset = V(0, .1f, .1f), Blade = V(0, 0, 1f), From = V(0, 1f, 0), Paint = Paint.Cool, Size = 1.75f, Width = .10f, Sweep = 360, Life = 2, Pull = -.2f } }
            });

            // ---- the dive: a column where she came down, and the floor breaks more than under any other blow ----
            Set(ActionId.H_SLAM, 1, new HitStyle
            {
                Strength = 4, Flash = true, EndMs = 1200, Marks = new[]
                {
                    new Mark { Shape = Shape.Column, At = Place.UnderAxe, Size = 3.6f, Width = 1.35f, Life = 3, Pull = -1.2f },
                    new Mark { Shape = Shape.GroundBurst, At = Place.UnderAxe, Delay = 1, Paint = Paint.Scar, Size = 1.0f, Count = 14, Life = 13 },
                    new Mark { Shape = Shape.Cracks, At = Place.UnderAxe, Paint = Paint.Crack, Size = 2.6f, Width = .19f, Count = 10, Life = 14 },
                    new Mark { Shape = Shape.GroundBurst, At = Place.UnderAxe, Size = 1.55f, Count = 14, Life = 2 },
                    new Mark { Shape = Shape.Dust, At = Place.UnderAxe, Delay = 1, Paint = Paint.Dust, Size = .50f, Spread = 2.2f, Count = 12, Life = 7 },
                    new Mark { Shape = Shape.Chips, At = Place.UnderAxe, Paint = Paint.Stone, Size = 1.45f, Width = .23f, Spread = .65f, Count = 16, Fall = 12f, Life = 9, Pull = .1f },
                }
            });
            // 3.0 m is the real reach of this hit. No white: the blow before it was the flash
            Set(ActionId.H_SLAM, 2, new HitStyle { Strength = 2, EndMs = 340, Marks = new[] { new Mark { Shape = Shape.Wave, At = Place.HerGround, Paint = Paint.Flat, Size = 3.0f, Width = .38f, Spread = .48f, Life = 4 } } });

            // ---- H_CYCLONE, H_COMET: version 8 draws them. A hit without a style here shows nothing ----
            // ---- the one explosion ----
            Set(ActionId.H_ULT, 1, new HitStyle
            {
                Strength = 3, Flash = true, EndMs = 250, Marks = new[]
                {
                    new Mark { Shape = Shape.Burst, At = Place.Axe, Size = .80f, Count = 4, Dots = .25f, Life = 3, Pull = -.3f },
                    new Mark { Shape = Shape.Sparks, At = Place.Axe, Way = V(0, 1f, 0), Size = 1.0f, Width = .08f, Count = 8, Spread = 1f, Life = 3, Pull = .1f },
                }
            });
            Set(ActionId.H_ULT, 2, FromAbove(V(1.7f, 2.6f, .3f)));
            Set(ActionId.H_ULT, 3, FromAbove(V(-1.5f, 2.5f, .5f)));
            Set(ActionId.H_ULT, 4, FromAbove(V(.7f, 2.7f, 1.5f)));
            Set(ActionId.H_ULT, 5, FromAbove(V(-.5f, 2.7f, -1.0f)));
            Set(ActionId.H_ULT, 6, new HitStyle
            {
                Strength = 5, Flash = true, EndMs = 500, Marks = new[]
                {
                    new Mark { Shape = Shape.Burst, At = Place.Target, Offset = V(0, 1.15f, .1f), Size = 2.45f, Count = 17, Dots = .32f, Life = 3, Pull = -1.3f },
                    new Mark { Shape = Shape.Cracks, At = Place.Ground, Paint = Paint.Crack, Size = 2.8f, Width = .19f, Count = 9, Life = 6 },
                    new Mark { Shape = Shape.Arc, At = Place.Grip, Offset = V(.05f, 1.02f, .80f), Blade = V(-.10f, -.20f, .97f), From = V(.10f, .84f, -.55f), Size = 1.85f, Width = .80f, Sweep = 215, Lead = 40, Life = 4, Filled = true },
                    new Mark { Shape = Shape.Bolt, At = Place.Target, Offset = V(.5f, 1.9f, .2f), Way = V(.9f, 1.0f, .8f), Width = .40f, Spread = .30f, Count = 4, Life = 3, Pull = -.6f },
                    new Mark { Shape = Shape.Bolt, At = Place.Target, Offset = V(-.4f, 1.7f, .3f), Way = V(-.8f, .5f, 1.5f), Width = .40f, Spread = .30f, Count = 4, Life = 3, Pull = -.6f },
                    new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(0, .4f, 1f), Size = 2.1f, Width = .15f, Count = 12, Spread = 1f, Fall = 2f, Life = 4, Pull = .3f },
                }
            });
            Set(ActionId.H_ULT, 7, new HitStyle
            {
                Strength = 2, Flash = true, EndMs = 340, Marks = new[]
                {
                    new Mark { Shape = Shape.Wave, At = Place.Ground, Size = 4.0f, Width = .42f, Spread = .50f, Life = 4 },
                    new Mark { Shape = Shape.Bolt, At = Place.Ground, Offset = V(.7f, .05f, .4f), Way = V(1.0f, .7f, .8f), Paint = Paint.Flat, Width = .22f, Spread = .20f, Count = 4, Life = 3 },
                    new Mark { Shape = Shape.Bolt, At = Place.Ground, Offset = V(-.6f, .05f, .5f), Way = V(-.7f, .6f, 1.2f), Paint = Paint.Flat, Width = .18f, Spread = .20f, Count = 4, Delay = 1, Life = 3 },
                }
            });

            Trails();
        }

        // ---- the trail of each strike: the same inks, one drawing each ----

        /// <summary>Metres per second of the tip: a cut starts over the first and ends under the second.</summary>
        public const float CutStarts = 20f, CutEnds = 12f;
        /// <summary>Seconds after the cut: how long the whole trail stays, and then only its brush marks.</summary>
        public const float TrailStays = 0.075f, TrailDries = 0.065f;

        static readonly Color32 Ink = C(0x0d0730), Magenta = C(0xff2f9a), Paper = C(0xfff8ee), Cyan = C(0x5cecff), Blue = C(0x2a8fd8);

        /// <summary>Null when the action has no trail of its own.</summary>
        public static TrailStyle TrailOf(ActionId action) => action <= ActionId.H_COMET ? trails[(int)action] : null;

        // StartsMs is well before the cut of the clip and after its wind-up: the speed of the blade gives the exact frame, so a clip may move 40 ms.
        // For version 8: H_CYCLONE turns around +y or -y with a Sweep of about 320, H_COMET gets the points of the flying axe from FightVfx.thrownBase and
        // thrownTip, H_ULT needs a new cut at each StartsMs. Only their styles are missing here.
        static void Trails()
        {
            // low sweep: a long cold blade of ink, mostly cyan
            trails[(int)ActionId.H_LIGHT_1] = new TrailStyle
            {
                Width = .86f, Beyond = .08f, StartsMs = 115, UntilMs = 260, Turns = V(0, -1f, 0), Bands = new[]
                {
                    B(0, .05f, 0, Ink, true), B(.05f, .24f, 0, Paper, true), B(.24f, .30f, .10f, Magenta), B(.30f, .60f, .12f, Cyan, false, true),
                    B(.60f, .64f, .34f, Ink), B(.64f, .82f, .30f, Blue, false, true), B(.82f, .87f, .45f, Paper), B(.90f, 1f, .52f, Cyan, false, true),
                }
            };

            // rising cut: hot, and its tail splits into three tongues
            trails[(int)ActionId.H_LIGHT_2] = new TrailStyle
            {
                Width = .82f, Beyond = .08f, StartsMs = 68, UntilMs = 200, Turns = V(0, 1f, 0), Bands = new[]
                {
                    B(0, .05f, 0, Ink, true), B(.05f, .24f, 0, Magenta, true), B(.24f, .46f, .06f, Paper), B(.46f, .50f, .22f, Ink),
                    B(.52f, .68f, .30f, Magenta, false, true), B(.68f, .72f, .30f, Ink), B(.75f, .88f, .46f, Cyan, false, true), B(.92f, 1f, .58f, Paper),
                }
            };

            // spin: two rings with air between them, most of a turn long
            trails[(int)ActionId.H_LIGHT_3] = new TrailStyle
            {
                Width = .98f, Beyond = .08f, StartsMs = 72, UntilMs = 380, Turns = V(0, 1f, 0), Sweep = 320f, Bands = new[]
                {
                    B(0, .045f, 0, Ink, true), B(.045f, .15f, 0, Magenta, true), B(.15f, .33f, .05f, Paper), B(.33f, .37f, .10f, Ink),
                    B(.62f, .66f, .12f, Ink), B(.66f, .86f, .16f, Cyan, false, true), B(.86f, .94f, .24f, Paper), B(.94f, 1f, .24f, Ink),
                }
            };

            // the drop: the widest, with every band of the approved picture
            trails[(int)ActionId.H_LIGHT_4] = new TrailStyle
            {
                Width = 1.15f, Beyond = .16f, StartsMs = 330, UntilMs = 500, Turns = V(1f, 0, 0), Sweep = 420f, Falls = true, Tail = .26f, Stays = .13f, MissMs = 460, Miss = Thud(.75f, 1.6f, 8), Bands = new[]
                {
                    B(0, .035f, 0, Ink, true), B(.035f, .11f, 0, Magenta, true), B(.11f, .30f, 0, Paper), B(.30f, .35f, .08f, Magenta), B(.35f, .43f, .10f, Paper),
                    B(.43f, .62f, .14f, Cyan, false, true), B(.62f, .65f, .32f, Ink), B(.65f, .80f, .24f, Cyan, false, true), B(.80f, .84f, .42f, Paper), B(.84f, .95f, .36f, Blue, false, true), B(.95f, 1f, .50f, Paper),
                }
            };

            // heavy: torn like lightning, almost only magenta and paper
            trails[(int)ActionId.H_HEAVY] = new TrailStyle
            {
                Width = 1.25f, Beyond = .20f, StartsMs = 205, UntilMs = 400, Turns = V(1f, 0, 0), Sweep = 260f, Tail = .30f, Teeth = .62f, Stays = .11f, MissMs = 335,
                Miss = new HitStyle { Strength = 2, EndMs = 250, Marks = new[] { FloorBolts(1.3f) } }, Bands = new[]
                {
                    B(0, .04f, 0, Ink, true), B(.04f, .16f, 0, Magenta, true), B(.16f, .42f, 0, Paper), B(.42f, .72f, .06f, Magenta, false, true), B(.72f, .80f, .06f, Ink), B(.86f, 1f, .20f, Paper, false, true),
                }
            };

            // launcher: a cold flame that climbs, narrow, with long loose tongues
            trails[(int)ActionId.H_LAUNCH] = new TrailStyle
            {
                Width = 1.05f, Beyond = .18f, StartsMs = 95, UntilMs = 230, Turns = V(-.8f, -.6f, 0), Sweep = 230f, Tail = .32f, Behind = 1.3f, Bands = new[]
                {
                    B(0, .06f, 0, Ink, true), B(.06f, .20f, 0, Cyan, true), B(.20f, .46f, .04f, Paper), B(.46f, .51f, .16f, Ink),
                    B(.56f, .70f, .36f, Cyan, false, true), B(.76f, .86f, .52f, Magenta), B(.92f, 1f, .66f, Cyan, false, true),
                }
            };

            // first cut in the air: a short fat moon, one colour and its ink
            trails[(int)ActionId.H_AIR_1] = new TrailStyle
            {
                Width = .62f, Beyond = .04f, StartsMs = 60, UntilMs = 220, Turns = V(.45f, -.89f, 0), Sweep = 190f, Tail = .7f, Bands = new[]
                {
                    B(0, .07f, 0, Ink, true), B(.07f, .52f, 0, Paper, true), B(.52f, .60f, .10f, Ink), B(.60f, 1f, .14f, Magenta, false, true),
                }
            };

            // second cut in the air: a whole wheel, thin, open in the middle
            trails[(int)ActionId.H_AIR_2] = new TrailStyle
            {
                Width = .56f, Beyond = .10f, StartsMs = 70, UntilMs = 260, Turns = V(1f, 0, 0), Sweep = 340f, Tail = .20f, Bands = new[]
                {
                    B(0, .08f, 0, Ink, true), B(.08f, .30f, 0, Cyan, true), B(.30f, .38f, .04f, Ink), B(.66f, .74f, .08f, Ink), B(.74f, 1f, .08f, Paper, false, true),
                }
            };

            // the dive: a blade that comes straight down from the height of the jump, cut in long parallel strips
            trails[(int)ActionId.H_SLAM] = new TrailStyle
            {
                Width = 1.30f, Beyond = .20f, StartsMs = 125, UntilMs = 260, Turns = V(1f, 0, 0), Sweep = 420f, Falls = true, Tail = .18f, Stays = .13f, MissMs = 220, Miss = Thud(1f, 2.2f, 10), Bands = new[]
                {
                    B(0, .035f, 0, Ink, true), B(.035f, .16f, 0, Magenta, true), B(.16f, .24f, 0, Ink), B(.24f, .52f, 0, Paper), B(.52f, .56f, .04f, Magenta),
                    B(.62f, .78f, .10f, Magenta, false, true), B(.78f, .81f, .10f, Ink), B(.88f, 1f, .22f, Cyan, false, true),
                }
            };
        }

        /// <summary>The blow met only the floor: the same broken place, without star, flash or wave.</summary>
        static HitStyle Thud(float stain, float cracks, int count) => new HitStyle
        {
            Strength = 2, EndMs = 1000, Marks = new[]
            {
                new Mark { Shape = Shape.GroundBurst, At = Place.UnderAxe, Paint = Paint.Scar, Size = stain, Count = 12, Life = 12 },
                new Mark { Shape = Shape.Cracks, At = Place.UnderAxe, Paint = Paint.Crack, Size = cracks, Width = .15f, Count = count, Life = 12 },
                new Mark { Shape = Shape.Dust, At = Place.UnderAxe, Paint = Paint.Dust, Size = .40f, Spread = 1.6f, Count = 10, Life = 6 },
                new Mark { Shape = Shape.Chips, At = Place.UnderAxe, Paint = Paint.Stone, Size = 1.0f, Width = .18f, Spread = .5f, Count = 10, Fall = 11f, Life = 7, Pull = .1f },
            }
        };
        static Band B(float from, float to, float begins, Color32 colour, bool edge = false, bool wet = false) => new Band { From = from, To = to, Begins = begins, Colour = colour, Edge = edge, Wet = wet };
        static Color32 C(uint h) => new Color32((byte)(h >> 16), (byte)(h >> 8), (byte)h, 255);

        // ---- shapes that repeat ----

        /// <summary>A star behind both bodies, seen around their outlines.</summary>
        static Mark Behind(Paint paint, float size, int points) =>
            new Mark { Shape = Shape.Burst, At = Place.Target, Offset = V(0, 1.15f, .1f), Paint = paint, Size = size, Count = points, Dots = .28f, Life = 2, Pull = -1.1f };

        /// <summary>The second edge of the axe: one flick, no flash. from is measured from the contact.</summary>
        static HitStyle SecondEdge(Vector3 from, Vector3 way, float width) => new HitStyle
        {
            Strength = 1, EndMs = WeakEndMs, Marks = new[] { new Mark { Shape = Shape.Flick, At = Place.Contact, Offset = from, Way = way, Width = width, Life = 2, Pull = .45f } }
        };

        static HitStyle Ray(Vector3 from, Vector3 way, float width, float jag, int corners, Paint paint) => new HitStyle
        {
            Strength = 1, EndMs = WeakEndMs, Marks = new[] { new Mark { Shape = Shape.Bolt, At = Place.Ground, Offset = from, Way = way, Paint = paint, Width = width, Spread = jag, Count = corners, Life = 2, Pull = .6f } }
        };

        /// <summary>Lightning that runs over the floor from under the axe, a new drawing each time.</summary>
        static Mark FloorBolts(float reach) => new Mark { Shape = Shape.FloorBolts, At = Place.UnderAxe, Size = reach, Width = .17f, Count = 6, Life = 3 };
        /// <summary>A thin bolt from above into the target. It must not light the picture: four of them come 140 ms apart.</summary>
        static HitStyle FromAbove(Vector3 from) => new HitStyle
        {
            Strength = 2, EndMs = 125, Marks = new[]
            {
                new Mark { Shape = Shape.Bolt, At = Place.Target, Offset = from, Way = V(0, 1.15f, -.1f) - from, Width = .26f, Spread = .28f, Count = 5, Life = 2, Pull = .3f },
                new Mark { Shape = Shape.Sparks, At = Place.Contact, Way = V(0, .3f, 0) - from * .3f, Size = .6f, Width = .07f, Count = 4, Spread = .8f, Life = 2, Pull = .35f },
            }
        };

        static void Set(ActionId action, int hit, HitStyle style) => table[(int)action * HitsPerAction + hit] = style;
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
