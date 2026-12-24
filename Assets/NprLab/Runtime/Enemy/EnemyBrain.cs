using System;
using UnityEngine;

namespace NprLab.Combat
{
    /// <summary>
    /// Decides what the enemy wants: approach, circle or attack. Rules in Docs/combat/ficha.md, sections 5 and 6.
    /// It never moves, turns or hits anything: FightSim does. Same seed and same contexts give the same decisions.
    /// Slice A only draws E_FAST.
    /// </summary>
    public sealed class EnemyBrain : IEnemyBrain
    {
        const long Never = -1;

        readonly EnemyBrainConfig _cfg;
        readonly float _circleBand, _minX, _maxX, _minZ, _maxZ;

        uint _rng;
        ActionId _card;
        bool _attackSent;
        int _waitMs;
        long _waitUntil, _approachSince, _offscreenSince, _lastTime;
        Vector3 _lastTarget;
        float _circleRadius;
        int _circleSide;

        public EnemyBrain(EnemyBrainConfig config, int seed)
        {
            _cfg = config ?? throw new ArgumentNullException(nameof(config));
            if (config.Attacks == null || config.Attacks.Length == 0)
                throw new ArgumentException("No enemy attacks in the config.", nameof(config));

            // The width of the circling band is his natural stride: how far ahead he aims while circling.
            // Half of it is how far he stays from the floor edge.
            _circleBand = config.CircleMaxM - config.CircleMinM;
            float margin = _circleBand * 0.5f;
            _maxX = config.FloorSizeX * 0.5f - margin;
            _minX = -_maxX;
            _minZ = config.FloorCenterZ - config.FloorSizeZ * 0.5f + margin;
            _maxZ = config.FloorCenterZ + config.FloorSizeZ * 0.5f - margin;
            Reset(seed);
        }

        public void Reset(int seed)
        {
            // Spreads nearby seeds apart; xorshift cannot start at zero.
            _rng = unchecked((uint)seed * 2654435769u) ^ 0x9E3779B9u;
            if (_rng == 0) _rng = 1;

            _attackSent = false;
            _waitMs = 0;
            _waitUntil = 0;
            _approachSince = _offscreenSince = _lastTime = Never;
            _card = DrawCard();
            PickCircle();
        }

        public EnemyIntent Decide(in BrainContext c)
        {
            Vector3 self = Flat(c.Self.Position), target = Flat(c.Target.Position);
            Vector3 targetVelocity = Vector3.zero;
            if (_lastTime != Never && c.TimeMs > _lastTime)
                targetVelocity = (target - _lastTarget) * (1000f / (c.TimeMs - _lastTime));
            _lastTarget = target;
            _lastTime = c.TimeMs;

            if (!c.CanAct || c.Target.Action == ActionId.H_DEATH) return Stay();

            // First call after an attack: recovery, or the reaction that interrupted it, is over. The wait starts now.
            if (_attackSent)
            {
                _attackSent = false;
                _waitUntil = c.TimeMs + _waitMs;
                _card = DrawCard();
                PickCircle();
            }

            // Rule 5 of section 6: never start on a heroine who is down.
            if (c.TimeMs < _waitUntil || c.Target.Action == ActionId.H_HIT_HEAVY)
            {
                _approachSince = _offscreenSince = Never;
                return Circle(self, target, _circleRadius);
            }

            if (c.OnScreen) _offscreenSince = Never;
            else if (_offscreenSince == Never) _offscreenSince = c.TimeMs;

            EnemyAttackRule rule = Rule(_card, c.Phase);
            float distance = (target - self).magnitude;
            if (distance <= rule.UseDistanceM)
            {
                _approachSince = Never;
                if (!c.OnScreen && !MayAttackFromOffscreen(_card, c.TimeMs))
                    return Circle(self, target, _cfg.CircleMinM); // walks around her until the camera sees him
                _attackSent = true;
                _waitMs = rule.WaitMs;
                _offscreenSince = Never;
                return new EnemyIntent { Action = rule.Id };
            }

            if (_approachSince == Never) _approachSince = c.TimeMs;
            Vector3 goal = target;
            if (c.TimeMs - _approachSince >= _cfg.ApproachMaxMs)
            {
                // Slice B: swap here for the next card that fits this distance.
                // With no card that fits he keeps walking, but now cuts her off instead of trailing behind.
                goal = ClampToFloor(target + targetVelocity * (distance / _cfg.MoveSpeed));
            }
            return MoveTowards(self, goal);
        }

        /// <summary>
        /// Where the shuffled bag of section 6 goes, using NextRandom so the seed still rules:
        /// phase 1 with 6 cards, phase 2 with its pairs and fase2_par_espera.
        /// </summary>
        ActionId DrawCard() => ActionId.E_FAST;

        bool MayAttackFromOffscreen(ActionId attack, long now) =>
            (attack == ActionId.E_FAST || attack == ActionId.E_HEAVY) && now - _offscreenSince >= _cfg.OffscreenWaitMs;

        EnemyAttackRule Rule(ActionId id, int phase)
        {
            for (int i = 0; i < _cfg.Attacks.Length; i++)
                if (_cfg.Attacks[i].Id == id && _cfg.Attacks[i].Phase == phase) return _cfg.Attacks[i];
            throw new InvalidOperationException("Attack missing from the enemy config for this phase.");
        }

        void PickCircle()
        {
            _circleSide = (NextRandom() & 1) == 0 ? 1 : -1;
            _circleRadius = _cfg.CircleMinM + _circleBand * (NextRandom() % 1001 / 1000f);
        }

        /// <summary>Aims at a point further along the circle, kept inside the floor. At an edge he slides along it or turns back.</summary>
        EnemyIntent Circle(Vector3 self, Vector3 target, float radius)
        {
            Vector3 goal = CirclePoint(self, target, radius, _circleSide);
            float room = (goal - self).magnitude;
            if (room < _circleBand * 0.5f)
            {
                Vector3 other = CirclePoint(self, target, radius, -_circleSide);
                if ((other - self).magnitude > room)
                {
                    _circleSide = -_circleSide;
                    goal = other;
                }
            }
            return MoveTowards(self, goal);
        }

        Vector3 CirclePoint(Vector3 self, Vector3 target, float radius, int side)
        {
            Vector3 away = self - target;
            float angle = Mathf.Atan2(away.z, away.x) + side * _circleBand / radius;
            return ClampToFloor(target + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius);
        }

        Vector3 ClampToFloor(Vector3 p) => new Vector3(Mathf.Clamp(p.x, _minX, _maxX), 0f, Mathf.Clamp(p.z, _minZ, _maxZ));

        static Vector3 Flat(Vector3 p) => new Vector3(p.x, 0f, p.z);

        static EnemyIntent Stay() => new EnemyIntent { Action = ActionId.E_IDLE };

        static EnemyIntent MoveTowards(Vector3 self, Vector3 goal)
        {
            Vector3 direction = (goal - self).normalized;
            return direction == Vector3.zero ? Stay() : new EnemyIntent { Action = ActionId.E_MOVE, Move = direction };
        }

        uint NextRandom()
        {
            _rng ^= _rng << 13;
            _rng ^= _rng >> 17;
            _rng ^= _rng << 5;
            return _rng;
        }
    }
}
