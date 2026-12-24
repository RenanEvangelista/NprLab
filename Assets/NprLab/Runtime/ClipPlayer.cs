using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace NprLab
{
    /// <summary>
    /// Plays clips by name with a crossfade. Time only advances through Tick, so captures are repeatable.
    /// The visible pose is stepped: it refreshes at PosesPerSecond, or at once when the action changes.
    /// NormalizedTime and ClipTime stay continuous, so gameplay never waits for a held drawing.
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class ClipPlayer : MonoBehaviour
    {
        public AnimationClip[] clips = Array.Empty<AnimationClip>();
        [Range(0.02f, 0.5f)] public float fadeSeconds = 0.10f;
        [Tooltip("12 = on twos at film rate. 0 = every frame.")] public float posesPerSecond = 12f;
        public event Action PoseChanged;

        float sincePose;
        bool forcePose;

        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        int current = -1;
        float[] weights;
        double[] times;

        void OnEnable()
        {
            if (clips.Length == 0) return;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("NprLab.ClipPlayer");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            for (int i = 0; i < clips.Length; i++)
            {
                var p = AnimationClipPlayable.Create(graph, clips[i]);
                p.SetApplyFootIK(false);
                graph.Connect(p, 0, mixer, i);
            }
            AnimationPlayableOutput.Create(graph, "Pose", animator).SetSourcePlayable(mixer);
            graph.Play();
            Restart();
        }

        void OnDisable() { if (graph.IsValid()) graph.Destroy(); }

        /// <summary>Returns to a known state: first clip, time zero, no blend in progress.</summary>
        public void Restart()
        {
            weights = new float[clips.Length];
            times = new double[clips.Length];
            current = -1;
            forcePose = true;
        }

        public bool Play(string clipName, bool fromStart = false)
        {
            int i = Array.FindIndex(clips, c => c != null && c.name.EndsWith(clipName, StringComparison.Ordinal));
            if (i < 0) return false;
            if (i == current && !fromStart) return true;
            if (current < 0) weights[i] = 1f;
            times[i] = 0; current = i; forcePose = true;
            return true;
        }

        public float NormalizedTime => current < 0 ? 1f : (float)(times[current] / Math.Max(clips[current].length, 0.01f));

        public string CurrentClip => current < 0 ? "" : clips[current].name;
        public float ClipTime => current < 0 ? 0f : (float)times[current];

        public void Tick(float dt)
        {
            if (!graph.IsValid() || current < 0) return;
            for (int i = 0; i < clips.Length; i++)
            {
                weights[i] = Mathf.MoveTowards(weights[i], i == current ? 1f : 0f, dt / fadeSeconds);
                if (weights[i] > 0f) times[i] += dt;
                double len = Math.Max(clips[i].length, 0.01f);
                var p = mixer.GetInput(i);
                p.SetTime(clips[i].isLooping ? times[i] % len : Math.Min(times[i], len));
                mixer.SetInputWeight(i, weights[i]);
            }
            sincePose += dt;
            float hold = posesPerSecond > 0f ? 1f / posesPerSecond : 0f;
            if (!forcePose && sincePose + 1e-4f < hold) return;
            sincePose = forcePose || hold <= 0f ? 0f : sincePose % hold;
            forcePose = false;
            graph.Evaluate(0f);
            PoseChanged?.Invoke();
        }
    }
}
