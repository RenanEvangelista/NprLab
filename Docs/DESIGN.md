# Cinematic Stylized Rendering Engine: Technical Design

> Copy of the online doc, exported 2026-12-23: https://claude.ai/artifact/Wyhf5NywDKyBKoD8S5LRNA. This copy travels with the project; status lines were updated on export.

## Summary

**Build the look inside the material, not in post.** Bake brush strokes into a reference-space texture, light the character per stroke, and reserve halftone, hatching and lines for chosen tone bands and materials. The final fullscreen pass does grading and print effects only.

Four decisions follow from the research:

- **Engine:** Unity 6.3 LTS with URP, Forward path, Render Graph passes. Move to a custom pipeline only if an experiment shows URP blocking something.
- **Core bet:** per-stroke lighting from a baked stroke map (experiment E2). If it fails visually, the rest of the plan needs rethinking, so it is tested second, straight after the baseline.
- **Animation:** gameplay runs on a continuous skeleton; only a second, rendered skeleton is stepped.
- **Agents:** four agents plus a deterministic test harness, not eleven agents. The critic can approve looks, but never overrides technical or performance checks.

An offline test supports the core bet: the stroke bake runs without manual art and stays far steadier than screen-space strokes. 30 FPS at 1280 × 720 is still unproven. Every millisecond figure below is a planning allocation until E0 measures it.

**Evidence labels.** *Verified* means stated in a linked source. *Hypothesis* means my engineering judgement, to be tested. Tested means run offline in Blender and Python, not in Unity.

## Approved look

This look-development frame was approved on 23 December 2026. It is the reference for the Visual Critic and for every experiment.

![Approved frame, rendered offline. Original character on the CC0 MakeHuman base.](approved_frame.png)

| Element | Rule | Where it runs |
| --- | --- | --- |
| Lighting | Five-step colored ramp, violet shadows, orange rim | Character material |
| Strokes | Each stroke takes one tone | Character material |
| Halftone | Only where light turns to shadow | Character material |
| Hatching | Only in the dark | Character material |
| Ink | Heavier on the shadow side, uneven like a pen | Hull pass, character only |
| Plate slip | Red and blue plates shift more with distance; replaces depth blur | Single composite pass |
| Animation | Poses held on twos, camera smooth | Clip player |
| Sword arc | A drawn shape that grows on contact and retreats | Generated mesh |

**Departures from the original plan:**

- Halftone hangs from the character’s screen position, not from UVs. It keeps an even dot size and may slide slightly when the character turns.
- Color is 8-bit, not HDR, so its alpha can carry the plate slip. That removes a depth copy.
- Poses are held 12 times per second on every clip. This overrides the earlier rule of keeping locomotion on ones, and a toggle compares both.

**Status:** the Unity shader core was run offline on the exported character and matches the frame closely. The Unity project now runs in the editor on the laptop with no console errors. It has not been measured there; see `CLAUDE.md` for current state.

## What the reference films do

The films get their richness from many controlled layers on top of full 3D lighting. Spider-Verse also applied painterly effects in compositing, but with strokes placed in 3D space and offline render passes to draw on, which a cheap fullscreen filter cannot match.

