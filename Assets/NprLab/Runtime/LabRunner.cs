using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace NprLab
{
    /// <summary>
    /// Unattended runs, started from the command line:
    ///   NprLab.exe -nprRun perf|capture -nprOut folder [-nprWarmup 600] [-nprRuns 3] [-nprSeconds 60] [-nprCap 0] [-nprVariants UrpLit,Verse]
    /// </summary>
    public sealed class LabRunner : MonoBehaviour
    {
        public LabController lab;
        public static bool Active { get; private set; }

        [Serializable] sealed class Machine
        {
            public string gpu, api, cpu, os, unity, resolution; public int systemMemoryMB, graphicsMemoryMB, frameCap; public bool developmentBuild; public float warmupSeconds;
        }
        [Serializable] sealed class PerfReport { public Machine machine; public List<PerfRun> runs = new(); }
        [Serializable] sealed class ClipScore { public string variant, clip; public int frames; public double poppingPercent, excessPoppingPercent, meanDifferencePercent; }
        [Serializable] sealed class StabilityReport
        {
            public Machine machine; public string stillTest; public bool motionDirectionAsExpected; public List<ClipScore> scores = new();
        }

        static string Arg(string name, string fallback)
        {
            var a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, name);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : fallback;
        }
        static float Number(string name, float fallback) =>
            float.TryParse(Arg(name, ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;

        void Start()
        {
            string mode = Arg("-nprRun", "");
            if (mode == "") return;
            Active = true;
            Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            StartCoroutine(Guard(mode == "perf" ? Perf() : Capture()));
        }

        /// <summary>A coroutine exception would otherwise leave the player open forever.</summary>
        static IEnumerator Guard(IEnumerator inner)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(inner);
            while (stack.Count > 0)
            {
                object next;
                try
                {
                    if (!stack.Peek().MoveNext()) { stack.Pop(); continue; }
                    next = stack.Peek().Current;
                }
                catch (Exception e) { Debug.LogException(e); Application.Quit(1); yield break; }
                if (next is IEnumerator nested) { stack.Push(nested); continue; }
                yield return next;
            }
            Application.Quit(0);
        }

        static Machine Describe(float warmup, int cap) => new()
        {
            gpu = SystemInfo.graphicsDeviceName, api = SystemInfo.graphicsDeviceType.ToString(), cpu = SystemInfo.processorType,
            os = SystemInfo.operatingSystem, unity = Application.unityVersion, resolution = $"{Screen.width}x{Screen.height}",
            systemMemoryMB = SystemInfo.systemMemorySize, graphicsMemoryMB = SystemInfo.graphicsMemorySize,
            developmentBuild = Debug.isDebugBuild, warmupSeconds = warmup, frameCap = cap
        };

        static List<LabVariant> Variants(string fallback)
        {
            var list = new List<LabVariant>();
            foreach (var s in Arg("-nprVariants", fallback).Split(',')) list.Add((LabVariant)Enum.Parse(typeof(LabVariant), s, true));
            return list;
        }

        string clip;
        void StepScene(float t, float dt)
        {
            string wanted = LabPath.ClipAt(t);
            bool ended = LabPath.IsAttack(wanted) && lab.character.NormalizedTime >= 1f;
            if (wanted != clip || ended) { lab.character.Play(wanted, true); clip = wanted; }
            lab.character.Tick(dt);
            lab.UpdateFrame();
            LabPath.Camera(t, lab.character.transform.position, lab.labCamera.transform);
        }
        void ResetScene() { lab.character.Restart(); clip = null; }

        IEnumerator Perf()
        {
            float warmup = Number("-nprWarmup", 600), seconds = Mathf.Min(Number("-nprSeconds", 60), LabPath.Duration);
            int runs = (int)Number("-nprRuns", 3), cap = (int)Number("-nprCap", 0);
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = cap > 0 ? cap : -1;
            yield return null; yield return null;
            var report = new PerfReport { machine = Describe(warmup, cap) };

            lab.SetVariant(LabVariant.Verse); ResetScene();
            for (float t = 0; t < warmup; t += Time.unscaledDeltaTime) { StepScene(t % LabPath.Duration, Time.unscaledDeltaTime); yield return null; }

            for (int r = 1; r <= runs; r++)                                   // interleaved, so slow thermal drift hits every variant equally
            foreach (var v in Variants("UrpLit,Verse"))
            {
                lab.SetVariant(v); ResetScene();
                for (float t = 0; t < 2f; t += Time.unscaledDeltaTime) { StepScene(t, Time.unscaledDeltaTime); yield return null; }
                ResetScene(); GC.Collect();
                yield return null;
                using var rec = new PerfRecorder();
                for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) { StepScene(t, Time.unscaledDeltaTime); rec.Sample(); yield return null; }
                report.runs.Add(rec.Finish(v.ToString(), r));
            }
            Write("metrics.json", JsonUtility.ToJson(report, true));
        }

        IEnumerator Capture()
        {
            const int W = 1280, H = 720; const float Step = 1f / 30f;
            string dir = OutDir();
            Time.captureDeltaTime = Step;
            var color = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "NprColor" };
            var auxRt = new RenderTexture(W, H, 0, GraphicsFormat.R32G32B32A32_SFloat) { name = "NprAux" };
            color.Create(); auxRt.Create();
            var auxHandle = RTHandles.Alloc(auxRt);
            AuxCaptureFeature.Target = auxHandle;
            lab.labCamera.targetTexture = color;
            var colorTex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            var auxTex = new Texture2D(W, H, TextureFormat.RGBAFloat, false, true);
            var endOfFrame = new WaitForEndOfFrame();
            var report = new StabilityReport { machine = Describe(0, 30) };
            var baseline = new Dictionary<string, double>();
            float sign = 1f; bool signKnown = false;

            // windows of 1.5 s inside each beat of the path
            var windows = new (string name, float start)[] { ("idle", 2), ("walk", 11), ("run", 22), ("slash", 30), ("slash_close", 39), ("run_far", 49) };
            try
            {
                lab.SetVariant(LabVariant.Verse); ResetScene();
                StepScene(2f, 0f); yield return endOfFrame; yield return endOfFrame;
                var still = Luminance(color, colorTex); yield return endOfFrame;
                report.stillTest = StabilityMeter.Identical(still, Luminance(color, colorTex)) ? "pass" : "FAIL: frames differ with everything frozen";

                foreach (var v in Variants("UrpLit,Verse,Cel"))
                foreach (var (name, start) in windows)
                {
                    lab.SetVariant(v); ResetScene();
                    float[] pl = null, pa = null; double pop = 0, mean = 0; int n = 0;
                    for (int f = 0; f < 45; f++)
                    {
                        float t = start + f * Step;
                        StepScene(t, Step);
                        yield return endOfFrame;
                        var l = Luminance(color, colorTex); var a = ReadAux(auxRt, auxTex);
                        if (f == 22) File.WriteAllBytes(Path.Combine(dir, $"{name}_{v}.png"), colorTex.EncodeToPNG());
                        if (f >= 3)                                       // first frames have no valid previous pose
                        {
                            if (!signKnown)
                            {   // the correct vertical motion direction always matches better; verify instead of assuming
                                double up = StabilityMeter.Compare(pl, pa, l, a, W, H, 1f).meanDifference, down = StabilityMeter.Compare(pl, pa, l, a, W, H, -1f).meanDifference;
                                if (Math.Abs(up - down) > 1e-5) { sign = up <= down ? 1f : -1f; signKnown = true; report.motionDirectionAsExpected = sign > 0; }
                            }
                            var s = StabilityMeter.Compare(pl, pa, l, a, W, H, sign);
                            pop += s.poppingShare; mean += s.meanDifference; n++;
                        }
                        pl = l; pa = a;
                    }
                    double percent = 100 * pop / n;
                    if (v == LabVariant.UrpLit) baseline[name] = percent;
                    report.scores.Add(new ClipScore
                    {
                        variant = v.ToString(), clip = name, frames = n, poppingPercent = percent, meanDifferencePercent = 100 * mean / n,
                        excessPoppingPercent = baseline.TryGetValue(name, out double b) ? percent - b : -1
                    });
                }
                Write("stability.json", JsonUtility.ToJson(report, true));
            }
            finally
            {
                AuxCaptureFeature.Target = null; lab.labCamera.targetTexture = null; Time.captureDeltaTime = 0;
                auxHandle.Release(); color.Release(); auxRt.Release();
            }
        }

        static float[] Luminance(RenderTexture rt, Texture2D tex)
        {
            Read(rt, tex);
            var px = tex.GetRawTextureData<Color32>(); var l = new float[px.Length];
            for (int i = 0; i < l.Length; i++) { Color32 c = px[i]; l[i] = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) / 255f; }
            return l;
        }
        static float[] ReadAux(RenderTexture rt, Texture2D tex) { Read(rt, tex); return tex.GetRawTextureData<float>().ToArray(); }
        static void Read(RenderTexture rt, Texture2D tex)
        {
            var old = RenderTexture.active; RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false); tex.Apply(false);
            RenderTexture.active = old;
        }

        static string OutDir() { string d = Path.GetFullPath(Arg("-nprOut", "npr_out")); Directory.CreateDirectory(d); return d; }
        static void Write(string file, string json) { File.WriteAllText(Path.Combine(OutDir(), file), json); Debug.Log("NPR Lab wrote " + file); }
    }
}
