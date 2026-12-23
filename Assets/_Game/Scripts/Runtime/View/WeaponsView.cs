using System.Collections.Generic;
using NightCourier.Art;
using NightCourier.Core;
using UnityEngine;

namespace NightCourier.View
{
    /// <summary>The bike's weapons and the XP parcels on the road: headlight beam, spoke blades, bell ring.</summary>
    public sealed class WeaponsView
    {
        private const float RingSeconds = 0.3f;
        private const float WhipSeconds = 0.15f;
        private const float BladeSpriteRadius = 0.35f;
        private const float RingSpriteRadius = 1.18f;
        private const float WhipSpriteRadius = 1.11f;
        private const float SpikeSpriteRadius = 0.3f;

        private readonly Transform _root;
        private readonly SpriteRenderer _beam;
        private readonly SpriteRenderer[] _blades = new SpriteRenderer[Loadout.MaxLevel + 1];
        private readonly SpriteRenderer _ring;
        private readonly SpriteRenderer _whip;
        private readonly SpriteRenderer[] _spikes = new SpriteRenderer[Arsenal.MaxSpikes];
        private readonly SpriteRenderer[] _shots = new SpriteRenderer[Arsenal.MaxShots];
        private readonly List<SpriteRenderer> _parcels = new List<SpriteRenderer>();
        private readonly Sprite _blade = GameArt.Get("weapon_blade");
        private readonly Sprite _wheelBlade = GameArt.Get("weapon_blade_wheel");
        private readonly Sprite _bell = GameArt.Get("fx_bell_ring");
        private readonly Sprite _thunderBell = GameArt.Get("fx_bell_ring_thunder");
        private readonly Sprite _spike = GameArt.Get("weapon_spike");
        private readonly Sprite _burningSpike = GameArt.Get("weapon_spike_burning");
        private readonly Sprite _parcel = GameArt.Get("parcel");
        private readonly bool[] _shotLive = new bool[Arsenal.MaxShots];
        private readonly Vector3[] _shotAt = new Vector3[Arsenal.MaxShots];
        private float _whipAge = WhipSeconds;
        private int _parcelsShown;
        private float _ringAge = RingSeconds;
        private float _ringRadius;

        public WeaponsView(Transform parent)
        {
            _root = new GameObject("Weapons").transform;
            _root.SetParent(parent, false);
            _beam = Renderer("Headlight", null, 7);
            for (int i = 0; i < _blades.Length; i++)
            {
                _blades[i] = Renderer("Spoke", _blade, 11);
                _blades[i].enabled = false;
            }

            _ring = Renderer("Bell", _bell, 6);
            _ring.enabled = false;
            _whip = Renderer("Whip", GameArt.Get("fx_whip_arc"), 7);
            _whip.enabled = false;
            for (int i = 0; i < _spikes.Length; i++)
            {
                _spikes[i] = Renderer("Spike", _spike, 3);
                _spikes[i].enabled = false;
            }

            for (int i = 0; i < _shots.Length; i++)
            {
                _shots[i] = Renderer("Shot", GameArt.Get("shot_pannier"), 12);
                _shots[i].enabled = false;
            }
        }

        public void CrackWhip(Vector2 at, float angle, float range)
        {
            _whip.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
            _whip.transform.localScale = Vector3.one * (range / WhipSpriteRadius);
            _whipAge = 0f;
            _whip.enabled = true;
        }

        public void RingBell(Vector2 at, float radius)
        {
            _ring.transform.position = at;
            _ringRadius = radius;
            _ringAge = 0f;
            _ring.enabled = true;
        }

        public void Sync(Ride ride, float dt)
        {
            var bike = ride.Bike;
            var arsenal = ride.Arsenal;
            var position = new Vector3(bike.Position.X, bike.Position.Y, 0f);

            _beam.enabled = ride.Loadout.Owns(ItemKind.Headlight);
            if (_beam.enabled)
            {
                float range = arsenal.HeadlightRange;
                _beam.sprite = NeonArt.Beam(arsenal.HeadlightHalfAngle * Mathf.Rad2Deg);
                _beam.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, bike.Heading * Mathf.Rad2Deg));
                _beam.transform.localScale = new Vector3(range, range * 2f, 1f);
                var c = Palette.Bonus;
                c.a = bike.CanDodge ? 0.4f : 0.22f;
                _beam.color = c;
            }

