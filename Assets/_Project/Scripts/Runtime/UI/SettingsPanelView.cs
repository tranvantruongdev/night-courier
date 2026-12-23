using System;
using Template.Core.Save;
using Template.Core.Settings;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Template.UI
{
    /// <summary>
    /// The "V" in MVP: only displays values and forwards input. All logic sits in
    /// <see cref="SettingsPresenter"/> (Core), which is unit-tested without Unity.
    /// </summary>
    public sealed class SettingsPanelView : UIScreen, ISettingsView
    {
        private Slider _music;
        private Slider _sfx;
        private Toggle _haptics;
        private Toggle _reduceMotion;
        private RectTransform _languages;

        /// <summary>The languages a game offers, as (code, name in that language). Fewer than two hides the row.</summary>
        public static (string code, string name)[] Languages = Array.Empty<(string, string)>();

        public event Action<float> MusicChanged;
        public event Action<float> SfxChanged;
        public event Action<bool> HapticsChanged;
        public event Action<bool> ReduceMotionChanged;
        public event Action<string> LanguageChanged;
        public event Action CloseRequested;

        public override bool IsModal => true;

        public static SettingsPanelView Create(Transform parent)
        {
            var theme = UiTheme.Current;
            var dim = UiFactory.CreateOverlay(parent);
            dim.name = "Settings";
            var view = dim.gameObject.AddComponent<SettingsPanelView>();
            var card = UiFactory.CreateCard(dim.rectTransform, new Vector2(0, 8), new Vector2(896, 1376));

            // Title on the left, close button on the right of the same line.
            var title = UiFactory.CreateText(card, "Settings", 92, new Vector2(-62, 570), new Vector2(620, 140),
                TextAlignmentOptions.MidlineLeft, UiFont.Display);
            title.color = theme.ink;
            UiFactory.CreateIconButton(card, theme.iconClose, new Vector2(328, 576), 128, () => view.CloseRequested?.Invoke(),
                ButtonStyle.Secondary, "x");

            view._music = UiFactory.CreateSlider(card, "Music", new Vector2(0, 400), v => view.MusicChanged?.Invoke(v), theme.iconMusicOn, 744);
            view._sfx = UiFactory.CreateSlider(card, "Sound effects", new Vector2(0, 210), v => view.SfxChanged?.Invoke(v), theme.iconSoundOn, 744);
            view._haptics = UiFactory.CreateToggle(card, "Vibration", new Vector2(0, 30), v => view.HapticsChanged?.Invoke(v), theme.iconVibration,
                744, 128);
            view._reduceMotion = UiFactory.CreateToggle(card, "Reduce motion", new Vector2(0, -98),
                v => view.ReduceMotionChanged?.Invoke(v), theme.iconMotion, 744, 128);
            foreach (float y in new[] { -34f, -162f })
            {
                UiFactory.CreateRounded(card, new Vector2(0, y), new Vector2(744, 4), theme.paperEdge, 2).name = "Divider";
            }

            bool languages = Languages.Length > 1;
            if (languages)
            {
                view._languages = UiFactory.CreateRect("Languages", card);
                view._languages.anchorMin = view._languages.anchorMax = new Vector2(0.5f, 0.5f);
                view._languages.anchoredPosition = new Vector2(0, -248);
                view._languages.sizeDelta = new Vector2(744, 124);
            }

            UiFactory.CreateButton(card, "Done", new Vector2(0, languages ? -420 : -350), new Vector2(744, 160), () => view.CloseRequested?.Invoke(),
                ButtonStyle.Primary, theme.iconCheck);

            if (!string.IsNullOrEmpty(theme.credits))
            {
                var credits = UiFactory.CreateText(card, theme.credits, 30, new Vector2(0, languages ? -574 : -532), new Vector2(800, languages ? 86 : 110));
                credits.color = theme.muted;
            }

            dim.gameObject.SetActive(false);
            return view;
        }

        public void Show(SettingsData settings)
        {
            _music.SetValueWithoutNotify(settings.musicVolume);
            _sfx.SetValueWithoutNotify(settings.sfxVolume);
            _haptics.SetIsOnWithoutNotify(settings.haptics);
            _reduceMotion.SetIsOnWithoutNotify(settings.reduceMotion);
            if (_languages == null)
            {
                return;
            }

            // One button per language; the current one stands out.
            foreach (Transform child in _languages)
            {
                Destroy(child.gameObject);
            }

            var theme = UiTheme.Current;
            const float gap = 18f;
            float width = (_languages.sizeDelta.x - gap * (Languages.Length - 1)) / Languages.Length;
            for (int i = 0; i < Languages.Length; i++)
            {
                string code = Languages[i].code;
                bool current = code == settings.language;
                var button = UiFactory.CreateButton(_languages, Languages[i].name,
                    new Vector2((i - (Languages.Length - 1) * 0.5f) * (width + gap), 0), new Vector2(width, 124),
                    () => LanguageChanged?.Invoke(code), current ? ButtonStyle.Primary : ButtonStyle.Secondary);
                if (current && theme.iconCheck != null)
                {
                    // A mark as well, so colour is not the only sign. Inset so it stays within the gap to the next button.
                    var badge = UiFactory.CreateRounded(button.transform, Vector2.zero, new Vector2(56, 56), theme.highlight, 28);
                    UiFactory.Place(badge, Vector2.one, new Vector2(-10, -10));
                    UiFactory.CreateImage(badge.transform, theme.iconCheck, Vector2.zero, new Vector2(34, 34), Color.white);
                }
            }
        }

        public override bool HandleBack()
        {
            CloseRequested?.Invoke();
            return true;
        }
    }
}
