using System;
using NightCourier.Art;
using NightCourier.Core;
using Template.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightCourier.UI
{
    /// <summary>
    /// What the shared UI kit doesn't do: the 1080-wide column every screen is laid out in, navy panels and buttons,
    /// text with a drop shadow, and item plates. Offsets are canvas units from an anchor of the parent to the
    /// element's centre, y up.
    /// </summary>
    public static class GameUi
    {
        public static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);
        public static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 BottomLeft = new Vector2(0f, 0f);
        public static readonly Vector2 BottomRight = new Vector2(1f, 0f);

        private static Material _underlay;
        private static TMP_FontAsset _underlayFont;

        /// <summary>A safe area under <paramref name="parent"/> with the column in it: 1080 wide, full height, centred.</summary>
        public static RectTransform Column(Transform parent)
        {
            var column = UiFactory.CreateRect("Column", UiFactory.CreateSafeArea(parent));
            column.anchorMin = new Vector2(0.5f, 0f);
            column.anchorMax = new Vector2(0.5f, 1f);
            column.sizeDelta = new Vector2(1080f, 0f);
            return column;
        }

        public static RectTransform Group(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var rect = UiFactory.CreateRect(name, parent);
            rect.sizeDelta = size;
            UiFactory.Place(rect, anchor, offset);
            return rect;
        }

        /// <summary>A full-parent group, to move or fade a set of elements laid out in column coordinates.</summary>
        public static RectTransform Layer(Transform parent, string name)
        {
            var rect = UiFactory.CreateRect(name, parent);
            UiFactory.Stretch(rect);
            return rect;
        }

        /// <summary>A popup's root: a dim over the whole canvas that blocks taps to what's behind.</summary>
        public static RectTransform Popup(Transform canvas, string name, float dim)
        {
            var root = Layer(canvas, name);
            var color = Palette.Shade;
            // The design's alphas were chosen with sRGB blending; a linear project needs more of them for the same dim.
            color.a = QualitySettings.activeColorSpace == ColorSpace.Linear ? 1f - Mathf.Pow(1f - dim, 2.2f) : dim;
            UiFactory.CreateOverlay(root).color = color;
            return root;
        }

        /// <summary>A sprite from Resources/Art at a size; nine-sliced when it has a border.</summary>
        public static Image Sprite(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size) =>
            UiFactory.Place(UiFactory.CreateSkin(parent, GameArt.Get(name), Vector2.zero, size), anchor, offset);

        public static Image Tiled(Transform parent, string name, Vector2 anchor, Vector2 offset, Vector2 size, float pixelsPerUnitMultiplier = 1f)
        {
            var image = Sprite(parent, name, anchor, offset, size);
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = pixelsPerUnitMultiplier;
            return image;
        }

        /// <summary>A flat rectangle of one colour.</summary>
        public static Image Solid(Transform parent, Color color, Vector2 anchor, Vector2 offset, Vector2 size) =>
            UiFactory.Place(UiFactory.CreateImage(parent, null, Vector2.zero, size, color), anchor, offset);

        /// <summary>A label; with <paramref name="min"/> above 0 it stays on one line and shrinks to fit.</summary>
        public static TextMeshProUGUI Text(Transform parent, string text, int fontSize, Vector2 anchor, Vector2 offset, Vector2 size,
            Color color, float min = 0f, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
        {
            if (min > 0f)
            {
                size.y = Mathf.Max(size.y, fontSize * 1.42f); // one line of this font is that high, else it shrinks for nothing
            }

            var label = UiFactory.Place(UiFactory.CreateText(parent, text, fontSize, Vector2.zero, size, alignment), anchor, offset);
            label.color = color;
            if (min > 0f)
            {
                UiFactory.Fit(label, min);
            }

            return label;
        }

        /// <summary>The drop shadow for text that sits on art or glass (not on paper or gold).</summary>
        public static T Shadowed<T>(T label) where T : TMP_Text
        {
            var theme = UiTheme.Current;
            if (theme.displayShadow != null)
            {
                label.fontSharedMaterial = theme.displayShadow;
                return label;
            }

            // No font asset in the theme yet (only Unity can build one): make the shadow material for the runtime font.
            if (_underlay == null || _underlayFont != label.font)
            {
                _underlayFont = label.font;
                _underlay = new Material(label.font.material) { name = "Underlay" };
                _underlay.EnableKeyword("UNDERLAY_ON");
                _underlay.SetColor("_UnderlayColor", Palette.Underlay);
                _underlay.SetFloat("_UnderlayOffsetY", -0.5f);
            }

            label.fontSharedMaterial = _underlay;
            return label;
        }

        /// <summary>The street behind Home and its popups: centred, never stretched, larger on screens past 20:9 or 3:4.</summary>
        public static Image Background(Transform parent)
        {
            var screen = PortraitFrame.Column.size;
            float tall = 0.45f * screen.y / screen.x;
            float wide = screen.x / Mathf.Min(screen.y, Screen.safeArea.height) / 0.75f;
            return Sprite(parent, "bg_home_street", Middle, Vector2.zero, new Vector2(1440f, 2400f) * Mathf.Max(1f, tall, wide));
        }

        /// <summary>A popup's title on its plate with the hazard stripe under it, <paramref name="y"/> from the top.</summary>
        public static void Header(Transform column, string title, float y)
        {
            Sprite(column, "ui_panel", Top, new Vector2(0f, y), new Vector2(700f, 132f));
            Tiled(column, "ui_hazard_tile", Top, new Vector2(0f, y - 62f), new Vector2(580f, 16f), 1.5f);
            Shadowed(Text(column, title, 72, Top, new Vector2(0f, y + 2f), new Vector2(660f, 104f), Palette.Ink, 50f));
        }

        /// <summary>
        /// One word a line, baselines one font size apart. For names that must never break inside a word: Japanese
        /// has no spaces, so it stays on one line and shrinks.
        /// </summary>
        public static void Stack(TMP_Text label)
        {
            var face = label.font.faceInfo;
            label.lineSpacing = (1f - face.lineHeight / face.pointSize) * 100f;
            label.text = label.text.Replace(' ', '\n');
        }

        /// <summary>A rectangle of a map's ground tile.</summary>
        public static RawImage MapCrop(Transform parent, string map, Rect uv, Vector2 anchor, Vector2 offset, Vector2 size)
        {
            var image = Group(parent, "Map", anchor, offset, size).gameObject.AddComponent<RawImage>();
            image.texture = GameArt.Get(map).texture;
            image.uvRect = uv;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>
        /// A button that is only a sprite: the caller lays out its content and draws its locked and disabled looks,
        /// so the template's fade is off.
        /// </summary>
        public static Button Face(Transform parent, string name, string sprite, Vector2 anchor, Vector2 offset, Vector2 size,
            Action onClick)
        {
            var button = UiFactory.CreateButton(parent, "", Vector2.zero, size, onClick, ButtonStyle.Secondary);
            UiFactory.Place(button, anchor, offset);
            button.name = name;
            button.transition = Selectable.Transition.None;
            button.GetComponentInChildren<TextMeshProUGUI>().gameObject.SetActive(false);
            Reskin((Image)button.targetGraphic, sprite);
            return button;
        }

        public static void Reskin(Image image, string sprite)
        {
            image.sprite = GameArt.Get(sprite);
            image.type = image.sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        }

        /// <summary>A square navy button with its glyph over its label, named "Button {label}".</summary>
        public static Button TileButton(Transform parent, string label, string glyph, Vector2 anchor, Vector2 offset, Vector2 size,
            Action onClick)
        {
            var button = UiFactory.CreateButton(parent, label, Vector2.zero, size, onClick, ButtonStyle.Secondary);
            UiFactory.Place(button, anchor, offset);
            Reskin((Image)button.targetGraphic, "ui_btn_secondary");
            Sprite(button.transform, glyph, Middle, new Vector2(0f, 34f), new Vector2(96f, 96f)).color = Palette.Bike;
            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.rectTransform.sizeDelta = new Vector2(212f, 56f);
            text.rectTransform.anchoredPosition = new Vector2(0f, -56f);
            text.fontSize = 36f;
            UiFactory.Fit(text, 28f);
            text.color = Palette.Ink;
            Shadowed(text);
            return button;
        }

        /// <summary>A navy button that shows only a glyph; its name is for the hierarchy.</summary>
        public static Button IconButton(Transform parent, string name, string glyph, Vector2 anchor, Vector2 offset, Vector2 size,
            float glyphSize, Action onClick)
        {
            var button = Face(parent, "Button " + name, "ui_btn_secondary", anchor, offset, size, onClick);
            button.transition = Selectable.Transition.ColorTint;
            Sprite(button.transform, glyph, Middle, new Vector2(0f, 8f), Vector2.one * glyphSize).color = Palette.Ink;
            return button;
        }

        /// <summary>
        /// The glowing navy or gold button, named "Button {label}", with an optional glyph before the label. The label
        /// sits above the centre because the sprite has a lower edge baked in.
        /// </summary>
        public static Button Button(Transform parent, string label, Vector2 anchor, Vector2 offset, Vector2 size, bool primary,
            Action onClick, int fontSize, int minFontSize, string glyph = null, float glyphSize = 0f, float gap = 28f)
        {
            var button = UiFactory.CreateButton(parent, label, Vector2.zero, size, onClick,
                primary ? ButtonStyle.Primary : ButtonStyle.Secondary);
            UiFactory.Place(button, anchor, offset);
            ((Image)button.targetGraphic).sprite = GameArt.Get(primary ? "ui_btn_primary" : "ui_btn_secondary");

            var text = button.GetComponentInChildren<TextMeshProUGUI>();
            text.fontSize = fontSize;
            UiFactory.Fit(text, minFontSize);
            text.color = primary ? Palette.GoldInk : Palette.Ink;
            if (!primary)
            {
                Shadowed(text);
            }

            var content = Group(button.transform, "Content", Middle, new Vector2(0f, primary ? 14f : 8f),
                new Vector2(size.x - 80f, size.y * 0.7f));
            var layout = content.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = gap;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;
            if (glyph != null)
            {
                var image = UiFactory.CreateImage(content, GameArt.Get(glyph), Vector2.zero, Vector2.one * glyphSize,
                    primary ? Palette.GoldInk : Palette.Bike);
                var element = image.gameObject.AddComponent<LayoutElement>();
                element.minWidth = element.preferredWidth = element.preferredHeight = glyphSize;
            }

            text.transform.SetParent(content, false);
            return button;
        }
    }

    /// <summary>The level on a part's plate; an evolved part gets a dark star on a cream chip instead.</summary>
    public sealed class LevelChip
    {
        private readonly Image _chip;
        private readonly Color _color;
        private readonly TextMeshProUGUI _number;
        private readonly Image _star;

        public LevelChip(Transform parent, Vector2 offset, Vector2 size, Color color)
        {
            _color = color;
            _chip = GameUi.Sprite(parent, "ui_chip", GameUi.Middle, offset, size);
            _number = GameUi.Text(_chip.transform, "", 26, GameUi.Middle, Vector2.zero, size, Palette.Ink, 26f);
            _star = GameUi.Sprite(_chip.transform, "glyph_star", GameUi.Middle, Vector2.zero, new Vector2(24f, 24f));
            _star.color = Palette.PaperInk;
        }

        public bool Shown
        {
            set => _chip.gameObject.SetActive(value);
        }

        public void Set(int level, bool evolved)
        {
            _chip.color = evolved ? Palette.Elite : _color;
            _number.text = level.ToString();
            _number.gameObject.SetActive(!evolved);
            _star.gameObject.SetActive(evolved);
            Shown = true;
        }
    }

    /// <summary>A part's icon on its plate: hexagon for weapons, circle for passives, star for evolutions.</summary>
    public sealed class ItemPlate
    {
        private const float EmptyAlpha = 0.35f;
        private const float UnseenAlpha = 0.45f;

        private readonly Image _plate;

        public ItemPlate(Transform parent, Vector2 anchor, Vector2 offset, float plateSize, float iconSize)
        {
            _plate = GameUi.Sprite(parent, "ui_slot_weapon", anchor, offset, Vector2.one * plateSize);
            Icon = UiFactory.CreateImage(_plate.transform, null, Vector2.zero, Vector2.one * iconSize, Color.white);
        }

        public Image Icon { get; }
        public Transform Root => _plate.transform;

        public bool Shown
        {
            set => _plate.gameObject.SetActive(value);
        }

        public void Set(ItemKind item, bool evolved)
        {
            _plate.sprite = GameArt.Get(evolved ? "ui_slot_evolved" : ItemText.IsWeapon(item) ? "ui_slot_weapon" : "ui_slot_passive");
            _plate.color = Color.white;
            Icon.sprite = GameArt.Get(ItemText.Icon(item, evolved));
            Icon.enabled = true;
        }

        /// <summary>A part never picked up: a faint plate with the part's silhouette.</summary>
        public void Unseen(ItemKind item)
        {
            Clear(ItemText.IsWeapon(item));
            _plate.color = new Color(1f, 1f, 1f, UnseenAlpha);
            Icon.sprite = GameArt.Get(ItemText.Icon(item).Replace("icon_", "sil_"));
            Icon.enabled = true;
        }

        public void Clear(bool weapon)
        {
            _plate.sprite = GameArt.Get(weapon ? "ui_slot_weapon" : "ui_slot_passive");
            _plate.color = new Color(1f, 1f, 1f, EmptyAlpha);
            Icon.enabled = false;
        }
    }
}
