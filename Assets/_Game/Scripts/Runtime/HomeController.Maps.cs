using Cysharp.Threading.Tasks;
using NightCourier.Art;
using NightCourier.Core;
using NightCourier.UI;
using PrimeTween;
using Template.Core.Save;
using Template.Feel;
using Template.Game.Flow;
using Template.Infra;
using Template.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace NightCourier
{
    /// <summary>"Tonight's route": one ticket per map with a piece of its ground and its boss.</summary>
    public sealed partial class HomeController
    {
        private sealed class Ticket
        {
            public MapKind Map;
            public float Y;
            public Button Button;
            public TextMeshProUGUI Name;
            public GameObject Lock;
            public RectTransform Stub;
            public CanvasGroup StubGroup;
            public Image StubFace;
            public Image StubIcon;
            public GameObject StubLabel;
        }

        private GameObject _maps;
        private Ticket[] _tickets;

        private void BuildMaps(Transform canvas)
        {
            _maps = CreatePopup(canvas, "Maps", 0.8f, out var column);
            GameUi.Header(column, "Tonight's route", -130f);

            GameUi.Sprite(column, "ui_panel", GameUi.Top, new Vector2(0f, -338f), new Vector2(960f, 140f));
            GameUi.Sprite(column, "ui_tile_on", GameUi.Top, new Vector2(-410f, -338f), new Vector2(104f, 104f));
            GameUi.Sprite(column, "glyph_radio", GameUi.Top, new Vector2(-410f, -338f), new Vector2(68f, 68f)).color = Palette.Bike;
            var line = GameUi.Shadowed(GameUi.Text(column, "Dispatch: Kai, the Swarm is out tonight. Keep those wheels turning.", 34,
                GameUi.Top, new Vector2(58f, -338f), new Vector2(792f, 112f), Palette.Ink, alignment: TextAlignmentOptions.Left));
            line.fontSizeMin = 30f;
            line.fontSizeMax = 34f;
            line.enableAutoSizing = true;
            line.lineSpacing = -30f;

            _tickets = new[]
            {
                BuildTicket(column, MapKind.MarketStreet, 660f, "boss_dispatcher", new Vector2(184f, 184f), "Dispatcher",
                    new Rect(0.013f, 0.442f, 0.479f, 0.532f)),
                BuildTicket(column, MapKind.HarborRing, 1180f, "boss_freight", new Vector2(208f, 181f), "Freight Hauler",
                    new Rect(0.053f, 0.429f, 0.479f, 0.532f)),
            };

            GameUi.Button(column, "Back", GameUi.Bottom, new Vector2(0f, 220f), new Vector2(600f, 176f), false, () => Close(_maps), 56, 39);
        }

        private static string MapName(MapKind map) => map switch
        {
            MapKind.HarborRing => "Harbor Ring",
            _ => "Market Street",
        };

        private Ticket BuildTicket(Transform column, MapKind map, float y, string boss, Vector2 bossSize, string bossName, Rect crop)
        {
            var ticket = new Ticket { Map = map, Y = y };
            ticket.Button = GameUi.Face(column, "Button " + MapName(map), "ui_ticket", GameUi.Bottom, new Vector2(0f, y),
                new Vector2(960f, 440f), () => Ride(ticket));
            var root = ticket.Button.transform;

            var thumb = new Vector2(-280f, 0f);
            var size = new Vector2(364f, 404f);
            string art = map == MapKind.HarborRing ? "map_harbor_ring" : "map_market_street";
            GameUi.MapCrop(root, art, crop, GameUi.Middle, thumb, size);

            ticket.Name = GameUi.Text(root, MapName(map), 56, GameUi.Middle, new Vector2(57f, 131f), new Vector2(262f, 130f),
                Palette.PaperInk, 34f, TextAlignmentOptions.Left);
            GameUi.Stack(ticket.Name);
            var drone = GameUi.Sprite(root, boss, GameUi.Middle, new Vector2(36f, -34f), bossSize);
            drone.rectTransform.localEulerAngles = new Vector3(0f, 0f, -90f);
            GameUi.Text(root, bossName, 30, GameUi.Middle, new Vector2(50f, -166f), new Vector2(272f, 60f), Palette.PaperMuted, 26f);

            var locked = GameUi.Group(root, "Locked", GameUi.Middle, thumb, size);
            ticket.Lock = locked.gameObject;
            var dim = Palette.Shade;
            dim.a = 0.72f;
            GameUi.Solid(locked, dim, GameUi.Middle, Vector2.zero, size);
            GameUi.Sprite(locked, "glyph_lock", GameUi.Middle, new Vector2(0f, 40f), new Vector2(120f, 120f)).color = Palette.Ink;
            var note = GameUi.Shadowed(GameUi.Text(locked, "Beat Market Street to open", 32, GameUi.Middle, new Vector2(0f, -106f),
                new Vector2(340f, 120f), Palette.Ink));
            note.fontSizeMin = 28f;
            note.fontSizeMax = 32f;
            note.enableAutoSizing = true;
            note.lineSpacing = -30f;
            // A thin veil over the name and boss too, so a locked route doesn't look open.
            GameUi.Solid(locked, Palette.Hex(0xF2EBDC, 0.22f), GameUi.Middle, new Vector2(468f, 0f), new Vector2(556f, 404f));

            // The stub is only a picture: the whole ticket is the button.
            ticket.Stub = GameUi.Group(root, "Stub", GameUi.Middle, new Vector2(344f, 0f), new Vector2(236f, 260f));
            ticket.StubGroup = ticket.Stub.gameObject.AddComponent<CanvasGroup>();
            ticket.StubFace = GameUi.Sprite(ticket.Stub, "ui_btn_secondary", GameUi.Middle, Vector2.zero, new Vector2(236f, 260f));
            ticket.StubIcon = GameUi.Sprite(ticket.Stub, "glyph_bike", GameUi.Middle, new Vector2(0f, 40f), new Vector2(130f, 130f));
            var label = GameUi.Text(ticket.Stub, "Ride", 56, GameUi.Middle, new Vector2(0f, -55f), new Vector2(196f, 74f), Palette.Ink, 36f);
            ticket.StubLabel = label.gameObject;
            return ticket;
        }

        /// <summary>Gold marks the route ridden last; a locked one shows a padlock instead.</summary>
        private void OpenMaps()
        {
            var data = Services.Get<SaveService>().Data.GetGame<GarageData>();
            Open(_maps);
            for (int i = 0; i < _tickets.Length; i++)
            {
                var ticket = _tickets[i];
                bool open = data.CanRide(ticket.Map);
                bool gold = open && data.map == ticket.Map;
                ticket.Button.interactable = open;
                ticket.Lock.SetActive(!open);
                ticket.Name.color = open ? Palette.PaperInk : Palette.PaperMuted;

                Tween.StopAll(onTarget: ticket.Stub);
                Tween.StopAll(onTarget: ticket.StubGroup);
                ticket.Stub.anchoredPosition = new Vector2(344f, open ? 0f : -8f);
                ticket.StubGroup.alpha = 1f;
                ticket.StubFace.rectTransform.sizeDelta = !open ? new Vector2(216f, 216f) : new Vector2(236f, 260f);
                GameUi.Reskin(ticket.StubFace, gold ? "ui_btn_primary" : "ui_btn_secondary");
                ticket.StubIcon.sprite = GameArt.Get(open ? "glyph_bike" : "glyph_lock");
                ticket.StubIcon.color = !open ? Palette.Muted : gold ? Palette.GoldInk : Palette.Bike;
                ticket.StubIcon.rectTransform.sizeDelta = Vector2.one * (open ? 130f : 90f);
                ticket.StubIcon.rectTransform.anchoredPosition = new Vector2(0f, open ? 40f : 8f);
                ticket.StubLabel.SetActive(open);
                ticket.StubLabel.GetComponent<TextMeshProUGUI>().color = gold ? Palette.GoldInk : Palette.Ink;

                var rect = (RectTransform)ticket.Button.transform;
                Tween.StopAll(onTarget: rect);
                rect.anchoredPosition = new Vector2(0f, ticket.Y);
                if (!JuiceFx.ReduceMotion)
                {
                    _tweened.Add(rect);
                    rect.anchoredPosition = new Vector2(0f, ticket.Y - 120f); // waits there for its turn
                    Tween.UIAnchoredPosition(rect, rect.anchoredPosition, new Vector2(0f, ticket.Y), 0.22f, Ease.OutCubic,
                        startDelay: 0.06f * i, useUnscaledTime: true);
                }
            }
        }

        private void Ride(Ticket ticket)
        {
            var save = Services.Get<SaveService>();
            var data = save.Data.GetGame<GarageData>();
            if (!data.CanRide(ticket.Map))
            {
                return;
            }

            data.map = ticket.Map;
            Store(save, data);
            if (!JuiceFx.ReduceMotion)
            {
                // The stub tears off while the scene fades out.
                _tweened.Add(ticket.Stub);
                _tweened.Add(ticket.StubGroup);
                Tween.UIAnchoredPosition(ticket.Stub, ticket.Stub.anchoredPosition + new Vector2(8f, 0f), 0.16f, useUnscaledTime: true);
                Tween.Custom(ticket.StubGroup, 1f, 0f, 0.16f, (group, alpha) => group.alpha = alpha, useUnscaledTime: true);
            }

            Services.Get<GameFlow>().GoToAsync(AppState.Game).Forget();
        }
    }
}
