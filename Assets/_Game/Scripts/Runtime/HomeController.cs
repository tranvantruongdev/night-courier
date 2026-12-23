using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using NightCourier.Art;
using NightCourier.Core;
using NightCourier.UI;
using PrimeTween;
using Template.Core.Save;
using Template.Core.Settings;
using Template.Feel;
using Template.Game.Flow;
using Template.Infra;
using Template.Infra.Settings;
using Template.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightCourier
{
    /// <summary>
    /// The Title scene: the courier under the neon sign, best shift, coins, Ride and Settings. The route tickets,
    /// Garage, Codex and Controls are popups (the other parts of this class) that take Home's place while open.
    /// </summary>
    public sealed partial class HomeController : MonoBehaviour
    {
        private ScreenStack _stack;
        private SettingsPanelView _settingsView;
        private SettingsPresenter _settingsPresenter;
        private GameObject _home;
        private TextMeshProUGUI _coins;
        private string _languageAtOpen;
        private readonly List<object> _tweened = new List<object>(); // stopped when the scene goes away

        private void Start()
        {
            if (!BootGuard.EnsureBooted())
            {
                return;
            }

            UiFactory.EnsureEventSystem();
            Camera.main.backgroundColor = Palette.Night;
            var canvas = UiFactory.CreateCanvas("Home UI");
            _stack = canvas.gameObject.AddComponent<ScreenStack>();
            _stack.RootBackPressed += OnRootBack;

            BuildHome(canvas.transform);
            BuildGarage(canvas.transform);
            BuildCodex(canvas.transform);
            BuildMaps(canvas.transform);
            BuildControls(canvas.transform);
            _settingsView = SettingsPanelView.Create(canvas.transform); // its dim covers the notch too; the card stays clear
            _settingsView.CloseRequested += () => CloseSettings().Forget();
            Refresh();
        }

        private void BuildHome(Transform canvas)
        {
            var home = GameUi.Layer(canvas, "Home");
            _home = home.gameObject;
            GameUi.Background(home);
            var art = GameUi.Column(home);

            var sign = GameUi.Layer(art, "Sign");
            var group = sign.gameObject.AddComponent<CanvasGroup>();
            GameUi.Sprite(sign, "sign_title", GameUi.Top, new Vector2(0f, -270f), new Vector2(960f, 460f));
            var glow = Palette.Bike;
            glow.a = 0.08f;
            GameUi.Sprite(sign, "fx_glow", GameUi.Top, new Vector2(0f, -256f), new Vector2(820f, 340f)).color = glow;
            var title = GameUi.Shadowed(GameUi.Text(sign, "Night Courier", 108, GameUi.Top, new Vector2(0f, -256f),
                new Vector2(740f, 260f), Palette.Ink, 64f));
            title.characterSpacing = 3.7f; // 4 px at full size
            GameUi.Stack(title);

            var courier = GameUi.Layer(art, "Courier");
            var rider = GameUi.Sprite(courier, "hero_rider", GameUi.Middle, new Vector2(0f, 120f), new Vector2(864f, 728f));
            IdleMotion.Add(rider.rectTransform, 1.2f, 6f, 0f);

            // Dims the street behind the buttons, past the safe area to the screen's edges.
            var scrim = GameUi.Sprite(home, "ui_scrim_bottom", GameUi.Bottom, Vector2.zero, new Vector2(0f, 830f)).rectTransform;
            scrim.anchorMin = Vector2.zero;
            scrim.anchorMax = new Vector2(1f, 0f);
            scrim.anchoredPosition = new Vector2(0f, 415f);

            BuildHomeButtons(GameUi.Column(home));

            if (!JuiceFx.ReduceMotion)
            {
                group.alpha = 0f; // flickers on in three steps
                _tweened.Add(group);
                Tween.Custom(group, 0f, 1f, 0.24f, (target, t) => target.alpha = Mathf.Ceil(t * 3f) / 3f, useUnscaledTime: true);
                _tweened.Add(courier);
                Tween.UIAnchoredPosition(courier, new Vector2(-1100f, 0f), Vector2.zero, 0.32f, Ease.OutCubic, useUnscaledTime: true);
            }
        }

        private void BuildHomeButtons(Transform column)
        {
            int best = Services.Get<SaveService>().Data.bestScore;
            Chip(column, new Vector2(-222f, 668f), 500f, "icon_clock", -418f);
            GameUi.Text(column, "Best shift", 32, GameUi.Bottom, new Vector2(-250f, 668f), new Vector2(240f, 84f), Palette.Muted, 26f,
                TextAlignmentOptions.Left);
            Value(column, new Vector2(-64f, 668f)).text = $"{best / 60}:{best % 60:00}";
            Chip(column, new Vector2(260f, 668f), 424f, "icon_coin", 102f);
            GameUi.Text(column, "coins", 32, GameUi.Bottom, new Vector2(225f, 668f), new Vector2(150f, 84f), Palette.Muted, 26f,
                TextAlignmentOptions.Left);
            _coins = Value(column, new Vector2(376f, 668f));

            // Ride breathes on a holder, so the press squash keeps the button's own scale.
            var ride = GameUi.Group(column, "Ride", GameUi.Bottom, new Vector2(0f, 472f), new Vector2(944f, 248f));
            GameUi.Button(ride, "Ride", GameUi.Middle, Vector2.zero, new Vector2(944f, 248f), true, OpenMaps, 112, 72, "glyph_bike", 150f, 40f);
            IdleMotion.Add(ride, 1.6f, 0f, 0.03f);

            var size = new Vector2(244f, 248f);
            GameUi.TileButton(column, "Garage", "glyph_garage", GameUi.Bottom, new Vector2(-378f, 176f), size, OpenGarage);
            GameUi.TileButton(column, "Codex", "glyph_codex", GameUi.Bottom, new Vector2(-126f, 176f), size, OpenCodex);
            GameUi.TileButton(column, "Controls", "glyph_controls", GameUi.Bottom, new Vector2(126f, 176f), size, OpenControls);
            GameUi.TileButton(column, "Settings", "glyph_settings", GameUi.Bottom, new Vector2(378f, 176f), size,
                () => OpenSettings().Forget());
        }

        private static void Chip(Transform column, Vector2 offset, float width, string icon, float iconX)
        {
            GameUi.Sprite(column, "ui_tile", GameUi.Bottom, offset, new Vector2(width, 104f));
            GameUi.Sprite(column, icon, GameUi.Bottom, new Vector2(iconX, offset.y), new Vector2(72f, 72f));
        }

        private static TextMeshProUGUI Value(Transform column, Vector2 offset) =>
            GameUi.Shadowed(GameUi.Text(column, "", 48, GameUi.Bottom, offset, new Vector2(144f, 84f), Palette.Ink, 33f,
                TextAlignmentOptions.Right));

        /// <summary>A hidden popup over the dimmed street, with the column to lay it out in.</summary>
        private static GameObject CreatePopup(Transform canvas, string name, float dim, out RectTransform column)
        {
            var root = GameUi.Popup(canvas, name, dim);
            GameUi.Background(root).transform.SetAsFirstSibling();
            column = GameUi.Column(root);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // Home is hidden under an open popup, which also stops its idle loops.
        private void Open(GameObject popup)
        {
            _home.SetActive(false);
            popup.SetActive(true);
        }

        private void Close(GameObject popup)
        {
            popup.SetActive(false);
            _home.SetActive(true);
        }

        /// <summary>
        /// Android Back with nothing on the screen stack: these popups are plain objects, not stack screens, so close the
        /// open one first. Quit only from Home itself.
        /// </summary>
        private void OnRootBack()
        {
            foreach (var popup in new[] { _maps, _garage, _codex, _controls })
            {
                if (popup.activeSelf)
                {
                    Close(popup);
                    return;
                }
            }

            Application.Quit();
        }

        private void Refresh()
        {
            var data = Services.Get<SaveService>().Data.GetGame<GarageData>();
            _coins.text = data.coins.ToString();
            RefreshGarage(data);
        }

        private static void Store(SaveService save, GarageData data)
        {
            save.Data.SetGame(data);
            save.MarkDirty();
            save.Save();
        }

        private async UniTaskVoid OpenSettings()
        {
            var settings = Services.Get<SettingsService>();
            _languageAtOpen = settings.Current.language;
            _settingsPresenter = new SettingsPresenter(settings.Current);
            _settingsPresenter.SettingsChanged += _ => settings.Apply();
            _settingsPresenter.Attach(_settingsView);
            await _stack.PushAsync(_settingsView);
        }

        private async UniTaskVoid CloseSettings()
        {
            _settingsPresenter?.Dispose();
            _settingsPresenter = null;
            var settings = Services.Get<SettingsService>();
            settings.Commit();
            await _stack.PopAsync();
            if (settings.Current.language != _languageAtOpen)
            {
                // Labels are translated when built: rebuild Home in the new language (Title → Title is allowed).
                Services.Get<GameFlow>().GoToAsync(AppState.Title).Forget();
            }
        }

        private void OnDestroy()
        {
            foreach (var target in _tweened)
            {
                Tween.StopAll(onTarget: target);
            }

            _settingsPresenter?.Dispose();
        }
    }
}
