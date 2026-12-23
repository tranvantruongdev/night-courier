using System.Collections.Generic;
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
    /// <summary>The Codex: a tile per part ever carried ("???" until seen) and the evolutions with their recipes.</summary>
    public sealed partial class HomeController
    {
        private const int CodexColumns = 4;

        private sealed class PartTile
        {
            public Image Face;
            public ItemPlate Plate;
            public TextMeshProUGUI Name;
        }

        private sealed class Recipe
        {
            public ItemKind Weapon;
            public Image Face;
            public ItemPlate Result;
            public GameObject Unknown;
            public TextMeshProUGUI Name;
        }

        private readonly PartTile[] _parts = new PartTile[Loadout.ItemCount];
        private readonly List<Recipe> _recipes = new List<Recipe>();
        private GameObject _codex;
        private TextMeshProUGUI _partsCount;
        private TextMeshProUGUI _recipeCount;

        private void BuildCodex(Transform canvas)
        {
            _codex = CreatePopup(canvas, "Codex", 0.88f, out var column);
            GameUi.Header(column, "Codex", -106f);

            _partsCount = SectionHead(column, "Bike parts", -224f, Palette.Bike);
            for (int i = 0; i < _parts.Length; i++)
            {
                _parts[i] = BuildPart(column, new Vector2(-384f + 256f * (i % CodexColumns), -386f - 264f * (i / CodexColumns)));
            }

            _recipeCount = SectionHead(column, "Evolutions", -1092f, Palette.Elite);
            for (int i = 0; i < Loadout.ItemCount; i++)
            {
                var weapon = (ItemKind)i;
                if (Evolutions.PassiveFor(weapon) is ItemKind passive)
                {
                    _recipes.Add(BuildRecipe(column, weapon, passive, -1200f - 152f * _recipes.Count));
                }
            }

            GameUi.Button(column, "Close", GameUi.Bottom, new Vector2(0f, 98f), new Vector2(600f, 164f), true, () => Close(_codex), 56, 39);
        }

        /// <summary>A section's title on the left; returns the "seen/all" count on the right.</summary>
        private static TextMeshProUGUI SectionHead(Transform column, string title, float y, Color color)
        {
            GameUi.Shadowed(GameUi.Text(column, title, 40, GameUi.Top, new Vector2(-142f, y), new Vector2(700f, 56f), color, 28f,
                TextAlignmentOptions.Left));
            return GameUi.Text(column, "", 36, GameUi.Top, new Vector2(376f, y), new Vector2(232f, 56f), Palette.Muted, 26f,
                TextAlignmentOptions.Right);
        }

        private static PartTile BuildPart(Transform column, Vector2 offset)
        {
            var part = new PartTile { Face = GameUi.Sprite(column, "ui_tile", GameUi.Top, offset, new Vector2(240f, 252f)) };
            var root = part.Face.transform;
            part.Plate = new ItemPlate(root, GameUi.Middle, new Vector2(0f, 38f), 152f, 120f);
            part.Name = GameUi.Shadowed(GameUi.Text(root, "", 30, GameUi.Middle, new Vector2(0f, -80f), new Vector2(220f, 68f),
                Palette.Ink, 26f));
            return part;
        }

        private static Recipe BuildRecipe(Transform column, ItemKind weapon, ItemKind passive, float y)
        {
            var recipe = new Recipe { Weapon = weapon, Face = GameUi.Sprite(column, "ui_tile", GameUi.Top, new Vector2(0f, y), new Vector2(1008f, 144f)) };
            var root = recipe.Face.transform;
            new ItemPlate(root, GameUi.Middle, new Vector2(-434f, 0f), 100f, 80f).Set(weapon, false);
            GameUi.Text(root, "", 30, GameUi.Middle, new Vector2(-332f, 0f), new Vector2(92f, 60f), Palette.Muted, 26f,
                TextAlignmentOptions.Left).text = $"{UiFactory.Localize("Lv")} {Loadout.MaxLevel}";
            GameUi.Text(root, "+", 48, GameUi.Middle, new Vector2(-266f, 2f), new Vector2(40f, 68f), Palette.Muted, 33f);
            new ItemPlate(root, GameUi.Middle, new Vector2(-190f, 0f), 100f, 80f).Set(passive, false);
            GameUi.Text(root, "→", 48, GameUi.Middle, new Vector2(-96f, 2f), new Vector2(60f, 68f), Palette.Elite, 33f);

            recipe.Result = new ItemPlate(root, GameUi.Middle, new Vector2(6f, 0f), 124f, 92f);
            var unknown = GameUi.Text(root, "?", 48, GameUi.Middle, new Vector2(6f, 0f), new Vector2(124f, 64f), Palette.Ink, 33f);
            recipe.Unknown = unknown.gameObject;
            recipe.Name = GameUi.Shadowed(GameUi.Text(root, "", 38, GameUi.Middle, new Vector2(292f, 36f), new Vector2(404f, 60f),
                Palette.Elite, 28f, TextAlignmentOptions.Left));
            var line = GameUi.Text(root, "", 28, GameUi.Middle, new Vector2(292f, -31f), new Vector2(404f, 70f), Palette.Muted,
                alignment: TextAlignmentOptions.Left);
            line.text = $"<nobr>{UiFactory.Localize(ItemText.Name(weapon))}</nobr> + <nobr>{UiFactory.Localize(ItemText.Name(passive))}</nobr>";
            line.fontSizeMin = 26f;
            line.fontSizeMax = 28f;
            line.enableAutoSizing = true;
            line.lineSpacing = -30f;
            return recipe;
        }

        private void OpenCodex()
        {
            var data = Services.Get<SaveService>().Data.GetGame<GarageData>();
            int seen = 0;
            for (int i = 0; i < _parts.Length; i++)
            {
                var item = (ItemKind)i;
                var part = _parts[i];
                bool known = data.Seen(item);
                seen += known ? 1 : 0;
                GameUi.Reskin(part.Face, known ? "ui_tile" : "ui_tile_dim");
                if (known)
                {
                    part.Plate.Set(item, false);
                }
                else
                {
                    part.Plate.Unseen(item);
                }

                part.Name.fontSizeMax = known ? 30f : 40f; // "???" stands in for a name
                part.Name.text = known ? UiFactory.Localize(ItemText.Name(item)) : "???";
                part.Name.color = known ? Palette.Ink : Palette.Muted;
            }

            _partsCount.text = $"{seen}/{_parts.Length}";

            seen = 0;
            foreach (var recipe in _recipes)
            {
                bool known = data.SeenEvolution(recipe.Weapon);
                seen += known ? 1 : 0;
                GameUi.Reskin(recipe.Face, known ? "ui_tile" : "ui_tile_dim");
                recipe.Result.Set(recipe.Weapon, true);
                if (!known)
                {
                    // The star frame alone, tinted steel.
                    var frame = Palette.Steel;
                    frame.a = 0.45f;
                    recipe.Result.Root.GetComponent<Image>().color = frame;
                    recipe.Result.Icon.enabled = false;
                }

                recipe.Unknown.SetActive(!known);
                recipe.Name.text = known ? UiFactory.Localize(ItemText.EvolvedName(recipe.Weapon)) : "???";
                recipe.Name.color = known ? Palette.Elite : Palette.Muted;
            }

            _recipeCount.text = $"{seen}/{_recipes.Count}";
            Open(_codex);
            PopParts();
        }

        /// <summary>The tiles pop in a row at a time.</summary>
        private void PopParts()
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                var tile = _parts[i].Face.transform;
                Tween.StopAll(onTarget: tile);
                tile.localScale = Vector3.one;
                if (!JuiceFx.ReduceMotion)
                {
                    _tweened.Add(tile);
                    tile.localScale = Vector3.one * 0.8f; // small until its row's turn
                    Tween.Scale(tile, 0.8f, 1f, 0.16f, Ease.OutBack, startDelay: 0.03f * (i / CodexColumns), useUnscaledTime: true);
                }
            }
        }
    }
}
