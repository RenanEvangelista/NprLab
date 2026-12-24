using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>Runs one frame of the fight in a fixed order: commands, simulation, animation, camera, HUD, shader globals.</summary>
    public sealed class FightDirector : MonoBehaviour
    {
        const long MaxFrameUs = 100000;                  // after a stall the fight slows down instead of jumping

        public TextAsset fightJson;
        public LabController lab;
        [Tooltip("Roots moved by the simulation. Their starting height is the floor.")] public Transform heroineBody, enemyBody;
        [Tooltip("IFightPresenter components, in order: animators, camera, HUD.")] public MonoBehaviour[] presenters = Array.Empty<MonoBehaviour>();
        public int seed = 1;
        [Tooltip("The enemy only stands there and takes hits; the fight never ends. Turn off for the real fight.")] public bool practiceTarget = true;
        [Tooltip("Version 7: cyclone, comet and ultimate wait for their clips. Turn off to have the whole kit back, HUD included.")] public bool shortKit = true;

        long emptySinceMs = -1;

        IFightPresenter[] bound;
        IFightEffects effects;
        ICameraRig rig;
        float heroineFloor, enemyFloor;

        public FightSim Sim { get; private set; }

        /// <summary>Replace it to play a scripted fight.</summary>
        public IFightCommands Commands { get; set; } = new PlayerCommands();

        void Awake()
        {
            var data = FightData.FromJson(fightJson.text);
            Sim = new FightSim(data, new TargetBrain(data), seed) { EnemyCanDie = !practiceTarget, ShortKit = shortKit };      // the real fight plugs EnemyBrain here
            heroineFloor = heroineBody.position.y; enemyFloor = enemyBody.position.y;
        }

        void Start()
        {
            bound = new IFightPresenter[presenters.Length];
            for (int i = 0; i < presenters.Length; i++)
            {
                bound[i] = presenters[i] as IFightPresenter ?? throw new InvalidOperationException($"Presenter {i} is not an IFightPresenter");
                rig ??= presenters[i] as ICameraRig;
                effects ??= presenters[i] as IFightEffects;
                bound[i].Bind(Sim);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            var input = Commands.Read(rig?.YawDeg ?? 200f);
            Sim.EnemyOnScreen = rig == null || rig.IsOnScreen(enemyBody.position + Vector3.up);
            if (practiceTarget && Commands.FillEnergy) Sim.FillEnergy();
            if (effects != null) effects.Visible = Commands.Effects;
            Sim.Advance(Math.Min((long)(dt * 1e6 + 0.5), MaxFrameUs), input);

            if (practiceTarget) RefillTarget();

            Place(heroineBody, FighterId.Heroine, heroineFloor);
            Place(enemyBody, FighterId.Enemy, enemyFloor);
            for (int i = 0; i < bound.Length; i++) bound[i].Present(dt);
            if (lab != null) lab.UpdateFrame();
        }

        void RefillTarget()
        {
            if (Sim.Get(FighterId.Enemy).Health > 0 || Sim.TimeMs < emptySinceMs) emptySinceMs = -1;
            else if (emptySinceMs < 0) emptySinceMs = Sim.TimeMs;
            else if (Sim.TimeMs - emptySinceMs >= Sim.Data.TargetRefillMs) Sim.RefillEnemy();
        }

        void Place(Transform body, FighterId id, float floor)
        {
            var view = Sim.Get(id);
            body.SetPositionAndRotation(view.Position + Vector3.up * floor, Quaternion.Euler(0f, view.FacingDeg, 0f));
        }
    }
}
