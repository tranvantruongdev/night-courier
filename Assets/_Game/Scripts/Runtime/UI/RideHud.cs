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
    /// <summary>
    /// The ride's screen: level, HP, XP, time and kills at the top with the loadout, boss and radio strips under
    /// them, the speed gauge bottom-left (gold in the bonus zone), the floating joystick over everything else, and
    /// the level-up, pause and results panels (the other parts of this class). Everything called every frame only
    /// touches a label when its value changed. Of those, the clock builds a new string, once a second.
    /// </summary>
    public sealed partial class RideHud
    {
        private const int SlotsPerKind = 6;
        private const float BarWidth = 520f;
        private const float GaugeWidth = 448f;
        private const float BossBarWidth = 824f;
        private const float RadioSeconds = 4f;
        private const float RadioY = -338f;
        private const float RadioUnderBossY = -412f;
        private const float BossY = -326f;

        private sealed class Slot
        {
            public ItemKind Item;
            public int Level;
            public bool Evolved;
            public RectTransform Root;
            public ItemPlate Plate;
            public LevelChip Chip;
        }

        private readonly List<ItemKind> _owned = new List<ItemKind>();
        private readonly Slot[] _weaponSlots = new Slot[SlotsPerKind];
        private readonly Slot[] _passiveSlots = new Slot[SlotsPerKind];
        private Loadout _loadout;
        private CanvasGroup _hudFade; // the HUD is out of sight behind the panels

        private TextMeshProUGUI _time;
        private TextMeshProUGUI _kills;
        private TextMeshProUGUI _level;
        private Image _hpFill;
        private Image _hpFlash;
        private Image _xpFill;
        private Image _speedFill;
        private Image _speedBolt;
        private TextMeshProUGUI _speedLabel;
        private TextMeshProUGUI _hint;
        private Image _hurt;
        private GameObject _boss;
        private RectTransform _bossRect;
        private Image _bossIcon;
        private Image _bossFill;
        private TextMeshProUGUI _bossName;
        private TextMeshProUGUI _bossPercent;
        private CanvasGroup _radioGroup;
        private RectTransform _radioRect;
        private TextMeshProUGUI _radio;

        private int _shownSeconds = -1;
        private int _shownKills = -1;
        private int _shownLevel = -1;
        private int _shownPercent;
        private bool _shownBonus;
        private EnemyKind _bossKind;
        private float _bossFraction;
        private float _bossAge;
        private float _radioLeft;
        private float _radioFor;

        public event Action PausePressed;
        public event Action ResumePressed;
        public event Action RetryPressed;
        public event Action HomePressed;
        public event Action RerollPressed;

        public FloatingJoystick Joystick { get; private set; }

        /// <param name="leftHanded">Mirror the corners: speed gauge bottom-right, pause top-left, away from the left thumb.</param>
        public static RideHud Create(float bonusFraction, bool leftHanded = false, float joystickScale = 1f, float joystickOpacity = 1f)
        {
            var hud = new RideHud();
            UiFactory.EnsureEventSystem();
            var canvas = UiFactory.CreateCanvas("Ride HUD").transform;

            hud._hurt = UiFactory.CreatePanel(canvas, Color.clear);
            hud._hurt.raycastTarget = false;

            var touch = UiFactory.CreateRect("Touch", canvas);
            UiFactory.Stretch(touch);
            hud.Joystick = FloatingJoystick.Create(touch, joystickScale, joystickOpacity);

            var scrim = GameUi.Sprite(canvas, "ui_scrim_top", GameUi.Top, Vector2.zero, new Vector2(0f, 460f)).rectTransform;
            scrim.anchorMin = new Vector2(0f, 1f);
            scrim.anchorMax = Vector2.one;
            scrim.anchoredPosition = new Vector2(0f, -230f);

            var column = GameUi.Column(canvas);
            hud._hudFade = column.gameObject.AddComponent<CanvasGroup>();
            hud.BuildStatus(column, leftHanded);
            hud.BuildLoadoutRow(column);
            hud.BuildBoss(column);
            hud.BuildRadio(column);
            hud.BuildGauge(column, leftHanded, bonusFraction);
            hud._hint = GameUi.Shadowed(GameUi.Text(column, "Drag to steer. You can't stop — keep moving!", 52,
                new Vector2(0.5f, 0.3f), Vector2.zero, new Vector2(900f, 200f), Palette.Ink));

            hud.BuildPause(canvas);
            hud.BuildLevelUp(canvas);
            hud.BuildResults(canvas);
            hud.BuildFlight(canvas);
            return hud;
        }

        private void BuildStatus(Transform column, bool leftHanded)
        {
            var levelAnchor = leftHanded ? GameUi.TopRight : GameUi.TopLeft;
            float side = leftHanded ? -1f : 1f;
            var plate = GameUi.Sprite(column, "ui_tile_on", levelAnchor, new Vector2(84f * side, -94f), new Vector2(120f, 132f)).transform;
            GameUi.Text(plate, "Lv", 28, GameUi.Middle, new Vector2(0f, 35f), new Vector2(116f, 38f), Palette.Bike, 26f);
            _level = GameUi.Text(plate, "", 60, GameUi.Middle, new Vector2(0f, -18f), new Vector2(116f, 72f), Palette.Ink, 42f);

            _hpFill = Bar(column, "ui_bar_fill_hp", new Vector2(-92f, -68f), new Vector2(528f, 48f));
            _hpFlash = UiFactory.CreateRounded(_hpFill.transform, Vector2.zero, Vector2.zero, Color.clear, 12);
            UiFactory.Stretch(_hpFlash.rectTransform);
            GameUi.Sprite(column, "icon_heart", GameUi.Top, new Vector2(-356f, -68f), new Vector2(64f, 64f));
            _xpFill = Bar(column, "ui_bar_fill_xp", new Vector2(-92f, -124f), new Vector2(528f, 32f));
            GameUi.Sprite(column, "icon_parcel", GameUi.Top, new Vector2(-356f, -124f), new Vector2(60f, 60f));

            GameUi.Sprite(column, "ui_tile", GameUi.TopRight, new Vector2(-258f, -66f), new Vector2(188f, 68f));
            GameUi.Sprite(column, "icon_clock", GameUi.TopRight, new Vector2(-325f, -66f), new Vector2(42f, 42f));
            _time = GameUi.Text(column, "", 44, GameUi.TopRight, new Vector2(-236f, -66f), new Vector2(136f, 64f), Palette.Ink, 30f);
            GameUi.Sprite(column, "icon_drone_down", GameUi.TopRight, new Vector2(-322f, -130f), new Vector2(44f, 44f));
            _kills = GameUi.Shadowed(GameUi.Text(column, "", 36, GameUi.TopRight, new Vector2(-229f, -130f), new Vector2(130f, 48f),
                Palette.Ink, 26f, TextAlignmentOptions.Left));

            GameUi.IconButton(column, "Pause", "glyph_pause", leftHanded ? GameUi.TopLeft : GameUi.TopRight,
                new Vector2(-88f * side, -94f), new Vector2(128f, 140f), 54f, () => PausePressed?.Invoke());
        }

        private void BuildLoadoutRow(Transform column)
        {
            for (int i = 0; i < SlotsPerKind; i++)
            {
                _weaponSlots[i] = CreateSlot(column, new Vector2(62f + 80f * i, -224f), 76f, 58f, 3f, new Vector2(22f, -25f),
                    new Vector2(40f, 34f), Palette.WeaponChip);
                _passiveSlots[i] = CreateSlot(column, new Vector2(560f + 68f * i, -224f), 64f, 48f, 1f, new Vector2(18f, -25f),
                    new Vector2(36f, 34f), Palette.PassiveChip);
            }
        }

        private static Slot CreateSlot(Transform column, Vector2 offset, float plate, float icon, float iconLift, Vector2 chipOffset,
            Vector2 chipSize, Color chipColor)
        {
            var slot = new Slot { Root = GameUi.Group(column, "Slot", GameUi.TopLeft, offset, new Vector2(plate, plate)) };
            slot.Plate = new ItemPlate(slot.Root, GameUi.Middle, Vector2.zero, plate, icon);
            slot.Plate.Icon.rectTransform.anchoredPosition = new Vector2(0f, iconLift);
            slot.Chip = new LevelChip(slot.Root, chipOffset, chipSize, chipColor);
            slot.Root.gameObject.SetActive(false);
            return slot;
        }

        private void BuildBoss(Transform column)
        {
            _bossRect = GameUi.Group(column, "Boss strip", GameUi.Top, new Vector2(0f, BossY), new Vector2(1032f, 72f));
            _boss = _bossRect.gameObject;
            var back = GameUi.Sprite(_bossRect, "ui_tile", GameUi.Middle, Vector2.zero, new Vector2(1032f, 72f));
            back.color = new Color(1f, 1f, 1f, 0.65f);
            _bossIcon = GameUi.Sprite(_bossRect, "boss_dispatcher", GameUi.Middle, new Vector2(-476f, 0f), new Vector2(56f, 56f));
            _bossIcon.preserveAspect = true; // the Freight Hauler isn't square
            GameUi.Sprite(_bossRect, "ui_bar_track", GameUi.Middle, new Vector2(-20f, 0f), new Vector2(832f, 40f));
            _bossFill = Fill(_bossRect, "ui_bar_fill_boss", GameUi.Middle, new Vector2(-20f - BossBarWidth * 0.5f, 0f), 32f);
            _bossName = GameUi.Shadowed(GameUi.Text(_bossRect, "", 30, GameUi.Middle, new Vector2(-136f, 0f), new Vector2(560f, 40f),
                Palette.Ink, 26f, TextAlignmentOptions.Left));
            _bossPercent = GameUi.Shadowed(GameUi.Text(_bossRect, "", 32, GameUi.Middle, new Vector2(452f, 0f), new Vector2(104f, 56f),
                Palette.Ink, 26f, TextAlignmentOptions.Right));
            _boss.SetActive(false);
        }

        private void BuildRadio(Transform column)
        {
            _radioRect = GameUi.Group(column, "Radio strip", GameUi.Top, new Vector2(0f, RadioY), new Vector2(1032f, 96f));
            _radioGroup = _radioRect.gameObject.AddComponent<CanvasGroup>();
            _radioGroup.alpha = 0f;
            _radioGroup.blocksRaycasts = false;
            GameUi.Sprite(_radioRect, "ui_tile", GameUi.Middle, Vector2.zero, new Vector2(1032f, 96f));
            GameUi.Sprite(_radioRect, "glyph_radio", GameUi.Middle, new Vector2(-468f, 0f), new Vector2(56f, 56f)).color = Palette.Bike;
            _radio = GameUi.Shadowed(GameUi.Text(_radioRect, "", 30, GameUi.Middle, new Vector2(38f, 0f), new Vector2(924f, 84f),
                Palette.Ink, alignment: TextAlignmentOptions.Left));
            _radio.fontSizeMin = 28f;
            _radio.fontSizeMax = 30f;
            _radio.enableAutoSizing = true;
            _radio.lineSpacing = -30f;
        }

        private void BuildGauge(Transform column, bool leftHanded, float bonusFraction)
        {
            var corner = leftHanded ? GameUi.BottomRight : GameUi.BottomLeft;
            var gauge = GameUi.Group(column, "Speed", corner, new Vector2(leftHanded ? -284f : 284f, 100f), new Vector2(520f, 152f));
            GameUi.Sprite(gauge, "ui_panel", GameUi.Middle, Vector2.zero, new Vector2(520f, 152f)).color = new Color(1f, 1f, 1f, 0.92f);
            _speedBolt = GameUi.Sprite(gauge, "glyph_bolt", GameUi.Middle, new Vector2(-218f, 32f), new Vector2(44f, 44f));
            _speedBolt.color = Palette.Bike;
            _speedLabel = GameUi.Shadowed(GameUi.Text(gauge, "SPEED", 34, GameUi.Middle, new Vector2(-10f, 32f), new Vector2(360f, 56f),
                Palette.Ink, 26f, TextAlignmentOptions.Left));
            GameUi.Sprite(gauge, "ui_gauge_track", GameUi.Middle, new Vector2(0f, -32f), new Vector2(GaugeWidth, 52f));
            _speedFill = GameUi.Sprite(gauge, "ui_gauge_fill_cyan", GameUi.Middle, new Vector2(0f, -32f), new Vector2(GaugeWidth, 52f));
            _speedFill.type = Image.Type.Filled;
            _speedFill.fillMethod = Image.FillMethod.Horizontal;
            _speedFill.fillAmount = 0f;
            GameUi.Solid(gauge, Palette.Bonus, GameUi.Middle, new Vector2(GaugeWidth * (bonusFraction - 0.5f), -28f), new Vector2(8f, 68f));
        }

        /// <summary>A track with its fill, both centred at a point under the top of the column; returns the fill.</summary>
        private static Image Bar(Transform column, string fill, Vector2 offset, Vector2 size)
        {
            GameUi.Sprite(column, "ui_bar_track", GameUi.Top, offset, size);
            return Fill(column, fill, GameUi.Top, new Vector2(offset.x - BarWidth * 0.5f, offset.y), size.y - 8f);
        }

        /// <summary>A bar fill growing to the right from <paramref name="left"/>; size it with <see cref="SetFill"/>.</summary>
        private static Image Fill(Transform parent, string sprite, Vector2 anchor, Vector2 left, float height)
        {
            var fill = GameUi.Sprite(parent, sprite, anchor, left, new Vector2(height, height));
            fill.rectTransform.pivot = new Vector2(0f, 0.5f);
            return fill;
        }

        private static void SetFill(Image fill, float width, float fraction)
        {
            fill.enabled = fraction > 0f;
            var rect = fill.rectTransform;
            rect.sizeDelta = new Vector2(Mathf.Max(24f, width * Mathf.Clamp01(fraction)), rect.sizeDelta.y); // 24: its two round ends
        }

        public void SetTime(float seconds)
        {
            int s = (int)seconds;
            if (s != _shownSeconds)
            {
                _shownSeconds = s;
                _time.text = UiFactory.Tabular(Clock(s));
            }
        }

        public void SetKills(int kills)
        {
            if (kills != _shownKills)
            {
                _shownKills = kills;
                _kills.SetText("{0}", kills);
            }
        }

        public void SetLevel(int level, float xpFraction)
        {
            SetFill(_xpFill, BarWidth, xpFraction);
            if (level != _shownLevel)
            {
                _shownLevel = level;
                _level.SetText("{0}", level);
            }
        }

        public void SetHp(float fraction) => SetFill(_hpFill, BarWidth, fraction);

        public void SetSpeed(float fraction, bool bonus)
        {
            _speedFill.fillAmount = fraction;
            if (bonus == _shownBonus)
            {
                return;
            }

            _shownBonus = bonus;
            _speedFill.sprite = GameArt.Get(bonus ? "ui_gauge_fill_gold" : "ui_gauge_fill_cyan");
            _speedBolt.color = bonus ? Palette.Bonus : Palette.Bike;
            _speedLabel.color = bonus ? Palette.Bonus : Palette.Ink;
        }

        /// <summary>Shows what the bike carries, in pick order; a new part punches in.</summary>
        public void SetLoadout(Loadout loadout)
        {
            if (loadout != _loadout)
            {
                _loadout = loadout; // a new ride
                _owned.Clear();
                for (int i = 0; i < SlotsPerKind; i++)
                {
                    _weaponSlots[i].Root.gameObject.SetActive(false);
                    _passiveSlots[i].Root.gameObject.SetActive(false);
                }
            }

            for (int i = 0; i < Loadout.ItemCount; i++)
            {
                var item = (ItemKind)i;
                if (loadout.Owns(item) && !_owned.Contains(item))
                {
                    _owned.Add(item);
                }
            }

            int weapons = 0, passives = 0;
            foreach (var item in _owned)
            {
                Show(ItemText.IsWeapon(item) ? _weaponSlots[weapons++] : _passiveSlots[passives++], item);
            }
        }

        private void Show(Slot slot, ItemKind item)
        {
            int level = _loadout.Level(item);
            bool evolved = _loadout.Evolved(item);
            bool shown = slot.Root.gameObject.activeSelf;
            if (shown && slot.Item == item && slot.Level == level && slot.Evolved == evolved)
            {
                return;
            }

            slot.Item = item;
            slot.Level = level;
            slot.Evolved = evolved;
            slot.Plate.Set(item, evolved);
            slot.Chip.Set(level, evolved);
            slot.Root.gameObject.SetActive(true);
            if (!shown && !JuiceFx.ReduceMotion)
            {
                Tween.Scale(slot.Root, 1.6f, 1f, 0.22f, Ease.OutBack, useUnscaledTime: true);
            }
        }

        /// <summary>The boss's health strip, dropping in and filling up the first time.</summary>
        public void SetBoss(EnemyKind kind, float fraction)
        {
            if (!_boss.activeSelf || kind != _bossKind)
            {
                _bossKind = kind;
                _bossAge = 0f;
                _shownPercent = -1;
                bool freight = kind == EnemyKind.Freight;
                _bossIcon.sprite = GameArt.Get(freight ? "boss_freight" : "boss_dispatcher");
                _bossName.text = UiFactory.Localize(freight ? "Freight Hauler" : "Dispatcher");
                _boss.SetActive(true);
            }

            _bossFraction = Mathf.Clamp01(fraction);
            int percent = Mathf.CeilToInt(_bossFraction * 100f);
            if (percent != _shownPercent)
            {
                _shownPercent = percent;
                _bossPercent.SetText("{0}%", percent);
            }

            AnimateBoss();
        }

        public void HideBoss() => _boss.SetActive(false);

        private void AnimateBoss()
        {
            float drop = JuiceFx.ReduceMotion ? 1f : Mathf.Clamp01(_bossAge / 0.24f);
            float fill = JuiceFx.ReduceMotion ? 1f : Mathf.Clamp01(_bossAge / 0.4f);
            _bossRect.anchoredPosition = new Vector2(0f, BossY + 120f * (1f - drop) * (1f - drop));
            SetFill(_bossFill, BossBarWidth, _bossFraction * fill);
        }

        /// <summary>A line from dispatch in the radio strip, fading out after a few seconds (call <see cref="Tick"/>).</summary>
        public void ShowRadio(string line, float seconds = RadioSeconds)
        {
            _radio.text = UiFactory.Localize(line);
            _radioLeft = _radioFor = seconds;
        }

        public void Tick(float dt)
        {
            _bossAge += dt;
            _radioLeft = Mathf.Max(0f, _radioLeft - dt * _hudFade.alpha); // waits while a panel hides the HUD
            float arrived = JuiceFx.ReduceMotion ? 1f : Mathf.Clamp01((_radioFor - _radioLeft) / 0.16f);
            _radioGroup.alpha = arrived * Mathf.Clamp01(_radioLeft / 0.6f); // full until the last 0.6 s
            _radioRect.anchoredPosition = new Vector2(0f, (_boss.activeSelf ? RadioUnderBossY : RadioY) + 24f * (1f - arrived));
        }

        public void HideHint() => _hint.gameObject.SetActive(false);

        public void FlashHurt()
        {
            _hurt.color = Color.clear;
            JuiceFx.Flash(_hurt, new Color(Palette.Hurt.r, Palette.Hurt.g, Palette.Hurt.b, 0.3f), 0.3f);
            _hpFlash.color = Color.clear;
            JuiceFx.Flash(_hpFlash, new Color(1f, 1f, 1f, 0.9f), 0.08f);
        }

        private static string Clock(int seconds) => $"{seconds / 60}:{seconds % 60:00}";
    }
}
