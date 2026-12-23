using NightCourier.Art;
using NightCourier.Core;
using NightCourier.UI;
using Template.Core.Save;
using Template.Infra;
using Template.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightCourier
{
    /// <summary>Joystick size, opacity and handedness, with a preview of the ride's screen that follows them.</summary>
    public sealed partial class HomeController
    {
        private const float KnobSize = 112f;

        private GameObject _controls;
        private Slider _sizeSlider;
        private Slider _opacitySlider;
        private Toggle _leftHanded;
        private Image _leftHandedMark;
        private RectTransform _previewStick;
        private CanvasGroup _previewStickGroup;
        private RectTransform _previewGauge;
        private RectTransform _previewPause;
        private bool _loadingControls;

        private void BuildControls(Transform canvas)
        {
            _controls = CreatePopup(canvas, "Controls", 0.86f, out var column);
            GameUi.Header(column, "Controls", -106f);
            BuildPreview(column);
            var hint = GameUi.Shadowed(GameUi.Text(column, "Drag to steer. You can't stop — keep moving!", 34, GameUi.Top,
                new Vector2(0f, -1042f), new Vector2(936f, 100f), Palette.Muted));
            hint.fontSizeMin = 28f;
            hint.fontSizeMax = 34f;
            hint.enableAutoSizing = true;

            GameUi.Sprite(column, "ui_panel", GameUi.Bottom, new Vector2(0f, 510f), new Vector2(1008f, 596f));
            _sizeSlider = SkinSlider(UiFactory.CreateSlider(column, "Joystick size", Vector2.zero, _ => SaveControls(), width: 912f), 700f);
            _opacitySlider = SkinSlider(UiFactory.CreateSlider(column, "Joystick opacity", Vector2.zero, _ => SaveControls(), width: 912f),
                510f);
            _leftHanded = SkinToggle(UiFactory.CreateToggle(column, "Left-handed", Vector2.zero, _ => SaveControls(), width: 912f), 322f);

            var done = GameUi.Button(column, "Done", GameUi.Bottom, new Vector2(0f, 98f), new Vector2(944f, 180f), true,
                () => Close(_controls), 68, 44, "glyph_check", 64f);
            done.name = "Button Close";
        }

        private void BuildPreview(Transform column)
        {
            GameUi.Sprite(column, "ui_panel", GameUi.Top, new Vector2(0f, -586f), new Vector2(760f, 780f));
            var size = new Vector2(712f, 732f);
            GameUi.MapCrop(column, "map_market_street", new Rect(0.042f, 0.029f, 0.742f, 0.762f), GameUi.Top, new Vector2(0f, -586f), size);
            var dim = Palette.Shade;
            dim.a = 0.35f;
            GameUi.Solid(column, dim, GameUi.Top, new Vector2(0f, -586f), size);
            GameUi.Sprite(column, "bike_fixie_top", GameUi.Top, new Vector2(0f, -442f), new Vector2(204f, 132f))
                .rectTransform.localEulerAngles = new Vector3(0f, 0f, 90f);

            _previewGauge = GameUi.Group(column, "Gauge", GameUi.Top, new Vector2(-192f, -904f), new Vector2(280f, 33f));
            GameUi.Sprite(_previewGauge, "ui_gauge_track", GameUi.Middle, Vector2.zero, new Vector2(280f, 33f));
            var fill = GameUi.Sprite(_previewGauge, "ui_gauge_fill_cyan", GameUi.Middle, Vector2.zero, new Vector2(280f, 33f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillAmount = 0.6f;

            // The ride's pause button, drawn smaller: a sliced button below its border size would distort.
            _previewPause = GameUi.Group(column, "Pause preview", GameUi.Top, new Vector2(287f, -285f), new Vector2(128f, 140f));
            _previewPause.localScale = Vector3.one * 0.7f;
            GameUi.Sprite(_previewPause, "ui_btn_secondary", GameUi.Middle, Vector2.zero, new Vector2(128f, 140f));
            GameUi.Sprite(_previewPause, "glyph_pause", GameUi.Middle, new Vector2(0f, 4f), new Vector2(54f, 54f)).color = Palette.Ink;

            _previewStick = GameUi.Group(column, "Stick preview", GameUi.Top, new Vector2(104f, -716f), new Vector2(300f, 300f));
            _previewStickGroup = _previewStick.gameObject.AddComponent<CanvasGroup>();
            GameUi.Sprite(_previewStick, "joy_base", GameUi.Middle, Vector2.zero, new Vector2(300f, 300f));
            GameUi.Sprite(_previewStick, "joy_knob", GameUi.Middle, new Vector2(38f, 22f), new Vector2(120f, 120f));
        }

        // The template's widgets, moved to their places and reskinned for the navy panel.
        private static void SkinLabel(Transform row, float y)
        {
            var label = row.GetComponentInChildren<TextMeshProUGUI>();
            label.color = Palette.Ink;
            label.fontSize = 40f;
            UiFactory.Fit(label, 28f);
            label.rectTransform.anchoredPosition = new Vector2(label.rectTransform.anchoredPosition.x, y);
            GameUi.Shadowed(label);
        }

        private static Slider SkinSlider(Slider slider, float y)
        {
            var row = (RectTransform)slider.transform.parent;
            UiFactory.Place(row, GameUi.Bottom, new Vector2(0f, y));
            SkinLabel(row, 50f);

            var root = (RectTransform)slider.transform;
            root.anchoredPosition = new Vector2(0f, -36f);
            root.sizeDelta = new Vector2(912f, 120f);

            var track = (RectTransform)root.Find("Track");
            track.sizeDelta = new Vector2(912f, 48f);
            GameUi.Reskin(track.GetComponent<Image>(), "ui_bar_track");
            var fillArea = (RectTransform)slider.fillRect.parent;
            fillArea.sizeDelta = new Vector2(-8f, 40f);
            GameUi.Reskin(slider.fillRect.GetComponent<Image>(), "ui_bar_fill_cyan");

            var slideArea = (RectTransform)slider.handleRect.parent;
            slideArea.offsetMin = new Vector2(KnobSize * 0.5f, 0f);
            slideArea.offsetMax = new Vector2(-KnobSize * 0.5f, 0f);
            slider.handleRect.sizeDelta = new Vector2(KnobSize, 0f);
            var knob = (Image)slider.targetGraphic;
            knob.rectTransform.sizeDelta = new Vector2(KnobSize, KnobSize);
            GameUi.Reskin(knob, "joy_knob");
            return slider;
        }

        private Toggle SkinToggle(Toggle toggle, float y)
        {
            UiFactory.Place(toggle, GameUi.Bottom, new Vector2(0f, y));
            SkinLabel(toggle.transform, 0f);

            var visual = toggle.GetComponent<SwitchVisual>();
            visual.OffSprite = GameArt.Get("ui_bar_track");
            visual.OnSprite = GameArt.Get("ui_bar_fill_cyan");
            visual.Travel = 92f;
            var track = visual.Track.rectTransform;
            track.sizeDelta = new Vector2(184f, 92f);
            track.anchoredPosition = new Vector2(364f, 0f);
            GameUi.Reskin(visual.Track, "ui_bar_track");

            var knob = visual.Knob;
            knob.sizeDelta = new Vector2(76f, 76f);
            var face = knob.GetComponentInChildren<Image>();
            face.rectTransform.sizeDelta = knob.sizeDelta;
            GameUi.Reskin(face, "ui_tile");
            // A cross or a check in the knob, so colour is not the only sign.
            _leftHandedMark = GameUi.Sprite(knob, "glyph_close", GameUi.Middle, Vector2.zero, new Vector2(30f, 30f));
            return toggle;
        }

        // Slider 0..1 → joystick size 0.7–1.4× and opacity 30–100%.
        private void OpenControls()
        {
            var data = Services.Get<SaveService>().Data.GetGame<GarageData>();
            _loadingControls = true; // setting the controls fires their callbacks: don't save half-loaded values
            _sizeSlider.value = Mathf.InverseLerp(0.7f, 1.4f, data.joystickScale);
            _opacitySlider.value = Mathf.InverseLerp(0.3f, 1f, data.joystickOpacity);
            _leftHanded.isOn = data.leftHanded;
            _loadingControls = false;
            UpdatePreview(data);
            Open(_controls);
        }

        private void SaveControls()
        {
            if (_loadingControls)
            {
                return;
            }

            var save = Services.Get<SaveService>();
            var data = save.Data.GetGame<GarageData>();
            data.joystickScale = Mathf.Lerp(0.7f, 1.4f, _sizeSlider.value);
            data.joystickOpacity = Mathf.Lerp(0.3f, 1f, _opacitySlider.value);
            data.leftHanded = _leftHanded.isOn;
            Store(save, data);
            UpdatePreview(data);
        }

        private void UpdatePreview(GarageData data)
        {
            _previewStick.localScale = Vector3.one * data.joystickScale;
            _previewStickGroup.alpha = data.joystickOpacity;
            float side = data.leftHanded ? -1f : 1f;
            _previewGauge.anchoredPosition = new Vector2(-192f * side, _previewGauge.anchoredPosition.y);
            _previewPause.anchoredPosition = new Vector2(287f * side, _previewPause.anchoredPosition.y);
            _leftHandedMark.sprite = GameArt.Get(data.leftHanded ? "glyph_check" : "glyph_close");
            _leftHandedMark.color = data.leftHanded ? Palette.Bike : Palette.Muted;
        }
    }
}
