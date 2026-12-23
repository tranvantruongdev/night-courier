using System.Collections.Generic;
using NightCourier.Art;
using NightCourier.Core;
using UnityEngine;

namespace NightCourier.View
{
    /// <summary>
    /// Draws the swarm from its arrays: one pooled SpriteRenderer per alive slot (plus a shadow), positioned in a
    /// single loop. No MonoBehaviour or Update per drone and no per-drone material; all share the default sprite
    /// material, so they batch.
    /// </summary>
    public sealed class SwarmView
    {
        private const float PopSeconds = 0.25f;

        /// <summary>Above this many drones only the big ones keep their shadow.</summary>
        private const int SmallShadowLimit = 150;

        private const float ShadowSpriteSize = 0.96f;

        private readonly Sprite[] _drones; // indexed by EnemyKind
        private readonly Sprite _shadowSprite;
        private readonly Sprite _slipstreamSprite;
        private readonly SpriteRenderer[] _orbs = new SpriteRenderer[Ride.MaxOrbs];
        private readonly SpriteRenderer[] _pops = new SpriteRenderer[32];
        private readonly float[] _popAge = new float[32];
        private int _nextPop;

        private readonly Transform _root;
        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _shadows = new List<SpriteRenderer>();
        private readonly List<SpriteRenderer> _slipstreams = new List<SpriteRenderer>();
        private int _shown;
        private int _slipstreamsShown;
        private bool _smallShadows = true;
        private float _bossAngle;

        public SwarmView(Transform parent)
        {
            _drones = new[]
            {
                GameArt.Get("drone_scout"), GameArt.Get("drone_hauler"), GameArt.Get("drone_elite"), GameArt.Get("drone_splitter"),
                GameArt.Get("drone_zapper"), GameArt.Get("boss_dispatcher"), GameArt.Get("boss_freight"),
            };
            _shadowSprite = GameArt.Get("shadow_blob");
            _slipstreamSprite = GameArt.Get("fx_slipstream");
            _root = new GameObject("Swarm").transform;
            _root.SetParent(parent, false);
            var orb = GameArt.Get("enemy_orb");
            for (int i = 0; i < _orbs.Length; i++)
            {
                _orbs[i] = Renderer("Orb", orb, 13); // above everything but the HUD: you have to see what's coming
                _orbs[i].enabled = false;
            }

            var pop = GameArt.Get("fx_pop");
            for (int i = 0; i < _pops.Length; i++)
            {
                _pops[i] = Renderer("Pop", pop, 6);
                _pops[i].enabled = false;
            }
        }

        private static Color ColorOf(EnemyKind kind) => kind switch
        {
            EnemyKind.Hauler => Palette.Hauler,
            EnemyKind.Elite => Palette.Elite,
            EnemyKind.Splitter => Palette.Splitter,
            EnemyKind.Zapper => Palette.Zapper,
            EnemyKind.Boss => Palette.Boss,
            EnemyKind.Freight => Palette.Freight,
            _ => Palette.Scout,
        };

        /// <summary>A quick flash where a drone went down, in its colour.</summary>
        public void Pop(Vector2 at, EnemyKind kind)
        {
            int i = _nextPop;
            _nextPop = (_nextPop + 1) % _pops.Length;
            _pops[i].transform.position = at;
            _pops[i].color = ColorOf(kind);
            _popAge[i] = 0f;
            _pops[i].enabled = true;
        }

        private void AgePops(float dt)
        {
            for (int i = 0; i < _pops.Length; i++)
            {
                if (!_pops[i].enabled)
                {
                    continue;
                }

                _popAge[i] += dt;
                float t = _popAge[i] / PopSeconds;
                _pops[i].enabled = t < 1f;
                _pops[i].transform.localScale = Vector3.one * (0.4f + 0.6f * t);
                var c = _pops[i].color;
                c.a = 1f - t;
                _pops[i].color = c;
            }
        }

        public void SyncOrbs(Ride ride)
        {
            AgePops(Time.deltaTime);
            for (int o = 0; o < _orbs.Length; o++)
            {
                bool live = ride.OrbLife[o] > 0f;
                _orbs[o].enabled = live;
                if (live)
                {
                    _orbs[o].transform.position = new Vector3(ride.OrbX[o], ride.OrbY[o], 0f);
                }
            }
        }

        public void Sync(Swarm swarm, Vector2 bike, RideTuning tuning)
        {
            while (_pool.Count < swarm.Count)
            {
                _pool.Add(Renderer("Drone", null, 5));
                _shadows.Add(Renderer("Shadow", _shadowSprite, 2));
            }

            // Off above the limit, back on only well under it, so a count hovering there doesn't flicker.
            _smallShadows = swarm.Count <= (_smallShadows ? SmallShadowLimit : SmallShadowLimit - 20);
            int slipstreams = 0;
            for (int i = 0; i < swarm.Count; i++)
            {
                var r = _pool[i];
                var kind = swarm.Kind[i];
                r.sprite = _drones[(int)kind];

                float x = swarm.X[i], y = swarm.Y[i];
                bool charging = kind == EnemyKind.Freight && swarm.Timer[i] > 0f;
                float angle = kind == EnemyKind.Elite || charging
                    ? swarm.Heading[i] * Mathf.Rad2Deg // elites and a charging boss face where they're going
                    : Mathf.Atan2(bike.y - y, bike.x - x) * Mathf.Rad2Deg;
                if (Swarm.IsBoss(kind))
                {
                    angle = _bossAngle = Mathf.MoveTowardsAngle(_bossAngle, angle, 360f * Time.deltaTime); // no snap after a charge
                }

                r.transform.SetPositionAndRotation(new Vector3(x, y, 0f), Quaternion.Euler(0f, 0f, angle));
                r.enabled = true;

                bool big = kind == EnemyKind.Elite || kind == EnemyKind.Hauler || Swarm.IsBoss(kind);
                var shadow = _shadows[i];
                shadow.enabled = big || _smallShadows;
                if (shadow.enabled)
                {
                    float altitude = big ? 1.8f : 1f;
                    shadow.transform.position = new Vector3(x + 0.12f * altitude, y - 0.22f * altitude, 0f);
                    shadow.transform.localScale = Vector3.one * (tuning.Stats(kind).radius * 2.3f / ShadowSpriteSize);
                }

                // Where to tuck in: behind every elite, and behind the Freight Hauler while it charges.
                if (kind == EnemyKind.Elite || charging)
                {
                    ShowSlipstream(slipstreams++, x, y, swarm.Heading[i], tuning.bikeRadius + tuning.Stats(kind).radius);
                }
            }

            for (int i = swarm.Count; i < _shown; i++)
            {
                _pool[i].enabled = false;
                _shadows[i].enabled = false;
            }

            for (int i = slipstreams; i < _slipstreamsShown; i++)
            {
                _slipstreams[i].enabled = false;
            }

            _shown = swarm.Count;
            _slipstreamsShown = slipstreams;
        }

        /// <summary>Chevrons pointing at the drone, starting where its draft zone starts.</summary>
        private void ShowSlipstream(int index, float x, float y, float heading, float behind)
        {
            if (index == _slipstreams.Count)
            {
                _slipstreams.Add(Renderer("Slipstream", _slipstreamSprite, 4));
            }

            var at = new Vector3(x - Mathf.Cos(heading) * behind, y - Mathf.Sin(heading) * behind, 0f);
            _slipstreams[index].transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, heading * Mathf.Rad2Deg));
            _slipstreams[index].enabled = true;
        }

        private SpriteRenderer Renderer(string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }
    }
}
