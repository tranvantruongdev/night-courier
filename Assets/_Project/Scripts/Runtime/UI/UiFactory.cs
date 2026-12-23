using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Template.UI
{
    public enum ButtonStyle
    {
        /// <summary>The one main action on a screen: accent face, dark text.</summary>
        Primary,

        /// <summary>Other actions: paper face, dark text.</summary>
        Secondary,

        /// <summary>Over the game world: translucent dark face, light icon or text.</summary>
        Glass,

        /// <summary>A second strong action: highlight face, light text.</summary>
        Highlight,
    }

    /// <summary>
    /// Builds themed uGUI in code (TextMeshPro text, rounded shapes or skin sprites, tactile buttons), so games need
    /// no prefabs. Looks come from <see cref="UiTheme.Current"/>. Positions and sizes are reference pixels
    /// (<see cref="UiTheme.reference"/>).
    /// </summary>
    public static class UiFactory
    {
        public const float MinHitSize = 120f;
        private const int ShadowBlur = 24;

        private static UiTheme Theme => UiTheme.Current;

        /// <summary>
        /// Every label <see cref="CreateText"/> makes goes through this, so a game can translate the template's own
        /// screens (Settings) by setting it. Unknown text should come back unchanged.
        /// </summary>
        public static Func<string, string> Localize = text => text;

        public static Color Accent => Theme.accent;
        public static Color Ink => Theme.ink;
        public static Color Muted => Theme.muted;

        public static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            UnityEngine.Object.DontDestroyOnLoad(go);
        }

        public static Canvas CreateCanvas(string name, int sortingOrder = 0)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(ColumnCanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Theme.reference;
            return canvas;
        }

        public static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        public static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }

        /// <summary>
        /// Anchors a rect to a point of its parent and offsets it from there, e.g. top-centre is (0.5, 1).
        /// Use it to pin HUD items to screen edges so tall phones and tablets keep the layout.
        /// </summary>
        public static T Place<T>(T component, Vector2 anchor, Vector2 offset) where T : Component
        {
            var rect = (RectTransform)component.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.anchoredPosition = offset;
            return component;
        }

        public static RectTransform CreateSafeArea(Transform parent)
        {
            var rect = CreateRect("SafeArea", parent);
            Stretch(rect);
            rect.gameObject.AddComponent<SafeArea>();
            return rect;
        }

        /// <summary>Full-screen tint.</summary>
        public static Image CreatePanel(Transform parent, Color color)
        {
            var rect = CreateRect("Panel", parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        /// <summary>Full-screen dim in the theme's overlay colour that also blocks taps to what's behind.</summary>
        public static Image CreateOverlay(Transform parent)
        {
            var image = CreatePanel(parent, Theme.overlay);
            image.raycastTarget = true;
            if (Theme.overlayImage != null)
            {
                image.sprite = Theme.overlayImage;
                image.color = Color.white;
            }

            return image;
        }

        public static Image CreateImage(Transform parent, Sprite sprite, Vector2 anchoredPosition, Vector2 size, Color color, bool sliced = false)
        {
            var rect = CreateRect(sprite != null ? sprite.name : "Image", parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
            image.preserveAspect = !sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public static Image CreateRounded(Transform parent, Vector2 anchoredPosition, Vector2 size, Color color, int radius) =>
            CreateImage(parent, UiSprites.RoundedRect(radius), anchoredPosition, size, color, true);

        /// <summary>
        /// A skin sprite in its own colours: nine-sliced (or tiled) when it has a border, stretched to the size
        /// otherwise. <paramref name="borderScale"/> is the size of the border on screen.
        /// </summary>
        public static Image CreateSkin(Transform parent, Sprite sprite, Vector2 anchoredPosition, Vector2 size, float borderScale = 1f,
            bool tiled = false)
        {
            var image = CreateImage(parent, sprite, anchoredPosition, size, Color.white);
            image.preserveAspect = false;
            if (sprite.border != Vector4.zero)
            {
                image.type = tiled ? Image.Type.Tiled : Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1f / borderScale;
            }

            return image;
        }

        /// <summary>Soft drop shadow for a rounded shape. Create it before the shape so it draws underneath.</summary>
        public static Image AddShadow(Transform parent, Vector2 anchoredPosition, Vector2 size, int radius, float alpha = 0.28f, float drop = 10f)
        {
            var image = CreateImage(parent, UiSprites.Shadow(radius, ShadowBlur), anchoredPosition + new Vector2(0f, -drop),
                size + Vector2.one * (ShadowBlur * 2), new Color(0f, 0f, 0f, alpha), true);
            image.name = "Shadow";
            return image;
        }

        /// <summary>Card (paper, or the theme's sprite) with a soft shadow. Returns the card's root: put its content inside.</summary>
        public static RectTransform CreateCard(Transform parent, Vector2 anchoredPosition, Vector2 size)
        {
            var root = CreateRect("Card", parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = anchoredPosition;
            root.sizeDelta = size;
            if (Theme.card != null && Theme.cardShadow != null)
            {
                CreateSkin(root, Theme.cardShadow, new Vector2(0f, -Theme.cardShadowDrop),
                    size + Vector2.one * (Theme.cardShadowOutset * 2f), Theme.cardBorderScale).name = "Shadow";
            }
            else
            {
                AddShadow(root, Vector2.zero, size, Theme.cardRadius, 0.32f, 16f);
            }

            var face = Theme.card != null
                ? CreateSkin(root, Theme.card, Vector2.zero, size, Theme.cardBorderScale, Theme.cardTiled)
                : CreateRounded(root, Vector2.zero, size, Theme.paper, Theme.cardRadius);
            face.name = "Face";
            face.raycastTarget = true; // taps on the card don't fall through to the overlay behind it
            return root;
        }

        public static TextMeshProUGUI CreateText(Transform parent, string text, int fontSize, Vector2 anchoredPosition, Vector2 size,
            TextAlignmentOptions alignment = TextAlignmentOptions.Center, UiFont font = UiFont.Body)
        {
            var rect = CreateRect("Text", parent);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Theme.Font(font);
            label.text = Localize(text);
            label.fontSize = fontSize;
            label.alignment = alignment;
            label.color = Theme.textOnDark;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Overflow;
            return label;
        }

        /// <summary>Keeps a label on one line, shrinking it from its current size down to <paramref name="min"/> to fit its rect.</summary>
        public static T Fit<T>(T label, float min) where T : TMP_Text
        {
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSizeMax = label.fontSize;
            label.fontSizeMin = Mathf.Min(min, label.fontSize);
            label.enableAutoSizing = true;
            return label;
        }

        /// <summary>Wraps digits so they don't jitter as a counter changes.</summary>
        public static string Tabular(string digits) => $"<mspace=0.58em>{digits}</mspace>";

        public static Button CreateButton(Transform parent, string label, Vector2 anchoredPosition, Vector2 size, Action onClick,
            ButtonStyle style = ButtonStyle.Primary, Sprite icon = null)
        {
            var root = CreateRect("Button " + label, parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = anchoredPosition;
            root.sizeDelta = new Vector2(size.x, Mathf.Max(size.y, MinHitSize));
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear; // the whole root is the tap target; the visuals sit inside it

            int radius = Mathf.Min(Theme.buttonRadius, Mathf.RoundToInt(size.y * 0.5f));
            var skin = style == ButtonStyle.Primary ? Theme.buttonPrimary
                : style == ButtonStyle.Secondary ? Theme.buttonSecondary
                : style == ButtonStyle.Highlight ? Theme.buttonHighlight
                : null;
            var face = CreateButtonFace(root, skin, style, size, radius, 8f);
            AddContent(root, label, icon, size, skin != null ? Theme.contentLift : 0f, StyleColors(style).text);

            var button = Finish(root, face, onClick);
            if (skin != null && Theme.buttonDisabled != null)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = new SpriteState { disabledSprite = Theme.buttonDisabled };
            }

            return button;
        }

        /// <summary>Round icon button; the tap target is at least <see cref="MinHitSize"/> even when the circle is smaller.</summary>
        public static Button CreateIconButton(Transform parent, Sprite icon, Vector2 anchoredPosition, float diameter, Action onClick,
            ButtonStyle style = ButtonStyle.Secondary, string fallbackLabel = "")
        {
            var root = CreateRect("IconButton " + (icon != null ? icon.name : fallbackLabel), parent);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = anchoredPosition;
            float hitSize = Mathf.Max(diameter, MinHitSize);
            root.sizeDelta = new Vector2(hitSize, hitSize);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;

            var size = new Vector2(diameter, diameter);
            int radius = Mathf.RoundToInt(diameter * 0.5f);
            var skin = style == ButtonStyle.Primary ? Theme.roundPrimary
                : style == ButtonStyle.Secondary ? Theme.roundSecondary
                : null;
            var face = CreateButtonFace(root, skin, style, size, radius, 6f);
            var centre = new Vector2(0f, skin != null ? Theme.contentLift * 0.5f : 0f);
            var color = StyleColors(style).text;
            if (icon != null)
            {
                CreateImage(root, icon, centre, size * 0.5f, color).name = "Icon";
            }
            else
            {
                int fontSize = Mathf.RoundToInt(diameter * 0.4f);
                Fit(CreateText(root, fallbackLabel, fontSize, centre, size), MinLabelSize(fontSize)).color = color;
            }

            return Finish(root, face, onClick);
        }

        public static Slider CreateSlider(Transform parent, string label, Vector2 anchoredPosition, Action<float> onChanged,
            Sprite icon = null, float width = 760f)
        {
            var row = CreateRect("Slider " + label, parent);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = anchoredPosition;
            row.sizeDelta = new Vector2(width, 150f);
            AddRowLabel(row, label, icon, width - 80f, 38f);

            var root = CreateRect("Slider", row);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(0f, -32f);
            root.sizeDelta = new Vector2(width, 72f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear; // a tap anywhere on the track grabs the slider, not only the knob

            const float trackHeight = 24f;
            const float knob = 64f;
            SkinOrRounded(root, Theme.sliderTrack, Vector2.zero, new Vector2(width, trackHeight), Theme.paperEdge, 12).name = "Track";

            var fillArea = CreateRect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, trackHeight);
            var fill = SkinOrRounded(fillArea, Theme.sliderFill, Vector2.zero, Vector2.zero, Theme.accent, 12);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;

            var slideArea = CreateRect("Handle Slide Area", root);
            Stretch(slideArea);
            slideArea.offsetMin = new Vector2(knob * 0.5f, 0f);
            slideArea.offsetMax = new Vector2(-knob * 0.5f, 0f);
            var handle = CreateRect("Handle", slideArea);
            handle.sizeDelta = new Vector2(knob, 0f);
            if (Theme.sliderKnob == null)
            {
                AddShadow(handle, Vector2.zero, new Vector2(knob, knob), Mathf.RoundToInt(knob * 0.5f), 0.3f, 4f);
            }

            var knobFace = SkinOrRounded(handle, Theme.sliderKnob, Vector2.zero, new Vector2(knob, knob), Color.white,
                Mathf.RoundToInt(knob * 0.5f));

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle;
            slider.targetGraphic = knobFace;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return slider;
        }

        /// <summary>On/off switch row: label on the left, sliding switch on the right. The whole row is the tap target.</summary>
        public static Toggle CreateToggle(Transform parent, string label, Vector2 anchoredPosition, Action<bool> onChanged,
            Sprite icon = null, float width = 760f, float height = MinHitSize)
        {
            var row = CreateRect("Toggle " + label, parent);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = anchoredPosition;
            row.sizeDelta = new Vector2(width, height);
            var hit = row.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            AddRowLabel(row, label, icon, width - 220f, 0f);

            var trackSize = new Vector2(124f, 68f);
            bool skinned = Theme.switchOn != null && Theme.switchOff != null;
            var track = SkinOrRounded(row, skinned ? Theme.switchOff : null,
                new Vector2(width * 0.5f - trackSize.x * 0.5f, 0f), trackSize, Theme.paperEdge, 34);
            track.name = "Track";
            var knob = CreateRect("Knob", track.rectTransform);
            knob.sizeDelta = new Vector2(56f, 56f);
            if (Theme.switchKnob == null)
            {
                AddShadow(knob, Vector2.zero, knob.sizeDelta, 28, 0.25f, 3f);
            }

            SkinOrRounded(knob, Theme.switchKnob, Vector2.zero, knob.sizeDelta, Color.white, 28);

            var toggle = row.gameObject.AddComponent<Toggle>();
            toggle.transition = Selectable.Transition.None;
            toggle.targetGraphic = hit;
            var visual = row.gameObject.AddComponent<SwitchVisual>();
            visual.Track = track;
            visual.Knob = knob;
            visual.Travel = trackSize.x - trackSize.y;
            visual.OffColor = Theme.paperEdge;
            visual.OnColor = Theme.accent;
            if (skinned)
            {
                visual.OffSprite = Theme.switchOff;
                visual.OnSprite = Theme.switchOn;
            }

            toggle.onValueChanged.AddListener(v =>
            {
                UiFeedback.RaisePressed();
                onChanged?.Invoke(v);
            });
            return toggle;
        }

        private static (Color face, Color edge, Color text) StyleColors(ButtonStyle style)
        {
            switch (style)
            {
                case ButtonStyle.Secondary:
                    // Lighter than the paper so it still reads as a button when it sits on a paper card.
                    return (Color.Lerp(Theme.paper, Color.white, 0.7f), Theme.paperEdge,
                        Theme.secondaryInk.a > 0f ? Theme.secondaryInk : Theme.ink);
                case ButtonStyle.Glass:
                    return (new Color(0f, 0f, 0f, 0.32f), Color.clear, Theme.textOnDark);
                case ButtonStyle.Highlight:
                    return (Theme.highlight, Color.Lerp(Theme.highlight, Color.black, 0.2f), Theme.textOnDark);
                default:
                    return (Theme.accent, Theme.accentEdge, Theme.primaryInk.a > 0f ? Theme.primaryInk : Theme.ink);
            }
        }

        private static Image SkinOrRounded(Transform parent, Sprite skin, Vector2 anchoredPosition, Vector2 size, Color color, int radius) =>
            skin != null
                ? CreateSkin(parent, skin, anchoredPosition, size)
                : CreateRounded(parent, anchoredPosition, size, color, radius);

        /// <summary>The button's "Face": the skin sprite, or else a drawn shape over a darker lip that gives it depth.</summary>
        private static Image CreateButtonFace(RectTransform root, Sprite skin, ButtonStyle style, Vector2 size, int radius, float lip)
        {
            Image face;
            if (skin != null)
            {
                face = CreateSkin(root, skin, Vector2.zero, size, Theme.buttonBorderScale);
            }
            else
            {
                var colors = StyleColors(style);
                if (style != ButtonStyle.Glass)
                {
                    CreateRounded(root, new Vector2(0f, -lip), size, colors.edge, radius).name = "Lip";
                }

                face = CreateRounded(root, Vector2.zero, size, colors.face, radius);
            }

            face.name = "Face";
            return face;
        }

        private static float MinLabelSize(int fontSize) => Mathf.Max(30f, fontSize * 0.6f);

        /// <summary>Icon and label centred as one group inside a button.</summary>
        private static void AddContent(RectTransform root, string label, Sprite icon, Vector2 size, float lift, Color color)
        {
            int fontSize = Mathf.RoundToInt(size.y * 0.38f);
            bool hasLabel = !string.IsNullOrEmpty(label);
            float iconSize = size.y * 0.46f;
            var centre = new Vector2(0f, lift);
            if (icon != null && !hasLabel)
            {
                CreateImage(root, icon, centre, new Vector2(iconSize, iconSize), color).name = "Icon";
                return;
            }

            size.x -= size.y * 0.2f; // keeps a long label off the rounded ends
            if (icon == null)
            {
                Fit(CreateText(root, label, fontSize, centre, size), MinLabelSize(fontSize)).color = color;
                return;
            }

            // Icon and label centred as a group by a layout group, which sizes the label once the button is active.
            // (Measuring the text here returns 0 when a popup builds its buttons while still hidden.)
            var row = CreateRect("Content", root);
            row.anchorMin = row.anchorMax = new Vector2(0.5f, 0.5f);
            row.anchoredPosition = centre;
            row.sizeDelta = size;
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 20f;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            var image = CreateImage(row, icon, Vector2.zero, new Vector2(iconSize, iconSize), color);
            image.name = "Icon";
            var iconLayout = image.gameObject.AddComponent<LayoutElement>();
            // The minimum keeps a long label from squeezing the icon; the label shrinks instead.
            iconLayout.minWidth = iconLayout.preferredWidth = iconLayout.preferredHeight = iconSize;
            Fit(CreateText(row, label, fontSize, Vector2.zero, size), MinLabelSize(fontSize)).color = color;
        }

        /// <summary>Left-aligned row label in ink, with an optional icon before it.</summary>
        private static void AddRowLabel(RectTransform row, string label, Sprite icon, float labelWidth, float y)
        {
            float left = -row.sizeDelta.x * 0.5f;
            if (icon != null)
            {
                CreateImage(row, icon, new Vector2(left + 26f, y), new Vector2(52f, 52f), Theme.ink).name = "Icon";
                left += 72f;
            }

            var text = CreateText(row, label, 46, new Vector2(left + labelWidth * 0.5f, y), new Vector2(labelWidth, 70f),
                TextAlignmentOptions.MidlineLeft);
            text.color = Theme.ink;
        }

        private static Button Finish(RectTransform root, Image face, Action onClick)
        {
            var button = root.gameObject.AddComponent<Button>();
            button.targetGraphic = face;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.08f;
            button.colors = colors;
            button.gameObject.AddComponent<PressableButton>();
            button.onClick.AddListener(() => onClick?.Invoke());
            return button;
        }
    }
}