            int blades = arsenal.SpokeBlades;
            var blade = ride.Loadout.Evolved(ItemKind.SpokeCards) ? _wheelBlade : _blade;
            for (int b = 0; b < _blades.Length; b++)
            {
                _blades[b].enabled = b < blades;
                if (b < blades)
                {
                    float angle = arsenal.SpokeAngle + b * 2f * Mathf.PI / blades;
                    var at = position + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * ride.Tuning.spokeOrbit;
                    _blades[b].transform.SetPositionAndRotation(at, Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg * 3f));
                    _blades[b].transform.localScale = Vector3.one * (arsenal.SpokeRadius / BladeSpriteRadius);
                    _blades[b].sprite = blade;
                }
            }

            if (_ringAge < RingSeconds)
            {
                _ringAge += dt;
                float t = Mathf.Clamp01(_ringAge / RingSeconds);
                _ring.sprite = ride.Loadout.Evolved(ItemKind.Bell) ? _thunderBell : _bell;
                _ring.transform.localScale = Vector3.one * (_ringRadius * (1f - (1f - t) * (1f - t)) / RingSpriteRadius);
                _ring.color = new Color(1f, 1f, 1f, 1f - t);
                _ring.enabled = t < 1f;
            }

            if (_whipAge < WhipSeconds)
            {
                _whipAge += dt;
                _whip.color = new Color(1f, 1f, 1f, 1f - Mathf.Clamp01(_whipAge / WhipSeconds));
                _whip.enabled = _whipAge < WhipSeconds;
            }

            float spikeScale = arsenal.SpikesRadius / SpikeSpriteRadius;
            var spike = ride.Loadout.Evolved(ItemKind.TyreSpikes) ? _burningSpike : _spike;
            for (int s = 0; s < _spikes.Length; s++)
            {
                float life = arsenal.SpikeLife[s];
                _spikes[s].enabled = life > 0f;
                if (life > 0f)
                {
                    _spikes[s].transform.position = new Vector3(arsenal.SpikeX[s], arsenal.SpikeY[s], 0f);
                    _spikes[s].transform.localScale = Vector3.one * spikeScale;
                    _spikes[s].color = new Color(1f, 1f, 1f, Mathf.Clamp01(life / 0.4f));
                    _spikes[s].sprite = spike;
                }
            }

            SyncShots(arsenal, position);
            SyncParcels(ride.Parcels);
        }

        /// <summary>Shots point the way they moved since the last frame; a new one points away from the bike.</summary>
        private void SyncShots(Arsenal arsenal, Vector3 bike)
        {
            for (int s = 0; s < _shots.Length; s++)
            {
                bool live = arsenal.ShotLife[s] > 0f;
                _shots[s].enabled = live;
                if (live)
                {
                    var at = new Vector3(arsenal.ShotX[s], arsenal.ShotY[s], 0f);
                    var way = at - (_shotLive[s] ? _shotAt[s] : bike);
                    if (way.sqrMagnitude > 1e-8f)
                    {
                        _shots[s].transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
                    }

                    _shots[s].transform.position = at;
                    _shotAt[s] = at;
                }

                _shotLive[s] = live;
            }
        }

        private void SyncParcels(Parcels parcels)
        {
            while (_parcels.Count < parcels.Count)
            {
                _parcels.Add(Renderer("Parcel", _parcel, 4));
            }

            for (int i = 0; i < parcels.Count; i++)
            {
                _parcels[i].transform.position = new Vector3(parcels.X[i], parcels.Y[i], 0f);
                _parcels[i].enabled = true;
            }

            for (int i = parcels.Count; i < _parcelsShown; i++)
            {
                _parcels[i].enabled = false;
            }

            _parcelsShown = parcels.Count;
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
