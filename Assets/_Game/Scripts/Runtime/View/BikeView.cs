using NightCourier.Art;
using NightCourier.Core;
using UnityEngine;

namespace NightCourier.View
{
    /// <summary>
    /// Kai's bike: the sprite over a dark pad, a halo that turns gold in the speed-bonus zone, an afterimage trail
    /// that stretches with speed, and a blink while invulnerable.
    /// </summary>
    public sealed class BikeView
    {
        private const int TrailLength = 12;
        private const float TrailEvery = 0.025f;
        private const float PadScale = 2.4f / 0.96f; // sprite units to the 2.4 u pad
        private const float HaloScale = 1.8f / 1.28f;
        private const float GlowSize = 1.28f;

        private readonly SpriteRenderer _bike;
        private readonly SpriteRenderer _pad;
        private readonly SpriteRenderer _halo;
        private readonly SpriteRenderer[] _trail = new SpriteRenderer[TrailLength];
        private int _nextTrail;
        private float _trailTimer;

        public BikeView(Transform parent, BikeModel model)
        {
            var root = new GameObject("Bike").transform;
            root.SetParent(parent, false);
            _pad = Renderer(root, "Pad", GameArt.Get("bike_pad"), 2);
            _pad.color = new Color(1f, 1f, 1f, 0.35f);
            _pad.transform.localScale = Vector3.one * PadScale;
            _halo = Renderer(root, "Halo", GameArt.Get("fx_halo"), 8);
            _halo.transform.localScale = Vector3.one * HaloScale;
            _bike = Renderer(root, "Body", GameArt.Get(SpriteName(model)), 10);
            var glow = GameArt.Get("fx_glow");
            for (int i = 0; i < TrailLength; i++)
            {
                _trail[i] = Renderer(root, "Trail", glow, 8);
                _trail[i].color = Color.clear;
            }
        }

        public Transform Body => _bike.transform;

        private static string SpriteName(BikeModel model) => model switch
        {
            BikeModel.Racer => "bike_racer_top",
            BikeModel.Cargo => "bike_cargo_top",
            _ => "bike_fixie_top",
        };

        public void Sync(BikeMotor bike, bool invulnerable, bool boosted, float dt)
        {
            var position = new Vector3(bike.Position.X, bike.Position.Y, 0f);
            _bike.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, bike.Heading * Mathf.Rad2Deg));
            _pad.transform.position = position;
            _halo.transform.position = position;

            bool blink = invulnerable && Mathf.Repeat(Time.time * 16f, 2f) < 1f;
            _bike.color = blink ? new Color(1f, 1f, 1f, 0.35f) : Color.white;
            bool gold = bike.CanDodge || boosted;
            Color haloColor = gold ? Palette.Bonus : Palette.Bike;
            haloColor.a = boosted ? 0.85f : gold ? 0.55f : 0.35f;
            _halo.color = haloColor;

            Color trailColor = gold ? Palette.Bonus : Palette.Bike;
            for (int i = 0; i < TrailLength; i++)
            {
                var c = _trail[i].color;
                c.a = Mathf.Max(0f, c.a - dt * 2.2f);
                _trail[i].color = c;
            }

            _trailTimer += dt;
            if (_trailTimer >= TrailEvery)
            {
                _trailTimer = 0f;
                var dot = _trail[_nextTrail];
                _nextTrail = (_nextTrail + 1) % TrailLength;
                dot.transform.position = position;
                dot.transform.localScale = Vector3.one * ((0.35f + 0.1f * bike.Speed) / GlowSize);
                trailColor.a = 0.18f + 0.06f * bike.Speed;
                dot.color = trailColor;
            }
        }

        private static SpriteRenderer Renderer(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }
    }
}
