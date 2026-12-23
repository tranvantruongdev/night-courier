using System;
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
    /// <summary>The level-up panel: what you carry, then up to three cards and the reroll.</summary>
    public sealed partial class RideHud
    {
        private const float CardPitch = 288f;
        private const float InputDelay = 0.25f;

        private sealed class Card
        {
            public Button Button;
            public Image Icon;
            public TextMeshProUGUI Title;
            public Image TagChip;
            public TextMeshProUGUI Tag;
            public TextMeshProUGUI Type;
            public TextMeshProUGUI Line;
            public readonly Image[] Pips = new Image[Loadout.MaxLevel];
            public GameObject Recipe;
            public ItemPlate RecipeWeapon;
            public ItemPlate RecipePassive;
            public TextMeshProUGUI RecipeName;
            public ItemKind Item;
        }

        private readonly Card[] _cards = new Card[LevelUpRoller.Cards];
        private readonly TextMeshProUGUI[] _cardLines = new TextMeshProUGUI[LevelUpRoller.Cards];
        private readonly ItemPlate[] _carry = new ItemPlate[SlotsPerKind * 2];
        private readonly LevelChip[] _carryChips = new LevelChip[SlotsPerKind * 2];
        private GameObject _levelUp;
        private GameObject _cardTip;
        private CanvasGroup _levelFade;
        private CanvasGroup _cardsInput;
        private TextMeshProUGUI _newLevel;
        private Button _reroll;
        private TextMeshProUGUI _rerolls;
        private Image _flight;
        private Action<int> _pick;

        private void BuildLevelUp(Transform canvas)
        {
            var root = GameUi.Popup(canvas, "Level up!", 0.82f);
            _levelUp = root.gameObject;
            _levelFade = _levelUp.AddComponent<CanvasGroup>();
            var column = GameUi.Column(root);

            GameUi.Sprite(column, "fx_glow", GameUi.Middle, new Vector2(0f, 530f), new Vector2(900f, 520f)).color =
                new Color(Palette.Bike.r, Palette.Bike.g, Palette.Bike.b, 0.2f);
            GameUi.Sprite(column, "ui_panel", GameUi.Middle, new Vector2(0f, 594f), new Vector2(700f, 132f));
            GameUi.Shadowed(GameUi.Text(column, "Level up!", 84, GameUi.Middle, new Vector2(0f, 596f), new Vector2(660f, 104f),
                Palette.Ink, 58f));
            GameUi.Sprite(column, "ui_chip", GameUi.Middle, new Vector2(0f, 473f), new Vector2(240f, 66f)).color = Palette.Parcel;
            _newLevel = GameUi.Text(column, "", 40, GameUi.Middle, new Vector2(0f, 473f), new Vector2(220f, 62f), Palette.PaperInk, 28f);

            GameUi.Sprite(column, "ui_panel", GameUi.Middle, new Vector2(0f, 328f), new Vector2(1008f, 144f));
            for (int i = 0; i < _carry.Length; i++)
            {
                float x = -444f + 80f * i + (i < SlotsPerKind ? 0f : 12f);
                _carry[i] = new ItemPlate(column, GameUi.Middle, new Vector2(x, 330f), 76f, 58f);
                _carryChips[i] = new LevelChip(column, new Vector2(x + 21f, 296f), new Vector2(38f, 36f),
                    i < SlotsPerKind ? Palette.WeaponChip : Palette.PassiveChip);
            }

            var cards = GameUi.Layer(column, "Cards");
            _cardsInput = cards.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < LevelUpRoller.Cards; i++)
            {
                _cards[i] = BuildCard(cards, i);
                _cardLines[i] = _cards[i].Line;
            }

            _reroll = GameUi.Button(cards, "Reroll", GameUi.Bottom, new Vector2(0f, 206f), new Vector2(480f, 156f), false,
                () => RerollPressed?.Invoke(), 48, 31, "glyph_reroll", 60f, 20f);
            var content = (RectTransform)_reroll.transform.Find("Content");
            content.sizeDelta = new Vector2(356f, 100f);
            content.anchoredPosition = new Vector2(-42f, 2f);
            var count = GameUi.Sprite(_reroll.transform, "ui_chip", GameUi.Middle, new Vector2(186f, 4f), new Vector2(72f, 60f));
            count.color = Palette.Bike;
            _rerolls = GameUi.Text(count.transform, "", 36, GameUi.Middle, Vector2.zero, new Vector2(72f, 60f), Palette.PaperInk, 26f);

            // In the panel, under the cards: the radio strip is out of sight while they are up.
            var tip = GameUi.Shadowed(GameUi.Text(column, "Tip: pick a card to upgrade your bike. Parts you own come up more often.", 28,
                GameUi.Bottom, new Vector2(0f, 64f), new Vector2(1008f, 96f), Palette.Ink));
            _cardTip = tip.gameObject;
            _cardTip.SetActive(false);
            _levelUp.SetActive(false);
        }

        private Card BuildCard(Transform parent, int index)
        {
            var card = new Card();
            card.Button = UiFactory.CreateButton(parent, "Card", Vector2.zero, new Vector2(1008f, 272f), () => Pick(index),
                ButtonStyle.Secondary);
            card.Button.name = "Card " + index;
            UiFactory.Place(card.Button, GameUi.Middle, new Vector2(0f, 88f - CardPitch * index));
            var root = card.Button.transform;

            card.Title = card.Button.GetComponentInChildren<TextMeshProUGUI>();
            var title = card.Title.rectTransform;
            title.sizeDelta = new Vector2(476f, 78f);
            title.anchoredPosition = new Vector2(-6f, 77f);
            card.Title.alignment = TextAlignmentOptions.Left;
            card.Title.color = Palette.Ink;
            card.Title.fontSize = 52f;
            UiFactory.Fit(card.Title, 36f);
            GameUi.Shadowed(card.Title);

            card.Icon = GameUi.Sprite(root, "icon_headlight", GameUi.Middle, new Vector2(-380f, 0f), new Vector2(168f, 168f));
            card.TagChip = GameUi.Sprite(root, "ui_chip", GameUi.Middle, new Vector2(365f, 76f), new Vector2(222f, 64f));
            card.Tag = GameUi.Text(root, "", 34, GameUi.Middle, new Vector2(365f, 76f), new Vector2(206f, 60f), Palette.PaperInk, 26f);
            card.Type = GameUi.Text(root, "", 28, GameUi.Middle, new Vector2(-124f, 16f), new Vector2(240f, 40f), Palette.Bike, 26f,
                TextAlignmentOptions.Left);
            for (int k = 0; k < card.Pips.Length; k++)
            {
                card.Pips[k] = GameUi.Sprite(root, "ui_pip_off", GameUi.Middle, new Vector2(34f + 64f * k, 13f), new Vector2(56f, 26f));
            }

            card.Line = GameUi.Shadowed(GameUi.Text(root, "", 36, GameUi.Middle, new Vector2(114f, -56f), new Vector2(716f, 64f),
                Palette.Ink, 30f, TextAlignmentOptions.Left));

            var recipe = GameUi.Layer(root, "Recipe");
            card.Recipe = recipe.gameObject;
            card.RecipeWeapon = new ItemPlate(recipe, GameUi.Middle, new Vector2(-216f, -96f), 56f, 44f);
            GameUi.Text(recipe, "", 28, GameUi.Middle, new Vector2(-115f, -96f), new Vector2(130f, 44f), Palette.Muted, 26f,
                TextAlignmentOptions.Left).text = $"{UiFactory.Localize("Lv")} {Loadout.MaxLevel} +";
            card.RecipePassive = new ItemPlate(recipe, GameUi.Middle, new Vector2(-28f, -96f), 56f, 44f);
            card.RecipeName = GameUi.Text(recipe, "", 28, GameUi.Middle, new Vector2(232f, -96f), new Vector2(440f, 44f), Palette.Muted, 26f,
                TextAlignmentOptions.Left);
            return card;
        }

        /// <summary>Shows the cards for the first pending level-up; <paramref name="pick"/> gets the chosen index.</summary>
        public void ShowLevelUp(Ride ride, Action<int> pick)
        {
            _pick = pick;
            SetLoadout(ride.Loadout);
            _newLevel.text = $"{UiFactory.Localize("Lv")} {ride.Level}";
            ShowCarried(ride.Loadout);
            for (int i = 0; i < LevelUpRoller.Cards; i++)
            {
                bool shown = i < ride.OfferCount;
                _cards[i].Button.gameObject.SetActive(shown);
                if (shown)
                {
                    Fill(_cards[i], ride.Loadout, ride.Offer[i]);
                }
            }

            _reroll.gameObject.SetActive(ride.RerollsLeft > 0);
            _rerolls.text = ride.RerollsLeft.ToString();
            bool opening = !_levelUp.activeSelf; // a reroll changes the cards only
            _levelUp.SetActive(true);
            _hudFade.alpha = 0f;
            SlideIn(opening);
            Joystick.Release();
            Joystick.enabled = false;
        }

        private void ShowCarried(Loadout loadout)
        {
            int weapons = 0, passives = SlotsPerKind;
            for (int i = 0; i < _carry.Length; i++)
            {
                _carry[i].Clear(i < SlotsPerKind);
                _carryChips[i].Shown = false;
            }

            foreach (var item in _owned)
            {
                int i = ItemText.IsWeapon(item) ? weapons++ : passives++;
                _carry[i].Set(item, loadout.Evolved(item));
                _carryChips[i].Set(loadout.Level(item), loadout.Evolved(item));
            }
        }

        private static void Fill(Card card, Loadout loadout, ItemKind item)
        {
            card.Item = item;
            bool evolve = loadout.CanEvolve(item);
            bool weapon = ItemText.IsWeapon(item);
            int level = loadout.Level(item);
            var color = evolve ? Palette.Elite : weapon ? Palette.Bike : Palette.Steel;

            ((Image)card.Button.targetGraphic).sprite =
                GameArt.Get(evolve ? "ui_card_evolve" : weapon ? "ui_card_weapon" : "ui_card_passive");
            card.Icon.sprite = GameArt.Get(ItemText.Icon(item, evolve));
            card.Title.text = UiFactory.Localize(evolve ? ItemText.EvolvedName(item) : ItemText.Name(item));
            card.Type.text = UiFactory.Localize(weapon ? "Weapon" : "Passive");
            card.Type.color = color;
            card.TagChip.color = !evolve && level == 0 ? Palette.Parcel : color;
            card.Tag.text = evolve ? UiFactory.Localize("EVOLVE")
                : level == 0 ? UiFactory.Localize("NEW")
                : $"{UiFactory.Localize("Lv")} {level} → {level + 1}";

            string filled = evolve ? "ui_pip_cream" : weapon ? "ui_pip_cyan" : "ui_pip_steel";
            for (int k = 0; k < card.Pips.Length; k++)
            {
                card.Pips[k].sprite = GameArt.Get(k < level ? filled : k == level ? "ui_pip_next" : "ui_pip_off");
            }

            card.Line.text = UiFactory.Localize(evolve ? "Evolved: double damage, wider reach." : ItemText.Line(item));
            card.Line.rectTransform.anchoredPosition = new Vector2(114f, evolve ? -36f : -56f);
            card.Recipe.SetActive(evolve);
            if (evolve && Evolutions.PassiveFor(item) is ItemKind passive)
            {
                card.RecipeWeapon.Set(item, false);
                card.RecipePassive.Set(passive, false);
                card.RecipeName.text = UiFactory.Localize(ItemText.Name(passive));
            }
        }

        private void SlideIn(bool opening)
        {
            Tween.StopAll(onTarget: _levelFade);
            Tween.StopAll(onTarget: _cardsInput);
            _levelFade.alpha = 1f;
            // A thumb still steering must not pick a card, with or without motion.
            _cardsInput.blocksRaycasts = false;
            Tween.Delay(_cardsInput, InputDelay, group => group.blocksRaycasts = true, useUnscaledTime: true, warnIfTargetDestroyed: false);
            for (int i = 0; i < _cards.Length; i++)
            {
                var rect = (RectTransform)_cards[i].Button.transform;
                Tween.StopAll(onTarget: rect);
                rect.anchoredPosition = new Vector2(0f, rect.anchoredPosition.y);
                rect.localScale = Vector3.one;
                if (!JuiceFx.ReduceMotion && rect.gameObject.activeSelf)
                {
                    rect.anchoredPosition = new Vector2(1100f, rect.anchoredPosition.y);
                    Tween.UIAnchoredPositionX(rect, 1100f, 0f, 0.22f, Ease.OutBack, startDelay: 0.07f * i, useUnscaledTime: true);
                }
            }

            if (opening && !JuiceFx.ReduceMotion)
            {
                Tween.Alpha(_levelFade, 0f, 1f, 0.12f, useUnscaledTime: true);
            }
        }

        /// <summary>A first ride's one line about the cards, until they close.</summary>
        public void ShowCardTip() => _cardTip.SetActive(true);

        private void Pick(int index)
        {
            var item = _cards[index].Item;
            var from = _cards[index].Icon.transform.position;
            _pick?.Invoke(index);
            FlyToSlot(item, from);
        }

        private void BuildFlight(Transform canvas)
        {
            _flight = UiFactory.CreateImage(canvas, null, Vector2.zero, new Vector2(168f, 168f), Color.white);
            _flight.gameObject.SetActive(false);
        }

        /// <summary>The picked part's icon flies from its card to its place in the loadout row.</summary>
        private void FlyToSlot(ItemKind item, Vector3 from)
        {
            if (JuiceFx.ReduceMotion)
            {
                return;
            }

            var slot = Array.Find(ItemText.IsWeapon(item) ? _weaponSlots : _passiveSlots,
                s => s.Root.gameObject.activeSelf && s.Item == item);
            if (slot == null)
            {
                return;
            }

            _flight.sprite = GameArt.Get(ItemText.Icon(item, slot.Evolved));
            _flight.gameObject.SetActive(true);
            var rect = _flight.rectTransform;
            Tween.StopAll(onTarget: rect);
            Tween.Position(rect, from, slot.Root.position, 0.26f, Ease.InQuad, useUnscaledTime: true)
                .OnComplete(_flight.gameObject, go => go.SetActive(false), warnIfTargetDestroyed: false);
            Tween.Scale(rect, 1f, 0.4f, 0.26f, Ease.InQuad, useUnscaledTime: true);
        }

        public void HideLevelUp()
        {
            _levelUp.SetActive(false);
            _cardTip.SetActive(false);
            _hudFade.alpha = 1f;
            Joystick.enabled = true;
        }
    }
}
