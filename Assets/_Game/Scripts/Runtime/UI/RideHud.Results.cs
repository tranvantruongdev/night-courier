using System;
using System.Collections.Generic;
using NightCourier.Art;
using NightCourier.Core;
using PrimeTween;
using Template.Feel;
using Template.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightCourier.UI
{
    /// <summary>What the results receipt shows about a finished shift.</summary>
    public sealed class ShiftSummary
    {
        public bool Won;
        public bool NewBest;
        public int Seconds;
        public int Best;
        public int Kills;
        public int Level;
        public int Earned;
        public Loadout Loadout;
        public float[] Damage;

        /// <summary>Parts and evolutions seen for the first time this shift, one bit per <see cref="ItemKind"/>.</summary>
        public int NewItems;
        public int NewEvolutions;

        /// <summary>This win opened Harbor Ring.</summary>
        public bool RouteUnlocked;

        public GarageData Garage;
    }

    /// <summary>
    /// The results receipt: time, kills and coins, damage per weapon, what is new and what the coins buy next.
    /// Its blocks stack in a layout group, so a block with nothing to say takes no room.
    /// </summary>
    public sealed partial class RideHud
    {
        private const int ChartRows = 6;
        private const float ChartRowHeight = 64f;
        private const float ChartWidth = 408f;
        private const float NextWidth = 716f;
        private const int NewSlots = 4;
        private const float ButtonDelay = 0.6f;

        private readonly TextMeshProUGUI[] _chartNames = new TextMeshProUGUI[ChartRows];
        private readonly GameObject[] _chartRows = new GameObject[ChartRows];
        private readonly Image[] _chartIcons = new Image[ChartRows];
        private readonly Image[] _chartBars = new Image[ChartRows];
        private readonly TextMeshProUGUI[] _chartValues = new TextMeshProUGUI[ChartRows];
        private readonly ItemPlate[] _newPlates = new ItemPlate[NewSlots];
        private GameObject _results;
        private RectTransform _receipt;
        private CanvasGroup _resultsInput;
        private Image _stamp;
        private TextMeshProUGUI _resultsTitle;
        private TextMeshProUGUI _resultTime;
        private TextMeshProUGUI _resultSurvived;
        private GameObject _newBest;
        private TextMeshProUGUI _newBestText;
        private TextMeshProUGUI _oldBest;
        private TextMeshProUGUI _resultKills;
        private TextMeshProUGUI _resultKillsLabel;
        private TextMeshProUGUI _resultLevel;
        private TextMeshProUGUI _earned;
        private RectTransform _chart;
        private GameObject _chartDivider;
        private GameObject _newDivider;
        private GameObject _newBlock;
        private TextMeshProUGUI _newHead;
        private GameObject _unlock;
        private TextMeshProUGUI _unlockNew;
        private TextMeshProUGUI _unlockName;
        private GameObject _next;
        private Image _nextIcon;
        private TextMeshProUGUI _nextLabel;
        private TextMeshProUGUI _nextValue;
        private Image _nextFill;
        private GameObject _nextCheck;

        private void BuildResults(Transform canvas)
        {
            var root = GameUi.Popup(canvas, "Shift over", 0.88f);
            _results = root.gameObject;
            var column = GameUi.Column(root);

            var area = GameUi.Group(column, "Receipt area", GameUi.Middle, new Vector2(0f, 206f), new Vector2(984f, 1460f));
            var receipt = GameUi.Sprite(area, "ui_receipt", GameUi.Middle, Vector2.zero, new Vector2(984f, 1376f));
            _receipt = receipt.rectTransform;
            var layout = _receipt.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(0, 0, 46, 32);
            layout.spacing = 12f;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            _receipt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var tape = GameUi.Tiled(_receipt, "ui_hazard_ink", GameUi.Top, new Vector2(0f, -24f), new Vector2(864f, 16f), 1.5f);
            tape.color = new Color(1f, 1f, 1f, 0.25f);
            Outside(tape);

            BuildHeading();
            BuildTotals();
            BuildChart();
            BuildNew();
            BuildNext();
            Outside(GameUi.Tiled(_receipt, "ui_zigzag", GameUi.Bottom, new Vector2(0f, -10f), new Vector2(984f, 20f)));

            var buttons = GameUi.Layer(column, "Buttons");
            _resultsInput = buttons.gameObject.AddComponent<CanvasGroup>();
            GameUi.Button(buttons, "Ride again", GameUi.Middle, new Vector2(0f, -682f), new Vector2(984f, 220f), true,
                () => RetryPressed?.Invoke(), 84, 54, "glyph_retry", 88f);
            GameUi.Button(buttons, "Home", GameUi.Bottom, new Vector2(0f, 90f), new Vector2(600f, 156f), false,
                () => HomePressed?.Invoke(), 48, 31, "glyph_home", 56f);
            _results.SetActive(false);
        }

        /// <summary>Keeps a decoration out of the layout group.</summary>
        private static void Outside(Component decoration) => decoration.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

        private RectTransform Block(string name, float height)
        {
            var block = UiFactory.CreateRect(name, _receipt);
            block.sizeDelta = new Vector2(984f, height);
            return block;
        }

        private GameObject Divider()
        {
            var block = Block("Divider", 14f);
            GameUi.Tiled(block, "ui_perforation", GameUi.Middle, Vector2.zero, new Vector2(912f, 6f)).color =
                new Color(Palette.PaperInk.r, Palette.PaperInk.g, Palette.PaperInk.b, 0.5f);
            return block.gameObject;
        }

        private static TextMeshProUGUI Printed(Transform parent, int size, float min, Vector2 offset, Vector2 box, Color color,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left) =>
            GameUi.Text(parent, "", size, GameUi.Middle, offset, box, color, min, alignment);

        private void BuildHeading()
        {
            var title = Block("Title", 124f);
            _stamp = GameUi.Sprite(title, "ui_stamp", GameUi.Middle, Vector2.zero, new Vector2(720f, 136f));
            _resultsTitle = Printed(title, 88, 56f, Vector2.zero, new Vector2(688f, 120f), Palette.PaperInk, TextAlignmentOptions.Center);
            GameUi.Sprite(Block("Barcode", 74f), "ui_barcode", GameUi.Middle, Vector2.zero, new Vector2(360f, 46f)).color = Palette.PaperInk;

            var time = Block("Time", 88f);
            GameUi.Sprite(time, "icon_clock", GameUi.Middle, new Vector2(-412f, 0f), new Vector2(72f, 72f));
            _resultTime = Printed(time, 72, 50f, new Vector2(-244f, 0f), new Vector2(232f, 84f), Palette.PaperInk);
            _resultSurvived = Printed(time, 30, 26f, new Vector2(-16f, -2f), new Vector2(200f, 44f), Palette.PaperMuted);
            var best = GameUi.Sprite(time, "ui_stamp", GameUi.Middle, new Vector2(272f, 0f), new Vector2(352f, 96f));
            best.rectTransform.localEulerAngles = new Vector3(0f, 0f, 4f);
            _newBest = best.gameObject;
            _newBestText = Printed(best.transform, 40, 28f, Vector2.zero, new Vector2(324f, 76f), Palette.StampRed, TextAlignmentOptions.Center);
            _oldBest = Printed(time, 40, 28f, new Vector2(272f, 0f), new Vector2(324f, 76f), Palette.PaperMuted,
                TextAlignmentOptions.Right);

            var kills = Block("Kills", 68f);
            GameUi.Sprite(kills, "icon_drone_down", GameUi.Middle, new Vector2(-412f, 0f), new Vector2(56f, 56f));
            _resultKills = Printed(kills, 48, 33f, new Vector2(-280f, 0f), new Vector2(160f, 60f), Palette.PaperInk);
            _resultKillsLabel = Printed(kills, 30, 26f, new Vector2(-96f, -2f), new Vector2(200f, 44f), Palette.PaperMuted);
            GameUi.Sprite(kills, "icon_parcel", GameUi.Middle, new Vector2(128f, 0f), new Vector2(56f, 56f));
            _resultLevel = Printed(kills, 48, 33f, new Vector2(308f, 0f), new Vector2(272f, 60f), Palette.PaperInk);
        }

        private void BuildTotals()
        {
            Divider();
            var coins = Block("Coins", 120f);
            var row = coins.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.childAlignment = TextAnchor.MiddleCenter;
            row.spacing = 24f;
            row.childControlWidth = true;
            row.childControlHeight = false; // the 104 px line is taller than the block
            row.childForceExpandWidth = false;
            row.childForceExpandHeight = false;
            var coin = GameUi.Sprite(coins, "icon_coin", GameUi.Middle, Vector2.zero, new Vector2(112f, 112f));
            var element = coin.gameObject.AddComponent<LayoutElement>();
            element.minWidth = element.preferredWidth = element.preferredHeight = 112f;
            _earned = Printed(coins, 104, 67f, Vector2.zero, new Vector2(700f, 148f), Palette.PaperInk);
        }

        private void BuildChart()
        {
            _chartDivider = Divider();
            _chart = Block("Chart", ChartRows * ChartRowHeight);
            for (int i = 0; i < ChartRows; i++)
            {
                // Damage per weapon: icon, name, bar scaled to the top weapon, number.
                var row = GameUi.Group(_chart, "Row", GameUi.Top, new Vector2(0f, -ChartRowHeight * (i + 0.5f)),
                    new Vector2(984f, ChartRowHeight));
                _chartRows[i] = row.gameObject;
                _chartIcons[i] = GameUi.Sprite(row, "icon_headlight", GameUi.Middle, new Vector2(-420f, 0f), new Vector2(56f, 56f));
                _chartNames[i] = Printed(row, 32, 26f, new Vector2(-249f, 0f), new Vector2(262f, 52f), Palette.PaperInk);
                GameUi.Solid(row, Palette.PaperEdge, GameUi.Middle, new Vector2(98f, 0f), new Vector2(ChartWidth, 36f));
                _chartBars[i] = Fill(row, i == 0 ? "ui_bar_paper_ink" : "ui_bar_paper_teal", GameUi.Middle,
                    new Vector2(98f - ChartWidth * 0.5f, 0f), 36f);
                _chartValues[i] = Printed(row, 32, 26f, new Vector2(384f, 0f), new Vector2(144f, 52f), Palette.PaperInk,
                    TextAlignmentOptions.Right);
            }
        }

        private void BuildNew()
        {
            _newDivider = Divider();
            var block = Block("New", 170f);
            _newBlock = block.gameObject;
            _newHead = Printed(block, 32, 26f, new Vector2(-236f, 63f), new Vector2(440f, 44f), Palette.PaperMuted);
            for (int i = 0; i < NewSlots; i++)
            {
                _newPlates[i] = new ItemPlate(block, GameUi.Middle, new Vector2(-400f + 124f * i, -25f), 112f, 84f);
            }

            var tile = GameUi.Sprite(block, "ui_tile_on", GameUi.Middle, new Vector2(228f, 0f), new Vector2(456f, 170f)).transform;
            _unlock = tile.gameObject;
            GameUi.MapCrop(tile, "map_harbor_ring", new Rect(0.067f, 0.473f, 0.46f, 0.46f), GameUi.Middle, new Vector2(-143f, 0f),
                new Vector2(138f, 138f));
            GameUi.Sprite(tile, "ui_chip", GameUi.Middle, new Vector2(7f, 39f), new Vector2(130f, 52f)).color = Palette.Parcel;
            _unlockNew = Printed(tile, 30, 26f, new Vector2(7f, 39f), new Vector2(122f, 48f), Palette.PaperInk, TextAlignmentOptions.Center);
            _unlockName = Printed(tile, 40, 28f, new Vector2(79f, -31f), new Vector2(274f, 68f), Palette.Ink);
        }

        private void BuildNext()
        {
            var block = Block("Next", 100f);
            _next = block.gameObject;
            _nextIcon = UiFactory.CreateImage(block, null, new Vector2(-367f, 0f), new Vector2(178f, 116f), Color.white);
            _nextLabel = Printed(block, 34, 26f, new Vector2(-20f, 25f), new Vector2(480f, 50f), Palette.PaperInk);
            _nextValue = Printed(block, 34, 26f, new Vector2(341f, 25f), new Vector2(230f, 50f), Palette.PaperInk,
                TextAlignmentOptions.Right);
            GameUi.Solid(block, Palette.PaperEdge, GameUi.Middle, new Vector2(98f, -28f), new Vector2(NextWidth, 36f));
            _nextFill = Fill(block, "ui_bar_paper_xp", GameUi.Middle, new Vector2(98f - NextWidth * 0.5f, -28f), 36f);
            var check = GameUi.Sprite(block, "glyph_check", GameUi.Middle, new Vector2(422f, -28f), new Vector2(30f, 30f));
            check.color = Palette.PaperInk;
            _nextCheck = check.gameObject;
        }

        public void ShowResults(ShiftSummary shift)
        {
            _resultsTitle.text = UiFactory.Localize(shift.Won ? "Delivered!" : "Shift over");
            _resultsTitle.color = shift.Won ? Palette.StampRed : Palette.PaperInk;
            _stamp.enabled = shift.Won;
            _resultTime.text = Clock(shift.Seconds);
            _resultSurvived.text = UiFactory.Localize("Survived");
            _newBest.SetActive(shift.NewBest);
            _newBestText.text = UiFactory.Localize("New best!");
            _oldBest.gameObject.SetActive(!shift.NewBest);
            _oldBest.text = $"{UiFactory.Localize("Best")} {Clock(shift.Best)}";
            _resultKills.text = shift.Kills.ToString();
            _resultKillsLabel.text = UiFactory.Localize("kills");
            _resultLevel.text = $"{UiFactory.Localize("Lv")} {shift.Level}";

            var bars = ShowChart(shift);
            bool news = ShowNew(shift);
            _newBlock.SetActive(news);
            bool next = ShowNext(shift.Garage);
            _newDivider.SetActive(news || next); // one line above what is new and what to buy
            _next.SetActive(next);

            _results.SetActive(true);
            _hudFade.alpha = 0f;
            Play(shift, bars);
            Joystick.Release();
            Joystick.enabled = false;
        }

        /// <summary>Fills the damage rows, strongest first, and returns each bar's full length (0..1).</summary>
        private float[] ShowChart(ShiftSummary shift)
        {
            var rows = new List<(ItemKind item, float damage)>();
            for (int i = 0; i < Loadout.ItemCount; i++)
            {
                if (shift.Damage[i] > 0f)
                {
                    rows.Add(((ItemKind)i, shift.Damage[i]));
                }
            }

            rows.Sort((a, b) => b.damage.CompareTo(a.damage));
            var bars = new float[ChartRows];
            float top = rows.Count > 0 ? rows[0].damage : 1f;
            for (int i = 0; i < ChartRows; i++)
            {
                bool shown = i < rows.Count;
                _chartRows[i].SetActive(shown);
                if (shown)
                {
                    var (item, damage) = rows[i];
                    bool evolved = shift.Loadout.Evolved(item);
                    bars[i] = damage / top;
                    _chartIcons[i].sprite = GameArt.Get(ItemText.Icon(item, evolved));
                    _chartNames[i].text = UiFactory.Localize(evolved ? ItemText.EvolvedName(item) : ItemText.Name(item));
                    _chartValues[i].text = UiFactory.Tabular(Mathf.RoundToInt(damage).ToString());
                    SetFill(_chartBars[i], ChartWidth, bars[i]);
                }
            }

            _chart.sizeDelta = new Vector2(984f, ChartRowHeight * Mathf.Min(rows.Count, ChartRows));
            _chart.gameObject.SetActive(rows.Count > 0);
            _chartDivider.SetActive(rows.Count > 0);
            return bars;
        }

        private bool ShowNew(ShiftSummary shift)
        {
            int count = 0;
            int slots = shift.RouteUnlocked ? NewSlots - 1 : NewSlots; // the Harbor Ring tile takes the last one's room
            for (int i = 0; i < Loadout.ItemCount && count < slots; i++)
            {
                if ((shift.NewEvolutions & 1 << i) != 0)
                {
                    _newPlates[count].Shown = true;
                    _newPlates[count++].Set((ItemKind)i, true);
                }
            }

            for (int i = 0; i < Loadout.ItemCount && count < slots; i++)
            {
                if ((shift.NewItems & 1 << i) != 0)
                {
                    _newPlates[count].Shown = true;
                    _newPlates[count++].Set((ItemKind)i, false);
                }
            }

            for (int i = count; i < NewSlots; i++)
            {
                _newPlates[i].Shown = false;
            }

            _newHead.gameObject.SetActive(count > 0);
            _newHead.text = $"{UiFactory.Localize("Codex")} · {UiFactory.Localize("NEW")}";
            _unlock.SetActive(shift.RouteUnlocked);
            _unlockNew.text = UiFactory.Localize("NEW");
            _unlockName.text = UiFactory.Localize("Harbor Ring");
            return count > 0 || shift.RouteUnlocked;
        }

        /// <summary>The first bike not owned, else the cheapest upgrade left; false when everything is bought.</summary>
        private bool ShowNext(GarageData garage)
        {
            string name = null;
            string icon = null;
            int cost = int.MaxValue;
            foreach (var model in new[] { BikeModel.Racer, BikeModel.Cargo })
            {
                if (name == null && !garage.Owns(model))
                {
                    name = UiFactory.Localize(model.ToString());
                    icon = model == BikeModel.Racer ? "bike_racer_side" : "bike_cargo_side";
                    cost = Garage.BikeCost;
                }
            }

            if (name == null)
            {
                foreach (GarageUpgrade upgrade in Enum.GetValues(typeof(GarageUpgrade)))
                {
                    int level = garage.Level(upgrade);
                    if (level < Garage.MaxLevel(upgrade) && Garage.Cost(upgrade, level) < cost)
                    {
                        cost = Garage.Cost(upgrade, level);
                        icon = ItemText.UpgradeIcon(upgrade);
                        name = UiFactory.Localize(ItemText.Upgrade(upgrade)).Split(':', '：')[0];
                    }
                }
            }

            if (name == null)
            {
                return false;
            }

            bool affordable = garage.coins >= cost;
            _nextIcon.sprite = GameArt.Get(icon);
            _nextLabel.text = $"{UiFactory.Localize("Garage")} · {name}";
            _nextValue.text = $"{garage.coins}/{cost}";
            _nextFill.sprite = GameArt.Get(affordable ? "ui_bar_paper_xp" : "ui_bar_paper_steel");
            SetFill(_nextFill, NextWidth, garage.coins / (float)cost);
            _nextCheck.SetActive(affordable);
            return true;
        }

        private void Play(ShiftSummary shift, float[] bars)
        {
            string coins = UiFactory.Localize("coins");
            _earned.text = $"+{shift.Earned} {coins}";
            // A thumb still steering must not leave the results, with or without motion.
            _resultsInput.blocksRaycasts = false;
            Tween.Delay(_resultsInput, ButtonDelay, group => group.blocksRaycasts = true, useUnscaledTime: true, warnIfTargetDestroyed: false);
            _receipt.anchoredPosition = Vector2.zero;
            if (JuiceFx.ReduceMotion)
            {
                return;
            }

            Tween.UIAnchoredPosition(_receipt, new Vector2(0f, 1700f), Vector2.zero, 0.32f, Ease.OutCubic, useUnscaledTime: true);
            if (shift.Won)
            {
                var stamp = _stamp.transform.parent;
                stamp.localScale = Vector3.zero; // not there until it slams down
                Tween.Delay(stamp, 0.45f, t => Slam(t), useUnscaledTime: true, warnIfTargetDestroyed: false);
            }

            if (shift.NewBest)
            {
                var best = _newBest.transform;
                best.localScale = Vector3.zero;
                Tween.Delay(best, 0.45f, t => Tween.Scale(t, 1.6f, 1f, 0.14f, Ease.InQuad, useUnscaledTime: true),
                    useUnscaledTime: true, warnIfTargetDestroyed: false);
            }

            Tween.Custom(_earned, 0f, shift.Earned, 0.6f, (label, value) => label.text = $"+{(int)value} {coins}", useUnscaledTime: true);
            for (int i = 0; i < ChartRows; i++)
            {
                if (bars[i] > 0f)
                {
                    var rect = _chartBars[i].rectTransform;
                    var full = rect.sizeDelta;
                    rect.sizeDelta = new Vector2(24f, full.y);
                    Tween.UISizeDelta(rect, rect.sizeDelta, full, 0.4f, startDelay: 0.06f * i, useUnscaledTime: true);
                }
            }
        }

        private void Slam(Transform stamp)
        {
            Tween.Scale(stamp, 1.6f, 1f, 0.14f, Ease.InQuad, useUnscaledTime: true);
            Tween.ShakeLocalPosition(_receipt, new Vector3(6f, 6f, 0f), 0.2f, startDelay: 0.14f, useUnscaledTime: true);
        }

        public void HideResults()
        {
            Tween.StopAll(onTarget: _resultsInput);
            Tween.StopAll(onTarget: _receipt);
            Tween.StopAll(onTarget: _earned);
            Tween.StopAll(onTarget: _stamp.transform.parent);
            _stamp.transform.parent.localScale = Vector3.one;
            Tween.StopAll(onTarget: _newBest.transform);
            _newBest.transform.localScale = Vector3.one;
            _results.SetActive(false);
            _hudFade.alpha = 1f;
            Joystick.enabled = true;
        }
    }
}
