using System;
using System.IO;
using System.Linq;
using System.Text;
using Template.EditorTools.Setup;
using Template.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace NightCourier.EditorTools
{
    /// <summary>
    /// Builds Night Courier's UI assets from the files in the repo: a static TextMeshPro atlas of M PLUS Rounded 1c,
    /// its shadow preset, and the <see cref="UiTheme"/> at Resources/UiTheme, skinned with the sprites in
    /// Resources/Art. Safe to re-run: existing assets are kept unless rebuilt, or a new character needs a new atlas.
    /// Batch: Unity -batchmode -projectPath . -executeMethod NightCourier.EditorTools.NightCourierUiAssets.BuildBatch
    /// </summary>
    public static class NightCourierUiAssets
    {
        private const string FontsFolder = "Assets/_Game/Fonts";
        private const string ResourcesFolder = "Assets/_Game/Resources";
        private const string ThemePath = ResourcesFolder + "/UiTheme.asset";
        private const string FontName = "MPLUSRounded1c-Bold";

        [MenuItem("Night Courier/Build UI Assets")]
        public static void Build() => Run(false);

        [MenuItem("Night Courier/Rebuild UI Assets (fonts and theme)")]
        public static void Rebuild() => Run(true);

        public static void BuildBatch()
        {
            bool ok = false;
            try
            {
                ok = Run(false);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }

            EditorApplication.Exit(ok ? 0 : 1);
        }

        private static bool Run(bool force)
        {
            TextSetup.EnsureEssentials();
            if (!TextSetup.HasEssentials || Shader.Find("TextMeshPro/Distance Field") == null)
            {
                Debug.LogError("[NightCourier] TextMeshPro Essential Resources are not ready yet. Run this again.");
                return false;
            }

            var font = FontAsset(CharacterSet(), force);
            if (font == null)
            {
                return false;
            }

            BuildTheme(font, Shadow(font, force));
            AssetDatabase.SaveAssets();
            Debug.Log("[NightCourier] UI assets built: font, preset, theme.");
            return true;
        }

        /// <summary>Printable ASCII, every precomposed Vietnamese letter, the symbols the UI uses and all of strings.csv.</summary>
        private static string CharacterSet()
        {
            var sb = new StringBuilder();
            for (int c = 0x20; c <= 0x7E; c++)
            {
                sb.Append((char)c);
            }

            int[] latin =
            {
                0xC0, 0xC1, 0xC2, 0xC3, 0xC8, 0xC9, 0xCA, 0xCC, 0xCD, 0xD2, 0xD3, 0xD4, 0xD5, 0xD9, 0xDA, 0xDD,
                0xE0, 0xE1, 0xE2, 0xE3, 0xE8, 0xE9, 0xEA, 0xEC, 0xED, 0xF2, 0xF3, 0xF4, 0xF5, 0xF9, 0xFA, 0xFD,
                0x102, 0x103, 0x110, 0x111, 0x128, 0x129, 0x168, 0x169, 0x1A0, 0x1A1, 0x1AF, 0x1B0,
            };
            int[] symbols = { 0xA9, 0xB7, 0xD7, 0x2013, 0x2014, 0x2018, 0x2019, 0x201C, 0x201D, 0x2022, 0x2026, 0x2192, 0xFF1A };
            foreach (int c in latin.Concat(symbols))
            {
                sb.Append((char)c);
            }

            for (int c = 0x1EA0; c <= 0x1EF9; c++)
            {
                sb.Append((char)c);
            }

            sb.Append(File.ReadAllText(ResourcesFolder + "/strings.csv"));
            sb.Append("日本語"); // Settings shows each language in its own script
            return new string(sb.ToString().Where(c => !char.IsControl(c)).Distinct().OrderBy(c => c).ToArray());
        }

        private static TMP_FontAsset FontAsset(string characters, bool force)
        {
            string path = $"{FontsFolder}/{FontName} SDF.asset";
            var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (existing != null && !force && existing.HasCharacters(characters, out System.Collections.Generic.List<char> _))
            {
                return existing;
            }

            var source = AssetDatabase.LoadAssetAtPath<Font>($"{FontsFolder}/{FontName}.ttf");
            if (source == null)
            {
                Debug.LogError($"[NightCourier] Missing {FontsFolder}/{FontName}.ttf");
                return null;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            var asset = TMP_FontAsset.CreateFontAsset(source, 64, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, false);
            asset.name = FontName + " SDF";
            if (!asset.TryAddCharacters(characters, out string missing))
            {
                Debug.LogWarning($"[NightCourier] {asset.name}: {missing.Length} characters not added (not in the font, or the atlas is full): {missing}");
            }

            asset.atlasPopulationMode = AtlasPopulationMode.Static; // shipped text never needs glyphs added at runtime
            AssetDatabase.CreateAsset(asset, path);
            var atlas = asset.atlasTexture;
            atlas.name = asset.name + " Atlas";
            AssetDatabase.AddObjectToAsset(atlas, asset);
            var material = asset.material;
            material.name = asset.name + " Material";
            AssetDatabase.AddObjectToAsset(material, asset);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            return asset;
        }

        /// <summary>The drop shadow of text on art and glass; a preset, so the build keeps the underlay shader variant.</summary>
        private static Material Shadow(TMP_FontAsset font, bool force)
        {
            string path = $"{FontsFolder}/{FontName} SDF Shadow.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null && !force && existing.mainTexture == font.atlasTexture)
            {
                return existing;
            }

            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            var material = new Material(font.material) { name = FontName + " SDF Shadow" };
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", Hex(0x03050F, 0.85f));
            material.SetFloat("_UnderlayOffsetY", -0.5f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Sprite Art(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ResourcesFolder}/Art/{name}.png");
            if (sprite == null)
            {
                Debug.LogWarning($"[NightCourier] Sprite not found: {name}");
            }

            return sprite;
        }

        /// <summary>"Neon Ward": navy glass over the night, cream paper receipts, gold actions.</summary>
        private static void BuildTheme(TMP_FontAsset font, Material shadow)
        {
            var theme = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            bool created = theme == null;
            if (created)
            {
                theme = ScriptableObject.CreateInstance<UiTheme>();
            }

            theme.display = font;
            theme.body = font;
            theme.displayShadow = shadow;

            theme.paper = Hex(0xF2EBDC);
            theme.paperEdge = Hex(0xB9AE95);
            theme.ink = Hex(0x14182B);
            theme.muted = Hex(0x4A4E66);
            theme.credits = "M PLUS Rounded 1c (SIL OFL 1.1)\ngithub.com/tranvantruongdev/night-courier: THIRD_PARTY_NOTICES.txt";
            theme.accent = Hex(0xFFD23E);
            theme.accentEdge = Hex(0xA8740A);
            theme.highlight = Hex(0x14182B);
            // 0.86 as designed with sRGB blending; a linear project needs more for the same dim (as in GameUi.Popup).
            theme.overlay = Hex(0x060918, PlayerSettings.colorSpace == ColorSpace.Linear ? 0.987f : 0.86f);
            theme.textOnDark = Hex(0xEAF6FF);
            theme.chipRadius = 12;
            theme.buttonRadius = 20;
            theme.cardRadius = 32;

            theme.iconPause = Art("glyph_pause");
            theme.iconPlay = Art("glyph_play");
            theme.iconHome = Art("glyph_home");
            theme.iconRetry = Art("glyph_retry");
            theme.iconSettings = Art("glyph_settings");
            theme.iconClose = Art("glyph_close");
            theme.iconSoundOn = Art("glyph_sound");
            theme.iconMusicOn = Art("glyph_music");
            theme.iconVibration = Art("glyph_vibration");
            theme.iconMotion = Art("glyph_motion");
            theme.iconStar = Art("glyph_star");
            theme.iconCheck = Art("glyph_check");

            theme.card = Art("ui_panel_paper");
            theme.cardShadow = Art("ui_shadow");
            theme.cardShadowOutset = 32f;
            theme.cardShadowDrop = 16f;
            theme.buttonPrimary = Art("ui_btn_skin_primary");
            theme.buttonSecondary = Art("ui_btn_skin_secondary");
            theme.roundSecondary = Art("ui_round_secondary");
            theme.sliderTrack = Art("ui_bar_track_paper");
            theme.sliderFill = Art("ui_bar_paper_teal");
            theme.sliderKnob = Art("ui_knob");
            theme.switchOn = Art("ui_switch_on");
            theme.switchOff = Art("ui_switch_off");
            theme.switchKnob = Art("ui_knob");
            theme.buttonBorderScale = 1f;
            theme.cardBorderScale = 1f;
            theme.contentLift = 8f;
            theme.primaryInk = Hex(0x221903);
            theme.secondaryInk = Hex(0xEAF6FF);

            if (created)
            {
                AssetDatabase.CreateAsset(theme, ThemePath);
            }
            else
            {
                EditorUtility.SetDirty(theme);
            }
        }

        private static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }
}