| Film practice (verified) | Real-time translation (hypothesis) |
| --- | --- |
| DreamWorks’ “stamp map” scatters points around an object and projects brush images onto it in reference space, which keeps strokes coherent over time ([befores & afters, 2023](https://beforesandafters.com/2023/01/11/heres-how-dreamworks-lent-a-whole-new-brand-of-stylized-look-and-feel-to-puss-in-boots-the-last-wish)) | Bake the stamps offline into a per-character stroke map |
| The same stamps can drive one shading component, such as refraction, while reflections stay clean (same source) | Give diffuse, specular and shadow edge separate stroke weights per material |
| Puss in Boots runs mostly on ones; large action beats drop to twos, fours or whatever suits the shot (same source) | Step only tagged attacks and effects, never locomotion by default |
| Line work was tested on Puss’s fur and dropped because it fought the softness (same source) | Lines are a per-material choice, off for fur, hair and cloth interiors |
| Imageworks’ StepSets republish a shot at other frame rates for later departments; rates run from ones to sixes, and Hobie’s limbs step separately ([befores & afters, 2023](https://beforesandafters.com/2023/06/28/this-was-the-first-cg-animated-movie-ive-ever-heard-of-that-actually-had-a-dedicated-inking-team/)) | Step rate is data per bone group, separate from the clip |
| Kismet generates lines in sync with the animation, and can fill cast shadows with line work (same source) | Hatching belongs to the shadow term in the shader |
| PigmentMerge mixes colors subtractively, like physical paint (same source) | Blend stroke layers with a multiply-style pigment mix, not plain alpha |

**What will not transfer.** Both films rely on shot-by-shot art direction and offline rendering. A free camera has no approved shot, so composition must come from lighting setups, camera framing and arena design.

## Target hardware and frame budget

Memory bandwidth and sustained power are the likely limits, not peak shader throughput.

- **Compute:** 8 compute units, 512 shaders, up to 1.9 GHz ([Notebookcheck](https://www.notebookcheck.net/AMD-Ryzen-7-5700U-Processor-Benchmarks-and-Specs.510416.0.html)), about 1.95 TFLOPS peak ([HMC](https://hmc-tech.com/cpu/amd-ryzen-7-5700u)).
- **Bandwidth:** 51.2 GB/s peak with dual-channel DDR4-3200 (HMC), shared with the CPU. Single-channel halves it.
- **Power:** 15 W default for CPU and GPU together, configurable from 10 to 25 W (HMC). Heavy CPU work can therefore slow the GPU.

**Planning assumption: slow, single-channel memory.** The 12 GB is probably 4 GB + 8 GB, and speed and channel mode are unverified. The plan uses 21.3 GB/s peak (one channel of DDR4-2666) and counts on half of it, 10.7 GB/s. Faster memory becomes headroom.

To check, run this in PowerShell, then read the channel mode in CPU-Z’s Memory tab:

```
Get-CimInstance Win32_PhysicalMemory | Select DeviceLocator, Capacity, ConfiguredClockSpeed
```

**Why passes are expensive here.** Unity notes that GPUs without tile memory write render targets out to main memory after every pass ([Unity manual](https://docs.unity3d.com/Manual/on-tile-rendering.html)). A fullscreen pass that reads 8 bytes and writes 4 bytes per pixel moves 11.1 MB, about 1.0 ms at 10.7 GB/s, before any shader math.

**Bandwidth budget: 200 MB per frame.** The 25 ms GPU budget allows about 266 MB at that rate; the rest is reserve. A rough tally of the planned frame is 114 MB with MSAA 2x (hypothesis). At most two fullscreen passes are allowed, counting the antialiasing resolve.

### GPU budget at 1280 × 720 (hypothesis)

| Pass | Budget (ms) | Rule that protects it |
| --- | --- | --- |
| Character shadow map | 1.5 | One 1024 map, characters only; environment shadows baked |
| Environment | 6.0 | Lightmaps and probes, no realtime additional lights by default |
| Characters (two) | 4.5 | At most 8 texture samples per pixel on High |
| Outlines | 1.0 | Hull pass on hero assets only |
| Silhouette stroke cards | 2.5 | Alpha-tested, sparse, faded by distance |
| Combat effects | 3.0 | Flipbooks with tight meshes, capped screen coverage |
| Final composite | 2.5 | One pass for grade, print offset and paper grain |
| Antialiasing | 1.5 | MSAA 2x first, compared with TAA in E6 |
| UI | 0.5 |  |
| Reserve | 2.0 | Owned by the architect |
| **Total** | **25.0** | 8.33 ms under the 33.33 ms limit |

The headroom is deliberate. With V-sync on a 60 Hz panel, a frame that misses 33.33 ms is shown at 50 ms, which reads as a hitch.

**CPU:** main thread at most 12 ms, render thread at most 8 ms.

**Memory:** render targets at most 40 MiB, textures at most 1 GB, whole process at most 4 GB. Color, depth, one post target, three swapchain images, one ID target and a 1024 shadow map come to about 27 MiB. MSAA 2x adds about 7 MiB.

### How each metric is captured

| Metric | Tool |
| --- | --- |
| GPU, main thread and render thread time; percentiles | FrameTimingManager, which is built for Players and costs less than the Profiler ([Unity](https://docs.unity3d.com/ScriptReference/FrameTimingManager.html)); percentiles computed by the harness |
| Draw calls, SetPass calls, triangles, memory | ProfilerRecorder counters, development build |
| Render target memory | Render Graph Viewer plus the harness’s own tally |
| Overdraw | Debug view that counts layers, saved as an image and a mean |
| Shader complexity | Compiled instruction and sample counts per variant, tracked in Git |
| Per-pass GPU cost | A GPU capture tool such as RenderDoc or AMD’s profiler; confirm Vega support in E0 |

**Test protocol:** standalone build, mains power, fixed Windows power mode, 10-minute warm-up, then a 60-second scripted camera path run three times. Report the median, p95 and p99. Editor numbers are never used for acceptance.

## Technique evaluation

Six techniques go into the prototype, three wait for evidence, and three are rejected for this hardware. How each published technique works comes from its linked source; the decisions are judgement.

| Technique | How it works | What it adds | Decision |
| --- | --- | --- | --- |
| Baked stroke map, after DreamWorks’ [stamp map](https://beforesandafters.com/2023/01/11/heres-how-dreamworks-lent-a-whole-new-brand-of-stylized-look-and-feel-to-puss-in-boots-the-last-wish) | Offline stamps store a normal, height and ID per stroke; lighting reads the stroke’s normal | Paint that carries volume | **Adopt, E2** |
| Warped diffuse, [Team Fortress 2](https://www.cs.princeton.edu/courses/archive/fall07/cos597B/papers/mitchell-team-fortress.pdf) | Lighting term indexes a color ramp | Colored, art-directed terminators | **Adopt, E1** |
| 2D tone maps, [X-Toon](https://hal.archives-ouvertes.fr/inria-00362888) | Ramp gains a second axis for view or distance; normals can be simplified | Detail that drops away with depth | **Adopt, E1** |
| [Surface-stable fractal dithering](https://runevision.com/tech/dither3d) | A 3D texture adds or removes dots as scale changes, so dots stay on the surface at a steady screen size | Halftone that does not swim | **Adopt, E3** |
| [Tonal Art Maps](https://gfx.cs.princeton.edu/proj/hatching) | Mipmapped hatch images ordered by tone, blended at runtime | Hatching in shadow | **Adopt, E3** |
| Inverted hull plus painted inner lines ([survey](https://arxiv.org/pdf/1810.01175)) | Expanded back faces draw the contour; inner lines live in a texture | Selective, variable-width line | **Adopt, E4** |
| [Dynamic solid textures](https://artis.inrialpes.fr/Publications/2009/BBT09) | 3D texture with infinite zoom | Strokes on assets without good UVs | Test on environment, E5 |
| [Fin textures](https://la.disneyresearch.com/wp-content/uploads/Fin-Textures-for-Real-Time-Painterly-Aesthetics-Paper.pdf) | Mesh edges extruded into textured quads that fade in near the silhouette | Strokes that break the outline | Use the idea as sparse cards, E5 |
| Screen-space edge detection ([course notes](https://gfx.cs.princeton.edu/proj/sg05lines/course7-7-algorithms.pdf)) | Finds edges in depth or normal images | Lines on everything | Defer; High tier only, if E4 falls short |
| [OverCoat](https://la.disneyresearch.com/publication/overcoat-an-implicit-canvas-for-3d-painting/) | Strokes embedded in 3D space around a proxy | True 3D painting | Reject at runtime; authoring reference |
| Fullscreen painterly filter | Filters the finished image | Instant paint effect | Reject: slides over surfaces, costs bandwidth |
| Neural style transfer | Network restyles each frame | Any reference look | Reject on this GPU; concept art only |

### Cost and fit

All costs are hypotheses until measured. Texture sizes assume BC7 with mipmaps.

| Technique | Runtime cost | Memory | Difficulty | Main limit | Optimization | Fit |
| --- | --- | --- | --- | --- | --- | --- |
| Baked stroke map | 1 to 2 samples per pixel | 5.3 MiB per 2048 map | Medium; bake script works | Stroke size fixed on the surface | Two stroke scales chosen by distance | Good |
| Warped diffuse, 2D tone map | 1 to 2 samples | Under 0.1 MiB | Low | Many lights muddy the ramp | One key light; pack ramps in an atlas | Excellent |
| Fractal dithering | 1 sample per ink, plus derivatives | 64 KiB for a 64 × 64 × 16 volume | Medium | Needs clean UVs; seams show | One ink only, shadow band only | Good |
| Tonal Art Maps | 2 samples when six tones are packed in two textures | 0.7 MiB at 512 | Medium | Direction follows UVs | Skip in lit areas | Good |
| Inverted hull | Doubles hero vertex work | One vertex channel | Low | Splits at hard edges, no inner lines | Smoothed normals baked to vertices | Excellent |
| Dynamic solid textures | Several octave samples per pixel | 1 to 8 MiB | Medium | Blending softens crisp strokes | Two octaves, environment only | Uncertain |
| Fins or cards | Overdraw plus sorting | Atlas, 5 MiB | High | See below | Alpha test, no sorting | Uncertain |
| Screen-space edges | Extra normals pass plus a fullscreen filter | 3.5 to 7 MiB | Low | Weak style control | Reuse an ID target | Poor |

### Notes that change the plan

- **Fin results do not predict ours.** The paper reports 55 to 190 FPS, but on a GTX 580 desktop card, with resolution not stated. It sorts polygons back to front every frame, and most of its frame time goes to Unity mesh access on the CPU. It also leaves lighting unsolved, which is disqualifying for a game with moving light.
- **Fins triple triangle count.** A closed mesh has about 1.5 edges per triangle and each fin is two triangles, so an 8,000-triangle body gains about 24,000.
- **Infinite zoom has a known cost.** Later work by the same lead author reports that blending scales degrades [high-contrast, structured patterns](https://pixl.cs.princeton.edu/pubs/Benard_2010_STF/benard-2010-stf.pdf). That suits washes, not crisp strokes.
- **Dithering license.** The published Unity code is under [MPL 2.0](https://github.com/OmarMonge/Dither3D): changes to those files must be shared, while the rest of a commercial game stays private. It targets the Built-in pipeline, so URP needs a port.

## Temporal coherence strategy

Every pattern is attached to a surface by default; screen space is reserved for effects that belong to the page, such as paper grain.

No method satisfies everything. Research frames the problem as three competing goals: [flatness, motion coherence and temporal continuity](https://www.bohrium.com/paper-details/state-of-the-art-report-on-temporal-coherence-for-stylized-animations/813366579998752770-2661), and the survey authors call any solution [a trade-off](https://diglib.eg.org/items/c51f5dae-84cc-4ca5-b386-ef769fdaf818/full). We choose motion coherence first, because the camera never stops moving.

| Pattern | Anchor space | Gives up | Stabilizer |
| --- | --- | --- | --- |
| Character strokes | UV, baked from rest pose | Constant stroke size on screen | Two scales, crossfaded by distance |
| Halftone | UV with fractal scale | Perfect dots at grazing angles | Dot edges antialiased with screen derivatives |
| Hatching | UV, direction baked | Page-aligned hatch | Mip levels that keep stroke positions |
| Environment strokes | World or object space | Some flatness | Two octaves at most |
| Contours | Object space, width clamped in pixels | Uniform width | Fade below one pixel |
| Print offset, paper grain | Screen | Attachment to surfaces | Held on twos, low contrast |

### Antialiasing

Start with MSAA 2x and patterns that antialias themselves. MSAA smooths geometry edges only, so shimmer inside a halftone is a shader bug to fix at the source.

TAA is the challenger. URP needs a MotionVectors pass in each custom shader, and that pass must [match every deformation](https://docs-alpha.unity3d.com/Manual/urp/features/motion-vectors-custom-shader.html) in the other passes. Stepped poses add a risk: motion is zero during a hold, then jumps, which may cause pulsing or ghosting (hypothesis, E6).

### Measuring stability

1. **Still test.** Freeze camera, light and pose. Consecutive frames must be identical, except for grain.
2. **Motion test.** Warp frame N to N+1 with motion vectors, mask newly revealed pixels, then count the share of pixels whose brightness still changes by more than 8%. Subtract the unstyled render’s score. The result is *excess flicker*.
3. **Held-pose test.** Score stepped animation only inside holds, so intended pose changes do not count as flicker.

Do not use the average difference as the score. On the MakeHuman test it rated baked and screen-fixed strokes almost equal (0.65% against 0.61%), while jumping pixels differed sevenfold. An average hides pops.

Thresholds are set after E0 and E2 supply real distributions. Until then, the rule is no visible pop in a side-by-side review at normal speed.

## Rendering architecture and contracts

One shared material library produces the style; every other system feeds it or decorates its result.

*[figure in the online doc: ]*

### Pipeline choice

| Option | Verdict | Reason |
| --- | --- | --- |
| URP Forward | **Start here** | Few lights, MSAA available, smallest number of targets |
| URP Forward+ | Test in E0 | Needed for the GPU Resident Drawer, which covers [Mesh Renderers only](https://docs.unity3d.com/6000.3/Documentation/Manual/urp/gpu-resident-drawer.html), so it would help the set but not skinned characters |
| URP Deferred | No | Extra targets cost bandwidth, and a G-buffer limits custom lighting |
| HDRP | No | Its fixed overhead is a poor match for an integrated GPU |
| Custom pipeline | Later, if forced | High upkeep; needs a proven URP blocker |

Write custom passes against Render Graph from day one. Unity 6.3 [turns it on by default](https://discussions.unity.com/t/render-graph-updates-in-unity-6-3/1668122), including for upgraded projects.

### Module evaluation

| System in the brief | Decision |
| --- | --- |
| Custom lighting, NPR materials, painterly surface, halftone and hatching | Merge into the material library as four ordered stages |
| Artistic shadows | Part of the lighting stage; stroke height breaks up the shadow edge |
| Selective lines | Separate geometry pass |
| Stylized animation | Separate C# system; talks to rendering only through the skeleton and smear data |
| Artistic effects | Separate; shares the ramps and step clock |
| Artistic post | One composite pass |
| Temporal stabilization | Not a pass. It is a rule each pattern must meet, checked by the harness |
| Profiling, quality scaling | Shared services, built first |

### The shading contract

Each stage reads and writes only these structures. A stage can be swapped or switched off without touching its neighbors.

```
struct NprSurface {
    half3 albedo;
    half3 normalWS;        // geometric or normal-mapped
    half3 strokeNormalWS;  // constant across one stroke
    half  strokeHeight;    // 0..1, breaks up tone edges
    half  strokeId;        // 0..1, drives color variation
    half  smoothness;
    float2 patternUV;      // surface-anchored, full precision
};

struct NprTone {
    half  key;             // 0..1 after shadow and stroke breakup
    half3 diffuse;         // ramp color x light
    half3 specular;
    half3 ambient;         // lightmap or probe
};

NprTone EvaluateLighting(NprSurface s, NprMaterial m, Light key);
half3   ApplyGraphic(NprSurface s, NprTone t, NprMaterial m);
half3   MixPigment(half3 paint, NprSurface s, NprMaterial m);
```

**The central idea** is in `EvaluateLighting`. It shades with a blend of the smooth normal and the stroke normal, so each stroke takes one tone, as if a painter had mixed it. Stroke height then shifts the shadow threshold, giving a ragged brush edge instead of a cel line.

### Contract rules

- All materials keep one identical constant buffer layout, so the SRP Batcher stays effective.
- One vertex deformation function serves every pass.
- A new render target needs the Architect’s approval and a stated cost in MiB and ms.
- Shader keywords are capped at six per shader; other switches are constants.

### Quality tiers

| Feature | Low | Medium (laptop target) | High |
| --- | --- | --- | --- |
| Render scale | 0.8 | 1.0 | 1.0 |
| Stroke scales | 1 | 2 | 2 |
| Halftone, hatching | Hero only | Hero and props | All |
| Silhouette cards | Off | Hero only | All characters |
| Contours | Hero | All characters | Characters and key props |
| Antialiasing | MSAA 2x | MSAA 2x | MSAA 4x or TAA |

## Automated asset pipeline

The stroke data can be generated with no manual art. A Blender Python script baked it for four CC0 characters in 27 to 32 seconds each, on a two-core CPU, at 2048 × 2048.

### What the painterly material needs

| Requirement | Generated by | Status |
| --- | --- | --- |
| UVs with no overlap | Overlap check; automatic unwrap into UV0 if it fails, source layout kept in UV1 | Tested: three characters had 75 to 84% overlap and were rebuilt |
| Stroke normal, height and ID | Strokes scattered on the surface, then evaluated in 3D per texel | Tested |
| Stroke direction | Principal curvature, smoothed over the mesh | Tested |
| Stroke size | Shrinks where curvature is high | Tested; without it, strokes erased the eyes |
| Tangents matching the map | Written into the FBX | Tested by re-importing into Blender, not Unity |
| Rig, weights, clips | Carried through the bake | Tested by measuring vertex movement after re-import; weapons attached to bones are converted to skinning |
| Outline normals and width | Averaged normals and curvature into vertex channels | Not built; needed for E4 |
| Hatch and dither textures | Generated by script | Not built; needed for E3 |
| Unity import settings | Asset postprocessor (linear color, BC7, tangents) | Written; not yet run in Unity |

Evaluating strokes in 3D is what makes automation practical. A stroke crosses a UV seam without a break, so an ugly automatic unwrap still works.

### First evidence on look and stability

This is an offline CPU preview, not Unity. It has no cast shadows, skinning or albedo textures.

*[figure in the online doc: Same light, same models. Baked strokes keep the volume that cel shading flattens. Models: MakeHuman base mesh and KayKit Knight, both CC0.]*

The stability test orbits the camera by 0.5° per frame for nine frames. It compares strokes baked on the surface with the same kind of strokes fixed to the screen.

| Character | Triangles | Strokes | Jumping pixels, baked | Jumping pixels, screen-fixed |
| --- | --- | --- | --- | --- |
| MakeHuman base | 26,756 | 8,587 | 0.14% | 1.04% |
| Knight | 6,808 | 26,412 | 0.92% | 5.69% |
| Mage | 5,683 | 24,390 | 0.52% | 5.02% |
| Barbarian | 6,543 | 26,271 | 0.68% | 3.84% |

Baked strokes had 5.6 to 9.7 times fewer jumping pixels, defined as a brightness change above 8% after motion is removed. The smooth-shaded baseline scores 0.01 to 0.26%.

**Known weak spots:** low-poly models with hard edges look noisier than smooth ones.

### Strokes on a moving character

Strokes stay attached to the skin through idle, run and attack clips. This offline test animates the Knight in a generated courtyard at 30 FPS while the camera orbits.

| Clip | Jumping pixels, smooth shading | Jumping pixels, strokes | Added by strokes |
| --- | --- | --- | --- |
| Idle | 1.31% | 2.64% | 1.33 points |
| Run | 1.82% | 3.69% | 1.87 points |
| Diagonal slash | 3.10% | 5.15% | 2.05 points |
| Overhead chop | 4.00% | 6.21% | 2.21 points |

A proposed starting limit is 2.5 points of excess flicker per clip. Revise it once the same clips are measured in Unity.

### Which character to use

| Source | License | Use it for |
| --- | --- | --- |
| [Quaternius Universal Base Characters](https://quaternius.itch.io/universal-base-characters) with [fantasy outfits](https://quaternius.itch.io/modular-character-outfits-fantasy) | CC0 | **Demo character.** About 13,000 triangles, humanoid rig, made for retargeting |
| Quaternius animation libraries, [first](https://quaternius.itch.io/universal-animation-library) and [second](https://quaternius.com/packs/universalanimationlibrary2.html) | CC0 | Locomotion from the first, melee combos from the second |
| [MakeHuman base mesh](https://github.com/makehumancommunity/mpfb2) through its Blender extension | CC0 assets, GPL code | Scripted body generation later |
| [Blender Studio characters](https://studio.blender.org/characters/snow/) | CC-BY, credit required | A higher-quality look target; the film-style rig needs conversion |
| [Mixamo](https://helpx.adobe.com/gr_en/creative-cloud/faq/mixamo-faq.html) | Free in games; [raw files cannot be redistributed](https://community.adobe.com/t5/mixamo-discussions/mixamo-faq-licensing-royalties-ownership-eula-and-tos/m-p/13234775) | Fallback clips, kept out of any public repository |
| [KayKit Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) (knight, mage, barbarian above) | CC0 | Pipeline tests only; proportions are too cartoonish |

The Quaternius pack has not been run through the bake yet.

### What automation will not solve yet

The script gives consistent brushwork, not taste. Face design, costume and color choices still decide whether a frame looks like a film. Defer generated characters until the demo proves the renderer, then hold any generated mesh to the same checks: clean topology, humanoid rig, clear license.

## Stylized animation

Gameplay reads a continuous skeleton every tick. A second skeleton, the only one rendered, copies that pose when its step clock fires.

1. **Simulation.** Input, root motion, hitboxes and physics run on the gameplay skeleton at a fixed tick.
2. **Step clock.** Each bone group has a rate. When it fires, the group’s current pose is copied to the render skeleton; otherwise the last pose holds.
3. **Embellishment.** Smears, stretch and silhouette exaggeration apply to the render skeleton and vertex shader only.
4. **Camera.** Follows the gameplay root every frame.

### Step rates must be rebased to 30 FPS

Film steps divide 24 frames per second. Copying those timings to a 30 FPS display gives uneven holds, so rates are defined in display frames.

| Step | Film at 24 FPS | Prototype at 30 FPS |
| --- | --- | --- |
| Ones | 41.7 ms | 33.3 ms |
| Twos | 83.3 ms | 66.7 ms |
| Threes | 125 ms | 100 ms |

### Rules that protect combat feel

- A state change (attack, dodge, hit reaction) breaks the hold at once, so stepping adds no input delay.
- Step boundaries snap to contact frames. The rendered pose always matches the hitbox on the first active frame.
- The player and the enemy’s wind-up stay on ones or twos. Threes are for recoveries, effects and finishers.
- Locomotion stays on ones until a test shows acceptable foot sliding. A smooth root under a stepped pose makes feet slip.

### Smears and effects

- **Smears:** a vertex offset along bone velocity, masked by vertex color and tagged per attack. The same function runs in the color, shadow, outline and motion-vector passes.
- **Hero smears:** authored blend shapes, limited to a few signature attacks.
- **Combat effects:** hand-drawn flipbooks on tight meshes, with their own step clock.

**Cost to watch:** the pose copy and doubled skeleton. The target is under 0.5 ms of CPU for two characters (hypothesis, E7).

## Agents and development loop

Four agents and one test harness cover the eleven roles in the brief. A role becomes its own agent only if it needs independent judgement or a separate context; everything else is a playbook the Engineer loads.

| Agent | Absorbs these roles | Produces | Judged on |
| --- | --- | --- | --- |
| **Architect** | Principal Rendering Architect | Experiment spec, contract changes, merge decision | Budgets held, contracts stable |
| **Researcher** | Rendering Research | Technique note with sources and evidence labels | Every claim traceable |
| **Engineer** | Shader, Technical Art, Character, Environment, Animation, VFX | Branch with one isolated change and its toggle | Compiles, passes tests, meets spec |
| **Visual Critic** | Visual Critic | Ranked defects with frame and region | Agreement with your rankings |

**GPU Performance and Automated Testing are code, not agents.** Pass or fail against a budget needs a script. The Engineer reads the report when it fails.

### Visual Critic remit

The critic judges rendered frames and sequences against a written rubric. Code that compiles is never grounds for approval.

| Verdict | Given when | What happens |
| --- | --- | --- |
| **Approve** | Every visual criterion in the spec is met | Merges only if technical and performance checks also pass |
| **Refine** | Fixable defects | Returns with frame, region, likely cause and requested change |
| **Reject** | A kill condition is met, or the approach cannot meet the criteria | Architect closes or redesigns the experiment |

**Rubric.** Each axis scores 0 to 4 against reference frames. Approval needs at least 3 on every axis the spec lists, and no axis below the current best.

| Axis | A 4 looks like | A 0 looks like |
| --- | --- | --- |
| Volume | Form reads clearly from light alone | Flat or banded |
| Stroke quality | Strokes follow the form and vary in size | Noise or a repeated texture |
| Color and light | Shadows carry color; focus is clear | Gray shadows, even lighting |
| Graphic accents | Dots and lines support the tone | Overlay pasted on top |
| Motion | Strokes travel with the surface | Swimming or popping |
| Readability | Silhouette and action read at once | Character lost in texture |

- **Input:** captures, spec criteria, rubric and reference board. It does not see code, author notes or performance results.
- **Sequences:** it watches full clips and frame strips. The stability score is a separate technical check that its opinion cannot waive.
- **Order bias:** comparisons run twice with the order swapped. A flipped verdict becomes Refine.

These limits are there because multimodal judges show [position bias, hallucination and inconsistent verdicts](https://arxiv.org/pdf/2402.04788.pdf). Before its votes count, the critic ranks 30 pairs you have already ranked. Below 80% agreement, its approvals wait for your confirmation.

### The loop

1. **Research.** Researcher writes the technique note.
2. **Hypothesis and criteria.** Architect writes the spec: visual criteria, budget in ms and MB, and a kill condition. Criteria are frozen before any code.
3. **Implement.** Engineer changes one thing behind one toggle.
4. **Build and run.** Harness builds a standalone Player on the laptop and plays the scripted path.
5. **Capture.** Stills, clips, stability scores and timings land in one run folder.
6. **Gate 1, technical.** Compile, tests and stability score.
7. **Gate 2, performance.** Time, bandwidth and memory budgets.
8. **Gate 3, visual.** The critic approves, asks for refinement or rejects.
9. **Merge.** Needs all three gates. None can override another.

You review milestones, settle disputes and own the rubric.

**Stop rule:** after four loops without passing, or when the kill condition is met, the Architect closes the experiment and records why.

### Interfaces

Agents exchange files in Git, never chat history. Each run folder holds `spec.md`, `metrics.json`, `captures/`, `critic.json` and `decision.md`, named by commit.

Cloud agents write code, but the laptop must run every performance test. Capture jobs must not pass `-nographics`, since that flag [skips graphics device setup](https://docs.unity3d.com/2018.4/Documentation/Manual/CommandLineArguments.html). Unity’s [Graphics Test Framework](https://docs.unity3d.com/Packages/com.unity.testframework.graphics@9.0/manual/test-authoring/running-graphics-tests.html) already saves reference, result and difference images, so regression tests use it.

## Experiments and milestones

The technical demonstration needs only E0, E1, E2, E3 and E6. E4, E5 and E7 wait for its go decision. Each experiment has its own toggle and side-by-side view, and “you prefer it” means critic approval once the critic is calibrated.

| ID | Question | Accept when | Kill or change when |
| --- | --- | --- | --- |
| E0 | What can this laptop sustain? | Harness gives repeatable numbers: three runs within 5% at p95 | Plain URP scene exceeds 15 ms GPU: cut resolution scale or scene scope |
| E1 | Do warped ramps keep volume without looking cel-shaded? | You prefer it to URP Lit; cost under 0.5 ms over E0 | Terminator reads as bands |
| E2 | Does per-stroke lighting read as paint in motion? | You prefer it to E1 on a turntable and a run cycle; under 1.5 ms extra | Reads as a noisy normal map after four loops |
| E3 | Do halftone and hatching sit inside the lighting? | Still test passes; no visible swimming on the camera path | Shimmer remains with antialiased dots |
| E4 | Which materials deserve lines? | Contours stable from 2 to 15 m; under 1 ms | Lines flatten the volume gained in E2 |
| E5 | Do silhouette cards and environment strokes earn their cost? | Critic and you prefer it; under 2.5 ms | Overdraw breaks the budget on Medium |
| E6 | MSAA or TAA? | Lower excess flicker with no ghosting on stepped poses | Neither: fix patterns, then retest |
| E7 | Does stepping survive real control? | No added input delay; hit frames match hitboxes | Players notice foot sliding on ones |

### Milestone 1: technical demonstration

1. One CC0 character with idle, walk, run and one attack clip
2. One small set, third-person camera, basic movement
3. Two lighting setups that switch at runtime
4. Toggles for ramps, strokes, halftone and hatching, with split-screen comparison
5. Automated harness and on-screen timings
6. Scripted asset path from source model to Unity, with no manual step

**Go decision, all four required:**

| Question | Go when |
| --- | --- |
| Rendering technology | Every technique runs in one URP forward pass plus one composite |
| Visual fidelity | Critic scores at least 3 on every axis, and you agree |
| Temporal coherence | Strokes pass the stability check while walking, running and attacking |
| Performance | p99 at or below 33.33 ms after warm-up, on the laptop |

A no on visual fidelity stops the project before any character investment. A no on performance alone triggers the Low tier first.

### Milestone 2: combat arena (only after a go)

1. Second character and a small arena
2. Light attack, heavy attack, dodge and hit reaction, all with step data
3. Smears, impact frames and flipbook effects
4. Combat camera with lock-on
5. **Gate:** the same p99 in the worst-case exchange, and a blind tester can read every enemy wind-up

### First working session

1. Run the quick smoke test from the NprLab project and fix anything Unity reports.
2. Run the full measurement: 10-minute warm-up, then three 60-second runs each of URP Lit, ramp and strokes.
3. Replace the GPU budget table with the measured figures, and set the excess flicker limit.
4. Bake the Quaternius character and repeat E2 on it.

## Risks, open questions and evidence limits

The largest risk is now performance: the look holds up offline, but its cost on the laptop has not been measured.

| Risk | Early sign | Response |
| --- | --- | --- |
| Per-stroke lighting looks like noise | E2 rejected twice | Tune stroke size and strength in the bake script; try a smoother model |
| Laptop throttles in long sessions | p99 climbs after warm-up | Lower the clock target in the budget; drop to the Low tier |
| Too many styles at once | Critic flags readability | One graphic accent per material, maximum |
| Shader variants multiply | Build time and memory climb | Cap keywords; strip unused variants in the build |
| Agents optimize for the critic | Scores rise, you disagree | Recalibrate on 30 fresh pairs |

### Questions for you

1. What do the PowerShell command and CPU-Z report for memory speed and channel mode?
2. Is 30 FPS acceptable for the final game’s combat, or only for the prototype?

### Limits of this research

- Four sources were read through extracted summaries of the full page or paper: the fin textures paper, both befores & afters articles and the dithering repository. The others were checked from abstracts, documentation excerpts or search extracts.
- The SIGGRAPH talks on [Spider-Verse linework](https://history.siggraph.org/learning/linework-in-spider-man-across-the-spider-verse-by-grochola-maccari-lee-and-boulet-gilly), [Spider-Verse compositing](https://history.siggraph.org/learning/non-photorealistic-compositing-of-the-spider-verse-by-davignon-and-st-clair/) and [Puss in Boots](https://history.siggraph.org/?p=131616) were located but not read in full. They are the Researcher’s first task.
- GDC talks and Pixar’s rendering papers were not surveyed in depth.
- The stroke bake was run in Blender 5.3 and previewed on a CPU. The Unity project for E0 to E2 is written, type-checked, and opens and plays in the Unity editor on the target laptop. No standalone build or measurement yet.
