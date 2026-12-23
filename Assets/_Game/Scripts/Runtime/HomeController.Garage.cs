using NightCourier.Art;
using NightCourier.Core;
using NightCourier.UI;
using PrimeTween;
using Template.Core.Save;
using Template.Feel;
using Template.Infra;
using Template.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightCourier
{
    /// <summary>
    /// The Garage: the shown bike with its stats, a tile per bike (tap an owned one to ride it, another to look at
    /// it before buying) and a row per upgrade.
    /// </summary>
    public sealed partial class HomeController
    {
        private const float StatMax = 1.4f;       // the bars' full length, as a multiple of the fixie
        private const float StatBarWidth = 284f;
        private const float BikeX = -10f;

        private sealed class BikeTile
        {
            public Image Face;
            public Image Focus;
            public GameObject Check;
            public GameObject Lock;
            public GameObject Price;
        }

        private sealed class UpgradeRow
        {
            public Button Button;
            public Tween Shake;
            public Image Coin;
            public GameObject Check;
            public TextMeshProUGUI Cost;
            public TextMeshProUGUI Level;
            public Image[] Pips;
        }

        private static readonly GarageUpgrade[] Upgrades = { GarageUpgrade.MaxHp, GarageUpgrade.XpGain, GarageUpgrade.StartSpeed, GarageUpgrade.Reroll };
        private static readonly BikeModel[] Bikes = { BikeModel.Fixie, BikeModel.Racer, BikeModel.Cargo };

        private readonly BikeTile[] _bikeTiles = new BikeTile[Bikes.Length];
        private readonly UpgradeRow[] _rows = new UpgradeRow[Upgrades.Length];
        private readonly Image[] _statFills = new Image[3];
        private readonly Image[] _statGhosts = new Image[3];
        private GameObject _garage;
        private TextMeshProUGUI _garageCoins;
        private Image _bike;
        private TextMeshProUGUI _bikeName;
        private TextMeshProUGUI _bikeLine;
        private Button _buyBike;
        private Image _buyIcon;
        private TextMeshProUGUI _buyCost;
        private BikeModel _preview;

        private void BuildGarage(Transform canvas)
        {
            _garage = CreatePopup(canvas, "Garage", 0.86f, out var column);

            GameUi.IconButton(column, "Close", "glyph_close", GameUi.TopLeft, new Vector2(90f, -100f), new Vector2(132f, 144f), 56f,
                () => Close(_garage));
            GameUi.Shadowed(GameUi.Text(column, "Garage", 68, GameUi.TopLeft, new Vector2(406f, -92f), new Vector2(460f, 104f),
                Palette.Ink, 47f, TextAlignmentOptions.Left));
            GameUi.Sprite(column, "ui_tile", GameUi.TopRight, new Vector2(-194f, -90f), new Vector2(340f, 96f));
            GameUi.Sprite(column, "icon_coin", GameUi.TopRight, new Vector2(-316f, -90f), new Vector2(68f, 68f));
            GameUi.Text(column, "coins", 30, GameUi.TopRight, new Vector2(-212f, -90f), new Vector2(120f, 80f), Palette.Muted, 26f,
                TextAlignmentOptions.Left);
            _garageCoins = GameUi.Shadowed(GameUi.Text(column, "", 44, GameUi.TopRight, new Vector2(-104f, -90f), new Vector2(128f, 80f),
                Palette.Ink, 30f, TextAlignmentOptions.Right));

            BuildShowroom(column);
            for (int i = 0; i < Bikes.Length; i++)
            {
                _bikeTiles[i] = BuildBikeTile(column, Bikes[i], -340f + 340f * i);
            }

            for (int i = 0; i < Upgrades.Length; i++)
            {
                _rows[i] = BuildUpgradeRow(column, Upgrades[i], -1064f - 152f * i);
            }

            var ride = GameUi.Button(column, "Ride", GameUi.Bottom, new Vector2(0f, 184f), new Vector2(944f, 224f), true, () =>
            {
                _garage.SetActive(false);
                OpenMaps();
            }, 96, 62, "glyph_bike", 132f, 36f);
            ride.name = "Button Garage Ride";
        }

        private void BuildShowroom(Transform column)
        {
            GameUi.Sprite(column, "ui_panel", GameUi.Top, new Vector2(0f, -450f), new Vector2(1008f, 532f));
            var glow = Palette.Bike;
            glow.a = 0.22f;
            GameUi.Sprite(column, "fx_glow", GameUi.Top, new Vector2(0f, -430f), new Vector2(700f, 400f)).color = glow;
            GameUi.Tiled(column, "ui_hazard_tile", GameUi.Top, new Vector2(50f, -579f), new Vector2(600f, 14f), 1.71f);
            _bike = GameUi.Sprite(column, "bike_fixie_side", GameUi.Top, new Vector2(BikeX, -412f), new Vector2(540f, 352f));
            _bikeName = GameUi.Shadowed(GameUi.Text(column, "", 56, GameUi.Top, new Vector2(-260f, -244f), new Vector2(420f, 76f),
                Palette.Ink, 39f, TextAlignmentOptions.Left));
            _bikeLine = GameUi.Shadowed(GameUi.Text(column, "", 32, GameUi.Top, new Vector2(0f, -613f), new Vector2(940f, 42f),
                Palette.Ink, 30f));

            _buyBike = GameUi.Face(column, "Button Buy Bike", "ui_btn_secondary", GameUi.Top, new Vector2(330f, -260f),
                new Vector2(300f, 120f), BuyBike);
            _buyIcon = GameUi.Sprite(_buyBike.transform, "icon_coin", GameUi.Middle, new Vector2(-70f, 4f), new Vector2(60f, 60f));
            _buyCost = GameUi.Shadowed(GameUi.Text(_buyBike.transform, "", 48, GameUi.Middle, new Vector2(47f, 4f), new Vector2(160f, 68f),
                Palette.Ink, 33f, TextAlignmentOptions.Left));

            Stat(column, 0, "glyph_bolt", "SPEED");
            Stat(column, 1, "glyph_heart", "HP");
            Stat(column, 2, "glyph_turn", "Turning");
        }

        private void Stat(Transform column, int i, string glyph, string label)
        {
            float x = 318f * i;
            GameUi.Sprite(column, glyph, GameUi.Top, new Vector2(-446f + x, -656f), new Vector2(32f, 32f)).color = Palette.Bike;
            GameUi.Text(column, label, 28, GameUi.Top, new Vector2(-298f + x, -656f), new Vector2(240f, 36f), Palette.Muted, 26f,
                TextAlignmentOptions.Left);
            GameUi.Sprite(column, "ui_bar_track", GameUi.Top, new Vector2(-318f + x, -686f), new Vector2(StatBarWidth + 8f, 24f));
            _statFills[i] = GameUi.Sprite(column, "ui_bar_fill_cyan", GameUi.Top, new Vector2(-460f + x, -686f),
                new Vector2(StatBarWidth, 16f));
            _statFills[i].rectTransform.pivot = new Vector2(0f, 0.5f);
            _statGhosts[i] = GameUi.Solid(column, Color.white, GameUi.Top, new Vector2(-460f + x, -686f), new Vector2(6f, 36f));
        }

        private BikeTile BuildBikeTile(Transform column, BikeModel model, float x)
        {
            var button = GameUi.Face(column, "Bike " + model, "ui_tile", GameUi.Top, new Vector2(x, -854f), new Vector2(328f, 244f),
                () => PickBike(model));
            var root = button.transform;
            var tile = new BikeTile { Face = (Image)button.targetGraphic };
            GameUi.Sprite(root, BikeArt(model), GameUi.Middle, new Vector2(0f, 39f), new Vector2(236f, 154f));
            GameUi.Shadowed(GameUi.Text(root, model.ToString(), 32, GameUi.Middle, new Vector2(0f, -56f), new Vector2(304f, 40f),
                Palette.Ink, 26f));

            var price = GameUi.Group(root, "Price", GameUi.Middle, new Vector2(0f, -96f), new Vector2(304f, 40f));
            tile.Price = price.gameObject;
            GameUi.Sprite(price, "icon_coin", GameUi.Middle, new Vector2(-38f, 0f), new Vector2(36f, 36f));
            GameUi.Shadowed(GameUi.Text(price, Garage.BikeCost.ToString(), 32, GameUi.Middle, new Vector2(36f, 0f), new Vector2(100f, 40f),
                Palette.Ink, 26f, TextAlignmentOptions.Left));

            var check = GameUi.Sprite(root, "glyph_check", GameUi.Middle, new Vector2(126f, 86f), new Vector2(40f, 40f));
            check.color = Palette.Bike;
            tile.Check = check.gameObject;
            var padlock = GameUi.Sprite(root, "glyph_lock", GameUi.Middle, new Vector2(128f, 86f), new Vector2(36f, 36f));
            padlock.color = Palette.Muted;
            tile.Lock = padlock.gameObject;
            tile.Focus = GameUi.Sprite(root, "ui_tile_focus", GameUi.Middle, Vector2.zero, new Vector2(328f, 244f));
            return tile;
        }

        private UpgradeRow BuildUpgradeRow(Transform column, GarageUpgrade upgrade, float y)
        {
            GameUi.Sprite(column, "ui_tile", GameUi.Top, new Vector2(0f, y), new Vector2(1008f, 144f));
            GameUi.Sprite(column, ItemText.UpgradeIcon(upgrade), GameUi.Top, new Vector2(-438f, y), new Vector2(92f, 92f));

            var parts = UiFactory.Localize(ItemText.Upgrade(upgrade)).Split(new[] { ':', '：' }, 2);
            GameUi.Shadowed(GameUi.Text(column, parts[0], 34, GameUi.Top, new Vector2(-68f, y + 40f), new Vector2(612f, 48f),
                Palette.Ink, 26f, TextAlignmentOptions.Left));
            GameUi.Shadowed(GameUi.Text(column, parts.Length > 1 ? parts[1].Trim() : "", 30, GameUi.Top, new Vector2(-68f, y - 5f),
                new Vector2(612f, 42f), Palette.Bike, 26f, TextAlignmentOptions.Left));

            int max = Garage.MaxLevel(upgrade);
            var row = new UpgradeRow { Pips = new Image[max] };
            for (int i = 0; i < max; i++)
            {
                row.Pips[i] = GameUi.Sprite(column, "ui_pip_off", GameUi.Top, new Vector2(-352f + 50f * i, y - 44f), new Vector2(44f, 20f));
            }

            row.Level = GameUi.Text(column, "", 28, GameUi.Top, new Vector2(-352f + 50f * (max - 1) + 119f, y - 45f),
                new Vector2(170f, 38f), Palette.Muted, 26f, TextAlignmentOptions.Left);

            row.Button = GameUi.Face(column, "Buy " + upgrade, "ui_btn_secondary", GameUi.Top, new Vector2(374f, y),
                new Vector2(236f, 120f), () => Buy(upgrade));
            var root = row.Button.transform;
            row.Coin = GameUi.Sprite(root, "icon_coin", GameUi.Middle, new Vector2(-57f, 3f), new Vector2(50f, 50f));
            var check = GameUi.Sprite(root, "glyph_check", GameUi.Middle, new Vector2(-62f, 4f), new Vector2(40f, 40f));
            check.color = Palette.Muted;
            row.Check = check.gameObject;
            row.Cost = GameUi.Shadowed(GameUi.Text(root, "", 44, GameUi.Middle, new Vector2(35f, 3f), new Vector2(118f, 70f),
                Palette.Ink, 26f, TextAlignmentOptions.Left));
            return row;
        }

        private static string BikeArt(BikeModel model) => model switch
        {
            BikeModel.Racer => "bike_racer_side",
            BikeModel.Cargo => "bike_cargo_side",
            _ => "bike_fixie_side",
        };

        private static string BikeLine(BikeModel model) => model switch
        {
            BikeModel.Racer => "Racer: faster, fragile",
            BikeModel.Cargo => "Cargo: tanky, slow to turn",
            _ => "Fixie: balanced",
        };

        /// <summary>Speed, HP and turning of a bike against the fixie, read from the rules that apply them.</summary>
        private static float[] BikeStats(BikeModel model)
        {
            var fixie = new RideTuning();
            var tuned = new RideTuning();
            Garage.Apply(new GarageData { bike = model, rodeOnce = true }, tuned);
            return new[]
            {
                tuned.maxSpeed / fixie.maxSpeed,
                tuned.maxHp / fixie.maxHp,
                tuned.turnRateAtCruise / fixie.turnRateAtCruise,
            };
        }

        private void OpenGarage()
        {
            _preview = Services.Get<SaveService>().Data.GetGame<GarageData>().bike;
            Refresh();
            Open(_garage);
        }

        private void PickBike(BikeModel model)
        {
            var save = Services.Get<SaveService>();
            var data = save.Data.GetGame<GarageData>();
            if (data.Owns(model) && Garage.SelectBike(data, model))
            {
                Store(save, data);
            }

            bool changed = model != _preview;
            _preview = model;
            Refresh();
            if (changed && !JuiceFx.ReduceMotion)
            {
                var rect = _bike.rectTransform;
                Tween.StopAll(onTarget: rect);
                _tweened.Add(rect);
                Tween.UIAnchoredPosition(rect, new Vector2(BikeX + 160f, rect.anchoredPosition.y),
                    new Vector2(BikeX, rect.anchoredPosition.y), 0.2f, Ease.OutCubic, useUnscaledTime: true);
            }
        }

        private void BuyBike()
        {
            var save = Services.Get<SaveService>();
            var data = save.Data.GetGame<GarageData>();
            int before = data.coins;
            if (!Garage.SelectBike(data, _preview))
            {
                return;
            }

            Store(save, data);
            Template.Infra.Device.Haptics.Medium();
            Refresh();
            CountDown(before, data.coins);
        }

        private void Buy(GarageUpgrade upgrade)
        {
            var save = Services.Get<SaveService>();
            var data = save.Data.GetGame<GarageData>();
            var row = _rows[System.Array.IndexOf(Upgrades, upgrade)];
            int before = data.coins;
            if (!Garage.TryBuy(data, upgrade))
            {
                // One shake at a time: a second on top of the first would leave the button off its place.
                if (data.Level(upgrade) < Garage.MaxLevel(upgrade) && !JuiceFx.ReduceMotion && !row.Shake.isAlive)
                {
                    var button = row.Button.transform;
                    _tweened.Add(button);
                    row.Shake = Tween.ShakeLocalPosition(button, new Vector3(6f, 0f, 0f), 0.2f, 15f, useUnscaledTime: true);
                }

                return;
            }

            Store(save, data);
            Template.Infra.Device.Haptics.Medium();
            Refresh();
            CountDown(before, data.coins);
            if (!JuiceFx.ReduceMotion)
            {
                var pip = row.Pips[data.Level(upgrade) - 1].transform;
                _tweened.Add(pip);
                Tween.Scale(pip, 1.4f, 1f, 0.2f, Ease.OutQuad, useUnscaledTime: true);
            }
        }

        private void CountDown(int from, int to)
        {
            Tween.StopAll(onTarget: _garageCoins);
            if (JuiceFx.ReduceMotion)
            {
                return;
            }

            _tweened.Add(_garageCoins);
            Tween.Custom(_garageCoins, from, to, 0.3f, (label, value) => label.text = Mathf.RoundToInt(value).ToString(),
                useUnscaledTime: true);
        }

        private void RefreshGarage(GarageData data)
        {
            Tween.StopAll(onTarget: _garageCoins);
            _garageCoins.text = data.coins.ToString();
            RefreshShowroom(data);
            for (int i = 0; i < Bikes.Length; i++)
            {
                var model = Bikes[i];
                var tile = _bikeTiles[i];
                bool owned = data.Owns(model);
                bool selected = model == data.bike;
                // While another bike is being looked at only its ring stands out; the check still marks the ridden one.
                GameUi.Reskin(tile.Face, selected && model == _preview ? "ui_tile_on" : owned ? "ui_tile" : "ui_tile_dim");
                tile.Check.SetActive(selected);
                tile.Lock.SetActive(!owned);
                tile.Price.SetActive(!owned);
                tile.Focus.enabled = !owned && model == _preview;
            }

            for (int i = 0; i < Upgrades.Length; i++)
            {
                RefreshRow(data, Upgrades[i], _rows[i]);
            }
        }

        private void RefreshShowroom(GarageData data)
        {
            _bike.sprite = GameArt.Get(BikeArt(_preview));
            _bikeName.text = UiFactory.Localize(_preview.ToString());
            _bikeLine.text = UiFactory.Localize(BikeLine(_preview));

            var shown = BikeStats(_preview);
            var ridden = BikeStats(data.bike);
            for (int i = 0; i < shown.Length; i++)
            {
                var fill = _statFills[i].rectTransform;
                fill.sizeDelta = new Vector2(StatBarWidth * Mathf.Clamp01(shown[i] / StatMax), fill.sizeDelta.y);
                var ghost = _statGhosts[i].rectTransform;
                ghost.anchoredPosition = new Vector2(-460f + 318f * i + StatBarWidth * ridden[i] / StatMax, ghost.anchoredPosition.y);
                _statGhosts[i].enabled = _preview != data.bike;
            }

            bool forSale = !data.Owns(_preview);
            _buyBike.gameObject.SetActive(forSale);
            if (!forSale)
            {
                return;
            }

            bool affordable = data.coins >= Garage.BikeCost;
            _buyBike.interactable = affordable;
            GameUi.Reskin((Image)_buyBike.targetGraphic, affordable ? "ui_btn_secondary" : "ui_tile_dim");
            _buyIcon.sprite = GameArt.Get(affordable ? "icon_coin" : "glyph_lock");
            _buyIcon.color = affordable ? Color.white : Palette.Muted;
            _buyIcon.rectTransform.sizeDelta = Vector2.one * (affordable ? 60f : 48f);
            _buyCost.text = affordable ? Garage.BikeCost.ToString() : $"{data.coins}/{Garage.BikeCost}";
            _buyCost.color = affordable ? Palette.Ink : Palette.Muted;

            // "120/300" needs more room than "300".
            _buyIcon.rectTransform.anchoredPosition = affordable ? new Vector2(-70f, 4f) : new Vector2(-106f, 0f);
            _buyCost.rectTransform.anchoredPosition = affordable ? new Vector2(47f, 4f) : new Vector2(34f, 0f);
            _buyCost.rectTransform.sizeDelta = new Vector2(affordable ? 160f : 204f, 68f);
            _buyCost.fontSizeMax = affordable ? 48f : 44f;
        }

        // Not affordable: a faded face and a padlock for the coin, the price still readable. Maxed: a check and "Max".
        private static void RefreshRow(GarageData data, GarageUpgrade upgrade, UpgradeRow row)
        {
            int level = data.Level(upgrade);
            int max = Garage.MaxLevel(upgrade);
            bool maxed = level >= max;
            bool affordable = Garage.CanBuy(data, upgrade);
            for (int i = 0; i < max; i++)
            {
                row.Pips[i].sprite = GameArt.Get(i < level ? "ui_pip_cyan" : "ui_pip_off");
            }

            row.Level.text = $"{UiFactory.Localize("Lv")} {level}/{max}";
            row.Button.interactable = !maxed; // a tap that can't pay shakes
            row.Button.targetGraphic.color = affordable ? Color.white : new Color(1f, 1f, 1f, maxed ? 0.55f : 0.45f);
            row.Coin.gameObject.SetActive(!maxed);
            row.Coin.sprite = GameArt.Get(affordable ? "icon_coin" : "glyph_lock");
            row.Coin.color = affordable ? Color.white : Palette.Muted;
            row.Check.SetActive(maxed);
            row.Cost.fontSizeMax = maxed ? 36f : 44f;
            row.Cost.text = maxed ? UiFactory.Localize("Max") : Garage.Cost(upgrade, level).ToString();
            row.Cost.color = affordable ? Palette.Ink : Palette.Muted;
        }
    }
}
