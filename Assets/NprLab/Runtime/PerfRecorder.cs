using System;
using System.Collections.Generic;
using Unity.Profiling;
using UnityEngine;

namespace NprLab
{
    [Serializable]
    public sealed class PerfRun
    {
        public string variant;
        public int run;
        public Distribution frameMs, gpuMs, cpuMainMs, cpuRenderMs;
        public bool gpuTimingAvailable;
        public double drawCalls, setPassCalls, triangles;
        public double renderTextureMB, textureMB, totalUsedMB, systemUsedMB;   // 0 = counter not available in this build
    }

    /// <summary>Collects one timed run. Lists are pre-sized so recording does not allocate.</summary>
    public sealed class PerfRecorder : IDisposable
    {
        readonly List<double> frame = new(16384), gpu = new(16384), main = new(16384), render = new(16384);
        readonly FrameTiming[] timing = new FrameTiming[1];
        ProfilerRecorder draws, passes, tris, rtMem, texMem, used, system;

        public PerfRecorder()
        {
            draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            rtMem = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Render Textures Bytes");
            texMem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Texture Memory");
            used = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            system = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        }

        public void Sample()
        {
            frame.Add(Time.unscaledDeltaTime * 1000.0);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) == 0) return;
            gpu.Add(timing[0].gpuFrameTime);
            main.Add(timing[0].cpuMainThreadFrameTime);
            render.Add(timing[0].cpuRenderThreadFrameTime);
        }

        public PerfRun Finish(string variant, int run)
        {
            const double MB = 1024 * 1024;
            var r = new PerfRun
            {
                variant = variant, run = run,
                frameMs = Distribution.From(frame), gpuMs = Distribution.From(gpu),
                cpuMainMs = Distribution.From(main), cpuRenderMs = Distribution.From(render),
                drawCalls = Last(draws), setPassCalls = Last(passes), triangles = Last(tris),
                renderTextureMB = Last(rtMem) / MB, textureMB = Last(texMem) / MB,
                totalUsedMB = Last(used) / MB, systemUsedMB = Last(system) / MB
            };
            r.gpuTimingAvailable = r.gpuMs.samples > frame.Count / 2;
            return r;
        }

        static double Last(ProfilerRecorder r) => r.Valid ? r.LastValue : 0;

        public void Dispose()
        {
            draws.Dispose(); passes.Dispose(); tris.Dispose(); rtMem.Dispose(); texMem.Dispose(); used.Dispose(); system.Dispose();
        }
    }
}
