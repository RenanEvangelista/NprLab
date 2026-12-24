# NPR Lab: the approved look in Unity

Unity 6.3 LTS (6000.3), URP 17.3. Everything needed is included: hero, animations, city, shaders.

## See it
Open the project in Unity and wait for the import. Run **NPR Lab > 1. Set up project**, then press Play.
1 Verse, 2 URP Lit, 3 Cel. WASD, Shift to run, left click to slash. Right drag orbits. T toggles poses on twos.

## Measure it
Close Unity, plug the laptop in, then from this folder:

    powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1 -Quick    # smoke test first
    powershell -ExecutionPolicy Bypass -File Tools\run_lab.ps1           # full protocol, about 20 minutes

Results go to `Results\<date>`: `metrics.json`, `stability.json`, `memory.json` and stills.

## Where the look lives
| File | What it does |
| --- | --- |
| `Shaders/VerseCore.hlsl` | All colour, halftone, hatching, sky, city, smear and grade rules. No Unity code |
| `Shaders/VerseHero.shader` | Character: painted lighting, ink contour, shadow, motion vectors |
| `Shaders/VerseCity.shader`, `VerseSky.shader`, `VerseSmear.shader` | Set, sky and sword arc |
| `Shaders/VerseComposite.shader` | The single fullscreen pass: colour plates slip, grade, grain |
| `Runtime/ClipPlayer.cs` | Holds poses on twos while gameplay time stays continuous |
| `Runtime/SwordSmear.cs` | Shape and timing of the sword arc |

Colour alpha stores how far the print plates slip at each pixel, so the composite needs no depth texture.

## Assets
Hero: original design built by script on the MakeHuman base mesh and rig (CC0). City: generated.
`python Tools/source/build_assets.py` rebuilds all of them; `CLAUDE.md` has the details and the project status.
