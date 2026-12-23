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
    /// <summary>The pause panel: the ride so far and the build, resume and home.</summary>
    public sealed partial class RideHud
    {
        private const float RowPitch = 148f;
        private const float ListTop = 156f;
        private const float ListHeight = 540f;

        private sealed class OwnedRow
        {
            public GameObject Root;
            public ItemPlate Plate;
            public TextMeshProUGUI Name;
            public TextMeshProUGUI Evolved;
            public readonly Image[] Pips = new Image[Loadout.MaxLevel];
        }

        private readonly TextMeshProUGUI[] _pauseStats = new TextMeshProUGUI[3];
        private readonly OwnedRow[] _ownedRows = new OwnedRow[SlotsPerKind * 2];
        private GameObject _pause;
        private RectTransform _pausePanel;
        private RectTransform _ownedList;

        private void BuildPause(Transform canvas)
        {
            var root = GameUi.Popup(canvas, "Paused", 0.82f);
            _pause = root.gameObject;
            _pausePanel = GameUi.Layer(GameUi.Column(root), "Panel");

            GameUi.Sprite(_pausePanel, "ui_panel", GameUi.Middle, new Vector2(0f, -92f), new Vector2(984f, 1608f));
            GameUi.Tiled(_pausePanel, "ui_hazard_tile", GameUi.Middle, new Vector2(0f, 689f), new Vector2(864f, 22f), 1.09f);
            GameUi.Shadowed(GameUi.Text(_pausePanel, "Paused", 96, GameUi.Middle, new Vector2(0f, 584f), new Vector2(840f, 132f),
                Palette.Ink, 67f));

            string[] icons = { "icon_clock", "icon_drone_down", "icon_parcel" };
            string[] labels = { "Survived", "kills", "Lv" };
            for (int i = 0; i < _pauseStats.Length; i++)
            {
                float x = -312f + 312f * i;
                GameUi.Sprite(_pausePanel, "ui_tile", GameUi.Middle, new Vector2(x, 374f), new Vector2(288f, 236f));
                GameUi.Sprite(_pausePanel, icons[i], GameUi.Middle, new Vector2(x, 434f), new Vector2(84f, 84f));
                _pauseStats[i] = GameUi.Text(_pausePanel, "", 60, GameUi.Middle, new Vector2(x, 354f), new Vector2(264f, 76f), Palette.Ink, 42f);
                GameUi.Text(_pausePanel, labels[i], 30, GameUi.Middle, new Vector2(x, 294f), new Vector2(264f, 48f), Palette.Muted, 26f);
            }

            GameUi.Text(_pausePanel, "Bike parts", 40, GameUi.Middle, new Vector2(0f, 196f), new Vector2(912f, 56f), Palette.Bike, 28f,
                TextAlignmentOptions.Left);
            BuildOwnedList(_pausePanel);

            GameUi.Button(_pausePanel, "Resume", GameUi.Middle, new Vector2(0f, -524f), new Vector2(912f, 248f), true,
                () => ResumePressed?.Invoke(), 84, 54, "glyph_play", 80f);
            GameUi.Button(_pausePanel, "Home", GameUi.Middle, new Vector2(0f, -760f), new Vector2(912f, 184f), false,
                () => HomePressed?.Invoke(), 56, 36, "glyph_home", 64f);
            _pause.SetActive(false);
        }

        /// <summary>Two columns that scroll once there are more parts than fit.</summary>
        private void BuildOwnedList(Transform parent)
        {
            var view = GameUi.Group(parent, "Parts", GameUi.Middle, new Vector2(0f, ListTop - ListHeight * 0.5f),
                new Vector2(912f, ListHeight));
            view.gameObject.AddComponent<Image>().color = Color.clear; // catches the drag
            view.gameObject.AddComponent<RectMask2D>();
            _ownedList = UiFactory.CreateRect("List", view);
            _ownedList.anchorMin = new Vector2(0f, 1f);
            _ownedList.anchorMax = Vector2.one;
            _ownedList.pivot = new Vector2(0.5f, 1f);
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = _ownedList;
            scroll.viewport = view;
            scroll.horizontal = false;

            for (int i = 0; i < _ownedRows.Length; i++)
            {
                var row = new OwnedRow();
                var tile = GameUi.Sprite(_ownedList, "ui_tile", GameUi.Top, new Vector2(i % 2 == 0 ? -231f : 231f, -72f - RowPitch * (i / 2)),
                    new Vector2(450f, 136f)).transform;
                row.Root = tile.gameObject;
                row.Plate = new ItemPlate(tile, GameUi.Middle, new Vector2(-161f, 0f), 100f, 76f);
                row.Name = GameUi.Text(tile, "", 34, GameUi.Middle, new Vector2(58f, 24f), new Vector2(310f, 56f), Palette.Ink, 26f,
                    TextAlignmentOptions.Left);
                row.Evolved = GameUi.Text(tile, "EVOLVE", 28, GameUi.Middle, new Vector2(53f, -29f), new Vector2(300f, 42f), Palette.Elite, 26f,
                    TextAlignmentOptions.Left);
                for (int k = 0; k < row.Pips.Length; k++)
                {
                    row.Pips[k] = GameUi.Sprite(tile, "ui_pip_off", GameUi.Middle, new Vector2(-75f + 50f * k, -26f), new Vector2(44f, 20f));
                }

                _ownedRows[i] = row;
            }
        }

        public void ShowPause(Ride ride)
        {
            SetLoadout(ride.Loadout);
            _pauseStats[0].text = Clock((int)ride.Time);
            _pauseStats[1].text = ride.Kills.ToString();
            _pauseStats[2].text = ride.Level.ToString();
            for (int i = 0; i < _ownedRows.Length; i++)
            {
                var row = _ownedRows[i];
                row.Root.SetActive(i < _owned.Count);
                if (i >= _owned.Count)
                {
                    continue;
                }

                var item = _owned[i];
                bool evolved = ride.Loadout.Evolved(item);
                row.Plate.Set(item, evolved);
                row.Name.text = UiFactory.Localize(evolved ? ItemText.EvolvedName(item) : ItemText.Name(item));
                row.Evolved.gameObject.SetActive(evolved);
                string filled = ItemText.IsWeapon(item) ? "ui_pip_cyan" : "ui_pip_steel";
                for (int k = 0; k < row.Pips.Length; k++)
                {
                    row.Pips[k].gameObject.SetActive(!evolved);
                    row.Pips[k].sprite = GameArt.Get(k < ride.Loadout.Level(item) ? filled : "ui_pip_off");
                }
            }

            _ownedList.sizeDelta = new Vector2(0f, RowPitch * ((_owned.Count + 1) / 2));
            _ownedList.anchoredPosition = Vector2.zero;
            _pause.SetActive(true);
            _hudFade.alpha = 0f;
            Tween.StopAll(onTarget: _pausePanel);
            _pausePanel.localScale = Vector3.one;
            if (!JuiceFx.ReduceMotion)
            {
                Tween.Scale(_pausePanel, 0.92f, 1f, 0.16f, Ease.OutQuad, useUnscaledTime: true);
            }

            Joystick.Release();
            Joystick.enabled = false;
        }

        public void HidePause()
        {
            _pause.SetActive(false);
            _hudFade.alpha = 1f;
            Joystick.enabled = true;
        }
    }
}
