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
        string[] names = Array.Empty<string>();          // AnimationClip.name allocates on every read

        void OnEnable()
        {
            if (clips.Length == 0) return;
            var animator = GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("NprLab.ClipPlayer");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, clips.Length);
            names = Array.ConvertAll(clips, c => c != null ? c.name : "");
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
            int i = IndexOf(clipName);
            if (i < 0) return false;
            if (i == current && !fromStart) return true;
            if (current < 0) weights[i] = 1f;
            times[i] = 0; current = i; forcePose = true;
            return true;
        }

        /// <summary>Index of the first clip whose name ends like this, or -1.</summary>
        public int IndexOf(string clipName)
        {
            for (int i = 0; i < names.Length; i++) if (names[i].EndsWith(clipName, StringComparison.Ordinal)) return i;
            return -1;
        }

        /// <summary>
        /// Shows one exact frame at once, with no crossfade and no clock of its own. For callers that own the time, such as the fight.
        /// Do not mix with Play and Tick on the same character.
        /// </summary>
        public void Pose(int clip, float seconds)
        {
            if (!graph.IsValid() || clip < 0) return;
            for (int i = 0; i < clips.Length; i++) mixer.SetInputWeight(i, weights[i] = i == clip ? 1f : 0f);
            current = clip;
            double len = Math.Max(clips[clip].length, 0.01f);
            times[clip] = clips[clip].isLooping ? seconds % len : Math.Min(seconds, len);
            mixer.GetInput(clip).SetTime(times[clip]);
            graph.Evaluate(0f);
            PoseChanged?.Invoke();
        }

        public float NormalizedTime => current < 0 ? 1f : (float)(times[current] / Math.Max(clips[current].length, 0.01f));

        public string CurrentClip => current < 0 ? "" : names[current];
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
