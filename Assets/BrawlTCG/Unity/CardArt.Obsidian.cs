using System.Collections.Generic;
using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// The Obsidian face, for cards that cost <see cref="ObsidianMinCost"/> or more: the art fills the card under cut
    /// black stone whose facets catch the element's colours, and a gleam sweeps across.
    /// </summary>
    public static partial class CardArt
    {
        /// <summary>The cost of the cheapest Obsidian cards.</summary>
        public const int ObsidianMinCost = 6;

        const float Pad = 9, BW = FW - 2 * Pad, BH = FH - 2 * Pad; // the body inside the rim
        static readonly Color Stone = new Color32(5, 2, 8, 255);

        /// <summary>Where the subject sits across wide art (0 left, 1 right), for art whose subject isn't in the middle.</summary>
        static readonly Dictionary<string, float> ArtFocus = new Dictionary<string, float> { ["FinalFormPetra"] = 0.64f, ["SnowStalker"] = 0.24f, ["WesternAirTemple"] = 0.62f, ["SilentGalaxy"] = 0.55f, ["SozinsComet"] = 0.86f, ["FullEclipse"] = 0.43f, ["StarSpeaker"] = 0.53f };

        /// <summary>Cards with the Blizzard face instead of Obsidian: clear art in an icy rim, with snow blowing past.</summary>
        static readonly HashSet<string> BlizzardArt = new HashSet<string> { "SnowStalker" };
        static readonly Color BlizzardNight = new Color32(4, 20, 36, 255);
        static Sprite _iceRim, _iceVignette;

        // Fire's face: the art turns to ash towards the edges, over a glow, with embers rising. Shadow battle cards: a tarot card.
        static readonly Color EmberNight = new Color32(20, 4, 2, 255), TarotViolet = new Color32(180, 140, 255, 255);
        static readonly Dictionary<string, Sprite> Ashes = new Dictionary<string, Sprite>();

        /// <summary>
        /// Nature legends: a dark forest, mossy at the edges, with fireflies. With the sun, it comes out every now and then: the
        /// moss turns back into the art's colours, the fireflies hide, and the gleam ends it. Set to false for the sunless version.
        /// </summary>
        static readonly bool ForestSun = false;
        static readonly Color ForestNight = new Color32(3, 20, 12, 255), Moss = new Color32(31, 154, 88, 255);
        static Sprite _forestRim, _sunbeams;

        // Magic battle cards: the art in a ring, inside a slowly turning spell circle.
        static readonly Color SpellNight = new Color32(18, 4, 31, 255), SpellPink = new Color32(240, 200, 255, 255), SpellLine = new Color32(232, 184, 255, 230);
        static Sprite _spellRim, _spellBack, _spellCircle;

        // Arctic battle cards: the art turns to ice towards the edges, under falling snow. Nature battle cards: moonbeams and fireflies.
        static readonly Color IceBlue = new Color32(47, 143, 208, 255), MoonNight = new Color32(3, 16, 28, 255);
        internal static readonly Color SunColor = new Color32(255, 240, 175, 255), MoonColor = new Color32(190, 225, 255, 255);
        static Sprite _frozenRim, _moonRim;

        // Wild battle cards: the art's own outlines glow, and lightning runs around the card, the cost, the type and the text.
        static readonly Color ElectricNight = new Color32(25, 10, 3, 255), ElectricPill = new Color32(38, 18, 10, 255), ElectricAccent = new Color32(255, 192, 138, 255);
        static readonly Dictionary<string, (Sprite art, Sprite lines)> Electric = new Dictionary<string, (Sprite, Sprite)>();
        static Sprite _electricRim;

        /// <summary>Art whose own colour is what makes it recognisable: the electric face only warms it a little, instead of turning it orange.</summary>
        static readonly HashSet<string> KeepColour = new HashSet<string> { "SuperSaiyan" };

        static bool IsElectric(Card card, bool cover) => card.Element == Element.Wild && card is BattleCard && cover;

        // Cosmic legends: clear art, with a rainbow, gas clouds and a turning galaxy behind its edges.
        static readonly Color CosmicNight = new Color32(7, 6, 31, 255), CosmicPill = new Color32(27, 26, 88, 255), CosmicAccent = new Color32(185, 196, 255, 255);
        static readonly Dictionary<string, Sprite> FadedArt = new Dictionary<string, Sprite>();
        static Sprite _cosmicRim;
        static readonly Sprite[] Rainbows = new Sprite[2];

        /// <summary>Dark art that the cosmic face makes brighter.</summary>
        static readonly Dictionary<string, float> CosmicBrightness = new Dictionary<string, float> { ["StarSpeaker"] = 1.4f };

        static bool IsCosmic(Card card) => card.Element == Element.Cosmic && card is LegendCard;

        // Cosmic B, the other cosmic face: the art clear to the edges, tiny stars in the rim, and slow shooting stars one at a time.
        static readonly HashSet<string> CosmicBArt = new HashSet<string> { "Thea" };

        /// <summary>Cosmic A legends framed by Cosmic B's starry rim and thin line instead of the plain violet rim.</summary>
        static readonly HashSet<string> StarRimArt = new HashSet<string> { "StarSpeaker" };
        static readonly Color CosmicBNight = new Color32(8, 11, 30, 255), CosmicBLine = new Color(0.56f, 0.61f, 0.94f, 0.6f);
        internal static readonly Color CosmicBPill = new Color32(17, 22, 74, 255), CosmicBAccent = new Color32(195, 204, 255, 255);
        static Sprite _starRim;

        static bool IsCosmicB(Card card) => IsCosmic(card) && CosmicBArt.Contains(card.Art);

        // Shadow B, for the legends listed: the Shadow Obsidian rim around clear art that falls into deep shadow at the edges,
        // with violet sparks rising slowly up the sides. Shadow A, for the rest, is the plain Obsidian face.
        static readonly HashSet<string> ShadowBArt = new HashSet<string> { "Stalker" };
        static readonly Color ShadowNight = new Color32(10, 8, 16, 255);
        internal static readonly Color ShadowPill = new Color32(23, 13, 38, 255), ShadowAccent = new Color32(215, 198, 255, 255), ShadowGem = new Color32(58, 27, 110, 255);
        static Sprite _shadowVignette;

        static bool IsShadowB(Card card) => card.Element == Element.Shadow && card is LegendCard && ShadowBArt.Contains(card.Art);

        // Wild legends: clear art, warm at the edges, with sun rays turning slowly behind it and soft flames rising up the sides.
        static readonly Color AuraNight = new Color32(18, 10, 4, 255), AuraLine = new Color(0.94f, 0.71f, 0.43f, 0.5f);
        internal static readonly Color AuraPill = new Color32(36, 19, 7, 255), AuraAccent = new Color32(243, 207, 158, 255), AuraGem = new Color32(138, 74, 22, 255);
        static Sprite _auraRim, _auraShade, _auraRays;

        static bool IsAura(Card card) => card.Element == Element.Wild && card is LegendCard;

        // Magic legends: pink and violet smoke curls in from the edges, with sparks in it.
        static readonly Color SmokeNight = new Color32(12, 2, 28, 255), SmokeAccent = new Color32(255, 184, 244, 255), SmokeGem = new Color32(122, 31, 176, 255);
        static readonly Color[] SmokeSparks = { Color.white, new Color32(255, 227, 255, 255), new Color32(255, 190, 245, 255) };
        static Sprite _smokeRim;
        static Texture2D _smoke;

        /// <summary>Wisps of smoke that repeat seamlessly in both directions.</summary>
        internal static Texture2D Smoke => _smoke != null ? _smoke : _smoke = MakeSmoke();

        static bool IsSmoke(Card card) => card.Element == Element.Magic && card is LegendCard;

        static Sprite _emberRim, _emberGlow, _tarot, _tarotRing, _tarotDisc;

        /// <summary>Battle card art that fills the card like a legend's, instead of sitting on it as an icon.</summary>
        static readonly HashSet<string> PictureArt = new HashSet<string>
        {
            "Fallout", "FullArmor", "YmirsBreath", "SuperSaiyan", "WitchParty", "Avatar_CollectorsPack", "Tombstone", "AOooooo", "DeathsHour", "SereneNight",
        };

        /// <summary>Square avatar icons on a full card: how much of each edge is the icon's own frame, to crop off.</summary>
        static readonly Dictionary<string, float> IconFrame = new Dictionary<string, float>
        {
            ["Avatar_CollectorsPack"] = 0, ["Tombstone"] = 0.05f, ["AOooooo"] = 0.05f, ["DeathsHour"] = 0.06f,
        };

        static readonly Dictionary<Element, Sprite> ObsidianRims = new Dictionary<Element, Sprite>();
        static readonly Dictionary<(Element, bool), Sprite> ObsidianFacets = new Dictionary<(Element, bool), Sprite>();
        static readonly Dictionary<string, Texture2D> Blurred = new Dictionary<string, Texture2D>();
        static Sprite _crest, _crestShaded;

        // No domain reload on Play: forget what was made at runtime so it is made again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetObsidian()
        {
            ObsidianRims.Clear();
            ObsidianFacets.Clear();
            Blurred.Clear();
            _crest = _crestShaded = _iceRim = _iceVignette = _emberRim = _emberGlow = _tarot = _tarotRing = _tarotDisc = _forestRim = _sunbeams = _spellRim = _spellBack = _spellCircle = _frozenRim = _moonRim = _electricRim = _cosmicRim = _smokeRim = _starRim = _shadowVignette = _auraRim = _auraShade = _auraRays = null;
            _smoke = null;
            Rainbows[0] = Rainbows[1] = null;
            FadedArt.Clear();
            Ashes.Clear();
            Electric.Clear();
        }

        /// <summary>The facet colours of an element: deep, main and light.</summary>
        static Color[] ObsidianColors(Element e)
        {
            if (e == Element.Shadow) return new Color[] { new Color32(74, 20, 160, 255), new Color32(138, 60, 255, 255), new Color32(205, 150, 255, 255) };
            Color c = CardStyle.FrameColor(e);
            return new[] { Color.Lerp(c, Color.black, 0.35f), c, Color.Lerp(c, Color.white, 0.6f) };
        }

        /// <summary>Rim, art, facets and gleam: everything under the name, cost and footer.</summary>
        static void PaintObsidian(RectTransform face, Card card, Color accent, bool cover)
        {
            bool blizzard = BlizzardArt.Contains(card.Art);
            bool embers = card.Element == Element.Fire && cover;
            bool tarot = card.Element == Element.Shadow && card is BattleCard;
            bool forest = card.Element == Element.Nature && card is LegendCard;
            bool spell = card.Element == Element.Magic && card is BattleCard;
            bool frozen = card.Element == Element.Arctic && card is BattleCard && cover;
            bool moon = card.Element == Element.Nature && card is BattleCard && cover;
            bool electric = IsElectric(card, cover);
            bool cosmicB = IsCosmicB(card);
            bool shadow = IsShadowB(card);
            bool aura = IsAura(card);
            bool cosmic = IsCosmic(card) && !cosmicB;
            bool smoke = IsSmoke(card);
            Color dark = aura ? AuraNight : smoke ? SmokeNight : shadow ? ShadowNight : cosmicB ? CosmicBNight : cosmic ? CosmicNight : electric ? ElectricNight : frozen ? BlizzardNight : moon ? MoonNight : spell ? SpellNight : blizzard ? BlizzardNight : embers ? EmberNight : forest ? ForestNight : Stone;
            Theme.RoundedPanel(face, dark, 0, 0, FW, FH, 22, "Frame"); // receives pointer events
            var rim = Quiet(UI.Panel(face, Color.white, 0, 0, FW, FH, "ObsidianRim"));
            if (!ObsidianRims.TryGetValue(card.Element, out Sprite rimSprite))
                ObsidianRims[card.Element] = rimSprite = MakeObsidianRim(ObsidianColors(card.Element));
            rim.sprite = blizzard ? _iceRim ??= MakeVerticalRim(new Color32(248, 254, 255, 255), new Color32(169, 215, 234, 255), 0.4f, new Color32(93, 158, 189, 255))
                : embers ? _emberRim ??= MakeVerticalRim(new Color32(23, 18, 15, 255), new Color32(42, 23, 16, 255), 0.55f, new Color32(255, 106, 18, 255))
                : forest ? _forestRim ??= MakeVerticalRim(new Color32(10, 28, 19, 255), new Color32(18, 64, 42, 255), 0.55f, new Color32(74, 224, 138, 255))
                : spell ? _spellRim ??= MakeSpellRim()
                : frozen ? _frozenRim ??= MakeVerticalRim(new Color32(8, 26, 42, 255), new Color32(18, 64, 94, 255), 0.55f, new Color32(143, 228, 255, 255))
                : moon ? _moonRim ??= MakeMoonRim()
                : smoke ? _smokeRim ??= MakeSlantedRim(new Vector2(0.342f, 0.94f), (0, new Color32(255, 111, 216, 255)), (0.4f, new Color32(106, 31, 208, 255)), (0.7f, new Color32(42, 6, 96, 255)), (1, new Color32(212, 77, 255, 255)))
                : cosmicB ? _starRim ??= MakeStarRim()
                : cosmic && StarRimArt.Contains(card.Art) ? _starRim ??= MakeStarRim()
                : cosmic ? _cosmicRim ??= MakeVerticalRim(new Color32(26, 20, 88, 255), new Color32(63, 48, 180, 255), 0.55f, new Color32(169, 156, 255, 255))
                : aura ? _auraRim ??= MakeVerticalRim(new Color32(42, 22, 8, 255), new Color32(74, 40, 15, 255), 0.5f, new Color32(106, 58, 20, 255))
                : electric ? _electricRim ??= MakeVerticalRim(new Color32(58, 24, 6, 255), new Color32(106, 44, 10, 255), 0.5f, new Color32(58, 24, 6, 255))
                : rimSprite;

            var body = Quiet(Theme.RoundedPanel(face, dark, Pad, Pad, BW, BH, 14, "Body"));
            body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Transform b = body.transform;
            Texture2D art = Art.Get(card.Art);
            if (tarot)
            {
                PaintTarot(b, card, art);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (shadow)
            {
                CoverArt(b, card, BH);
                Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Vignette")).sprite = _shadowVignette ??= MakeShadowVignette();
                var holder = UI.Place(UI.Rect("Motes", b), 0, 0, BW, BH); // on its own canvas, like the gleam
                holder.gameObject.AddComponent<Canvas>();
                holder.gameObject.AddComponent<CardMotes>().raycastTarget = false;
                PaintShades(b, ShadowNight, 0.69f, 0.88f);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (aura)
            {
                Quiet(Theme.RoundedPanel(face, AuraLine, Pad - 1, Pad - 1, BW + 2, BH + 2, 15, "AuraLine", outline: true));
                PaintAura(b, card);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (cosmicB)
            {
                Quiet(Theme.RoundedPanel(face, CosmicBLine, Pad - 1, Pad - 1, BW + 2, BH + 2, 15, "StarLine", outline: true));
                CoverArt(b, card, BH);
                var holder = UI.Place(UI.Rect("ShootingStars", b), 0, 0, BW, BH); // on its own canvas, like the gleam
                holder.gameObject.AddComponent<Canvas>();
                holder.gameObject.AddComponent<CardShootingStars>().raycastTarget = false;
                PaintShades(b, CosmicBNight, 0.65f, 0.85f);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (cosmic)
            {
                if (StarRimArt.Contains(card.Art))
                    Quiet(Theme.RoundedPanel(face, CosmicBLine, Pad - 1, Pad - 1, BW + 2, BH + 2, 15, "StarLine", outline: true));
                PaintCosmic(b, card, art);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (smoke)
            {
                PaintSmoke(b, card);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (electric)
            {
                PaintElectric(b, card, art);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (frozen)
            {
                RawImage picture = CoverArt(b, card, BH);
                if (art != null) Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Ice")).sprite = Ash(card.Art, art, picture.uvRect, 0.5f, 1.3f, IceBlue);
                PaintShades(b, dark, 0.6f, 0.6f);
                var snow = UI.Place(UI.Rect("Snow", b), 0, 0, BW, BH); // on its own canvas, like the gleam
                snow.gameObject.AddComponent<Canvas>();
                var flakes = snow.gameObject.AddComponent<CardSnow>();
                flakes.raycastTarget = false;
                flakes.Calm = true;
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (moon)
            {
                CoverArt(b, card, BH).color *= new Color(0.75f, 0.75f, 0.75f, 1);
                var light = UI.Place(UI.Rect("Light", b), 0, 0, BW, BH); // on its own canvas, like the gleam
                light.gameObject.AddComponent<Canvas>();
                Image beams = Quiet(UI.Panel(light, MoonColor, 0, 0, BW, BH, "Moonbeams"));
                beams.sprite = _sunbeams ??= MakeSunbeams();
                beams.gameObject.AddComponent<CardMoon>();
                PaintShades(b, dark, 0.65f, 0.85f);
                var flies = UI.Place(UI.Rect("Fireflies", b), 0, 0, BW, BH);
                flies.gameObject.AddComponent<Canvas>();
                var mesh = flies.gameObject.AddComponent<CardFireflies>();
                mesh.raycastTarget = false;
                mesh.Moonlit = true;
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (spell)
            {
                PaintSpell(b, card, art);
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (forest)
            {
                PaintForest(b, card, art);
                PaintStatusBadges(face, card);
                return;
            }
            if (embers)
            {
                RawImage picture = CoverArt(b, card, BH);
                if (art != null) Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Ash")).sprite = Ash(card.Art, art, picture.uvRect, 0.55f, 1.2f, Color.white);
                Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Glow")).sprite = _emberGlow ??= MakeEmberGlow();
                PaintShades(b, dark, 0.65f, 0.5f);
                var sparks = UI.Place(UI.Rect("Embers", b), 0, 0, BW, BH); // on its own canvas, like the gleam
                sparks.gameObject.AddComponent<Canvas>();
                sparks.gameObject.AddComponent<CardEmbers>().raycastTarget = false;
                PaintGleam(b);
                PaintStatusBadges(face, card);
                return;
            }
            if (cover)
            {
                RawImage picture = CoverArt(b, card, BH);
                if (IconFrame.TryGetValue(card.Art, out float frame)) // the whole icon at the top of the card, fading into the stone
                {
                    UI.Place(picture.rectTransform, 0, 0, BW, BW);
                    picture.uvRect = new Rect(frame, frame, 1 - 2 * frame, 1 - 2 * frame);
                    Quiet(UI.Panel(b, Stone, 0, BW - 90, BW, 91, "IconFade")).sprite = Theme.Gradient(false, 1f, 0f);
                }
                if (!blizzard) picture.color *= new Color(0.82f, 0.8f, 0.86f, 1);
            }
            else if (art != null) // small icon art: a blurred copy fills the card behind it
                UI.Picture(b, Blur(card.Art, art), 0, 0, BW, BH, cover: true).color = new Color(0.6f, 0.6f, 0.6f, 1);

            if (blizzard)
            {
                Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Vignette")).sprite = _iceVignette ??= MakeIceVignette();
                // Like the gleam, the snow has its own canvas.
                var snow = UI.Place(UI.Rect("Snow", b), 0, 0, BW, BH);
                snow.gameObject.AddComponent<Canvas>();
                snow.gameObject.AddComponent<CardSnow>().raycastTarget = false;
                PaintGleam(b);
                PaintShades(b, dark);
                PaintStatusBadges(face, card);
                return;
            }

            var facets = Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Facets"));
            if (!ObsidianFacets.TryGetValue((card.Element, cover), out Sprite facetSprite))
                ObsidianFacets[(card.Element, cover)] = facetSprite = MakeFacets(card.Element, cover);
            facets.sprite = facetSprite;

            if (!cover)
            {
                var glow = Quiet(UI.Panel(b, new Color(accent.r, accent.g, accent.b, 0.6f), BW / 2 - 140, 17, 280, 280, "Glow"));
                glow.sprite = Theme.Soft;
                UI.Picture(b, art, BW / 2 - 80, 77, 160, 160, cover: false);
            }

            PaintGleam(b);
            PaintShades(b, Stone);
            PaintStatusBadges(face, card);
        }

        /// <summary>Space behind the edges of the art: rainbow, gas clouds, galaxy and stars.</summary>
        static void PaintCosmic(Transform b, Card card, Texture2D art)
        {
            RawImage picture = CoverArt(b, card, BH);
            picture.color *= new Color(0.6f, 0.45f, 0.9f, 1); // only shows through the gaps at the edges
            var space = UI.Place(UI.Rect("Space", b), 0, 0, BW, BH); // on its own canvas, like the gleam
            space.gameObject.AddComponent<Canvas>();
            Image Rainbow(int k)
            {
                Image image = Quiet(UI.Panel(space, Color.white, 0, 0, BW, BH, "Rainbow"));
                image.sprite = Rainbows[k] ??= MakeRainbow(k * 3);
                return image;
            }
            RawImage Layer(Transform parent, string key, float size)
            {
                bool square = size > 0;
                RawImage image = UI.Picture(parent, Art.Get("Cosmic/" + key), 0, 0, square ? size : BW, square ? size : BH, cover: true);
                Centre(image.rectTransform);
                return image;
            }
            var sky = space.gameObject.AddComponent<CardSky>();
            sky.RainbowsBehind = new Graphic[] { Rainbow(0), Rainbow(1) };
            sky.Clouds = new Graphic[] { Layer(space, "Nebula1", 0), Layer(space, "Nebula2", 0) };
            sky.RainbowsInFront = new Graphic[] { Rainbow(0), Rainbow(1) };
            const float size = 550;
            sky.Galaxy = UI.Place(UI.Rect("Galaxy", space), (BW - size) / 2, 150 - size / 2, size, size);
            Centre(sky.Galaxy);
            Layer(sky.Galaxy, "Galaxy", size);
            sky.Stars = new Graphic[] { Layer(sky.Galaxy, "Stars1", size), Layer(sky.Galaxy, "Stars2", size), Layer(sky.Galaxy, "Stars3", size) };
            UI.Place(UI.Rect("Drift", space), 0, 0, BW, BH).gameObject.AddComponent<CardStars>().raycastTarget = false;
            sky.Show();

            if (art != null) Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Art")).sprite = FadeEdges(card.Art, art, picture.uvRect);
            var twinkle = UI.Place(UI.Rect("Twinkle", b), 0, 0, BW, BH);
            twinkle.gameObject.AddComponent<Canvas>();
            var stars = twinkle.gameObject.AddComponent<CardStars>();
            stars.raycastTarget = false;
            stars.Twinkle = true;
            PaintShades(b, CosmicNight, 0.55f, 0.55f);
        }

        /// <summary>The art under a warm glow and slowly turning sun rays, with soft flames rising up both sides.</summary>
        static void PaintAura(Transform b, Card card)
        {
            CoverArt(b, card, BH);
            Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Warmth")).sprite = _auraShade ??= MakeAuraShade();
            var light = UI.Place(UI.Rect("Sunlight", b), 0, 0, BW, BH); // on its own canvas, like the gleam
            light.gameObject.AddComponent<Canvas>();
            var glow = Quiet(UI.Panel(light, new Color(1, 0.78f, 0.47f, 0.12f), 20, 20, 240, 240, "Glow"));
            glow.sprite = Theme.Soft;
            glow.gameObject.AddComponent<CardBreathe>();
            const float size = 800;
            var rays = Quiet(UI.Panel(light, Color.white, BW / 2 - size / 2, 91 - size / 2, size, size, "Rays"));
            rays.sprite = _auraRays ??= MakeAuraRays();
            Centre(rays.rectTransform);
            rays.gameObject.AddComponent<CardSpin>().Seconds = 90;
            var flames = UI.Place(UI.Rect("Flames", b), 0, 0, BW, BH);
            flames.gameObject.AddComponent<Canvas>();
            flames.gameObject.AddComponent<CardAura>().raycastTarget = false;
            PaintShades(b, AuraNight, 0.69f, 0.88f);
        }

        /// <summary>The art in drifting smoke, with sparks.</summary>
        static void PaintSmoke(Transform b, Card card)
        {
            CoverArt(b, card, BH);
            var holder = UI.Place(UI.Rect("Smoke", b), 0, 0, BW, BH); // on its own canvas, like the gleam
            holder.gameObject.AddComponent<Canvas>();
            holder.gameObject.AddComponent<CardSmoke>().raycastTarget = false;
            PaintShades(b, SmokeNight, 0.7f, 0.92f);
            var twinkle = UI.Place(UI.Rect("Sparks", b), 0, 0, BW, BH);
            twinkle.gameObject.AddComponent<Canvas>();
            var sparks = twinkle.gameObject.AddComponent<CardStars>();
            sparks.raycastTarget = false;
            sparks.Twinkle = true;
            sparks.Colors = SmokeSparks;
            sparks.Count = 13;
        }

        static Texture2D MakeSmoke()
        {
            const int size = 256;
            var rng = new System.Random(7);
            float[][] grids = new float[12][];
            for (int k = 0; k < grids.Length; k++)
            {
                grids[k] = new float[64 * 64];
                for (int i = 0; i < grids[k].Length; i++) grids[k][i] = (float)rng.NextDouble();
            }
            // Value noise in cells that wrap around, so the picture repeats without a seam.
            float Cell(float[] grid, int cells, float u, float v)
            {
                u = Mathf.Repeat(u, 1) * cells;
                v = Mathf.Repeat(v, 1) * cells;
                int x = (int)u % cells, y = (int)v % cells, x2 = (x + 1) % cells, y2 = (y + 1) % cells;
                float fx = Mathf.SmoothStep(0, 1, u - Mathf.Floor(u)), fy = Mathf.SmoothStep(0, 1, v - Mathf.Floor(v));
                return Mathf.Lerp(Mathf.Lerp(grid[y * 64 + x], grid[y * 64 + x2], fx), Mathf.Lerp(grid[y2 * 64 + x], grid[y2 * 64 + x2], fx), fy);
            }
            float Cloud(int first, float u, float v)
            {
                float sum = 0, weight = 0.53f;
                for (int k = 0; k < 4; k++, weight /= 2) sum += weight * Cell(grids[first + k], 4 << k, u, v);
                return sum;
            }
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float u = (i + 0.5f) / size, v = (j + 0.5f) / size;
                float curlX = Cloud(0, u, v) - 0.5f, curlY = Cloud(4, u, v) - 0.5f; // bends the clouds into curls
                float n = Cloud(8, u + 0.35f * curlX, v + 0.35f * curlY);
                px[j * size + i] = new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.395f, 0.7f, n)));
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Moves the pivot to the middle, so it turns and grows around that.</summary>
        static void Centre(RectTransform rt)
        {
            rt.anchoredPosition += new Vector2(rt.sizeDelta.x * (0.5f - rt.pivot.x), rt.sizeDelta.y * (0.5f - rt.pivot.y));
            rt.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>The art under an orange glow, with a surge of current running through its outlines.</summary>
        static void PaintElectric(Transform b, Card card, Texture2D art)
        {
            RawImage picture = CoverArt(b, card, BH);
            if (art != null)
            {
                if (IconFrame.TryGetValue(card.Art, out float frame)) // crop the icon's own frame off
                {
                    Rect uv = picture.uvRect;
                    float scale = 1 - 2 * frame;
                    picture.uvRect = new Rect(uv.center.x - uv.width * scale / 2, uv.center.y - uv.height * scale / 2, uv.width * scale, uv.height * scale);
                }
                (Sprite art, Sprite lines) made = ElectricArt(card.Art, art, picture.uvRect);
                Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "ElectricArt")).sprite = made.art;
                var holder = UI.Place(UI.Rect("Surge", b), 0, 0, BW, BH); // on its own canvas, like the gleam
                holder.gameObject.AddComponent<Canvas>();
                var surge = holder.gameObject.AddComponent<CardSurge>();
                surge.raycastTarget = false;
                surge.Lines = made.lines.texture;
            }
            PaintShades(b, ElectricNight, 0.65f, 0.75f);
        }

        /// <summary>Lightning around the card, the type and the text, and a glow around the cost.</summary>
        static void PaintChargedFrame(RectTransform face)
        {
            var holder = UI.Place(UI.Rect("ChargedFrame", face), 0, 0, FW, FH);
            holder.gameObject.AddComponent<Canvas>();
            foreach (CardCharge.Part part in new[] { CardCharge.Part.Glow, CardCharge.Part.Line, CardCharge.Part.Current })
            {
                var charge = UI.Place(UI.Rect(part.ToString(), holder), 0, 0, FW, FH).gameObject.AddComponent<CardCharge>();
                charge.raycastTarget = false;
                charge.Layer = part;
            }
        }

        static void PaintForest(Transform b, Card card, Texture2D art)
        {
            RawImage picture = CoverArt(b, card, BH);
            var light = UI.Place(UI.Rect("Light", b), 0, 0, BW, BH); // on its own canvas, like the gleam
            light.gameObject.AddComponent<Canvas>();
            Image moss = Quiet(UI.Panel(light, Color.white, 0, 0, BW, BH, "Moss"));
            if (art != null) moss.sprite = Ash(card.Art, art, picture.uvRect, 0.6f, 1.15f, Moss);
            else moss.enabled = false;
            if (ForestSun)
            {
                Image beams = Quiet(UI.Panel(light, Color.white, 0, 0, BW, BH, "Sunbeams"));
                beams.sprite = _sunbeams ??= MakeSunbeams();
                light.gameObject.AddComponent<CardSun>().Init(moss, beams);
            }
            PaintShades(b, ForestNight, 0.65f, 0.55f);
            var flies = UI.Place(UI.Rect("Fireflies", b), 0, 0, BW, BH);
            flies.gameObject.AddComponent<Canvas>();
            var mesh = flies.gameObject.AddComponent<CardFireflies>();
            mesh.raycastTarget = false;
            mesh.HideFromSun = ForestSun;
            if (ForestSun) PaintGleam(b, CardSun.Every, CardSun.GleamAt);
            else PaintGleam(b);
        }

        static void PaintGleam(Transform b, float every = 10, float at = 0)
        {
            // The gleam has its own canvas, so moving it doesn't rebuild the canvas of the whole screen.
            var gleam = UI.Place(UI.Rect("Gleam", b), 0, 0, BW, BH);
            gleam.gameObject.AddComponent<Canvas>();
            var streak = Quiet(UI.Panel(gleam, new Color(1, 1, 1, 0.75f), 0, 0, 120, BH * 1.7f, "Streak"));
            streak.sprite = Theme.Soft;
            streak.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            streak.rectTransform.localRotation = Quaternion.Euler(0, 0, -25);
            gleam.gameObject.AddComponent<CardGleam>().Init(streak, BW, BH, every, at);
        }

        /// <summary>The art in a violet ring, with rays and stars around it.</summary>
        static void PaintTarot(Transform b, Card card, Texture2D art)
        {
            Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Tarot")).sprite = _tarot ??= MakeTarot();
            PaintRoundArt(b, card, art, TarotViolet);
        }

        /// <summary>The art in a ring, inside a spell circle that turns slowly.</summary>
        static void PaintSpell(Transform b, Card card, Texture2D art)
        {
            Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "SpellBack")).sprite = _spellBack ??= MakeSpellBack();
            var holder = UI.Place(UI.Rect("SpellCircle", b), (BW - SpellSize) / 2, TarotY - SpellSize / 2, SpellSize, SpellSize); // on its own canvas, like the gleam
            holder.gameObject.AddComponent<Canvas>();
            var circle = Quiet(UI.Panel(holder, SpellLine, 0, 0, SpellSize, SpellSize, "Circle"));
            circle.sprite = _spellCircle ??= MakeSpellCircle();
            circle.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            circle.rectTransform.anchoredPosition = new Vector2(SpellSize / 2, -SpellSize / 2);
            circle.gameObject.AddComponent<CardSpin>();
            PaintShades(b, SpellNight, 0.6f, 0.9f); // under the art: dims the circle behind the name and the text
            PaintRoundArt(b, card, art, SpellPink);
        }

        /// <summary>The art in a glowing ring in the middle of the card.</summary>
        static void PaintRoundArt(Transform b, Card card, Texture2D art, Color ringColor)
        {
            const float size = 184, x = (BW - size) / 2, y = TarotY - size / 2;
            var window = Quiet(UI.Panel(b, new Color32(18, 10, 34, 255), x, y, size, size, "Window"));
            window.sprite = _tarotDisc ??= MakeDisc();
            window.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            if (art != null)
            {
                RawImage picture = UI.Picture(window.transform, art, 0, 0, size, size, cover: true);
                Rect uv = picture.uvRect;
                picture.uvRect = new Rect(uv.x, (1 - uv.height) * 0.78f, uv.width, uv.height); // tall art: nearer the top, where the faces are
                if (IconFrame.TryGetValue(card.Art, out float frame))
                {
                    frame += 0.02f;
                    picture.uvRect = new Rect(frame, frame, 1 - 2 * frame, 1 - 2 * frame);
                }
            }
            const float ring = RingSize;
            Quiet(UI.Panel(b, ringColor, (BW - ring) / 2, TarotY - ring / 2, ring, ring, "Ring")).sprite = _tarotRing ??= MakeTarotRing();
        }

        const float TarotY = 157, RingSize = 256, SpellSize = 360;

        /// <summary>The card's art, filling the width of the body from the top down to <paramref name="height"/>.</summary>
        static RawImage CoverArt(Transform b, Card card, float height)
        {
            Texture2D art = Art.Get(card.Art);
            RawImage picture = UI.Picture(b, art, 0, 0, BW, height, cover: true);
            if (art != null && ArtFocus.TryGetValue(card.Art, out float focus))
            {
                Rect uv = picture.uvRect;
                picture.uvRect = new Rect((1 - uv.width) * focus, uv.y, uv.width, uv.height);
            }
            return picture;
        }

        /// <summary>Stages that look better zoomed out: the art ends at this height and fades into the dark below it.</summary>
        static readonly Dictionary<string, float> StageArtHeight = new Dictionary<string, float> { ["Evil_Hideout"] = 285, ["SozinsComet"] = 289, ["LeavesFromTheVine"] = 305 };

        /// <summary>Stage art that is an icon with rounded corners, which are cropped off.</summary>
        static readonly HashSet<string> StageIcons = new HashSet<string> { "SpaceTime", "Avatar_Makos_Reef" };

        /// <summary>Stages: the art runs edge to edge inside the rim, framed by two thin white lines.</summary>
        static void PaintStage(RectTransform face, Card card, Color elem, Color rim)
        {
            Color dark = Color.Lerp(elem, new Color32(4, 5, 14, 255), 0.9f);
            PaintRim(face, card, rim); // receives pointer events
            var body = Quiet(Theme.RoundedPanel(face, dark, Pad, Pad, BW, BH, 14, "Body"));
            body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Transform b = body.transform;

            bool zoomedOut = StageArtHeight.TryGetValue(card.Art, out float height);
            RawImage picture = CoverArt(b, card, zoomedOut ? height : BH);
            if (StageIcons.Contains(card.Art))
            {
                const float crop = 0.07f;
                Rect uv = picture.uvRect;
                float scale = 1 - 2 * crop;
                picture.uvRect = new Rect(uv.center.x - uv.width * scale / 2, uv.center.y - uv.height * scale / 2, uv.width * scale, uv.height * scale);
            }
            if (zoomedOut) Quiet(UI.Panel(b, dark, 0, height - 90, BW, 91, "ArtFade")).sprite = Theme.Gradient(false, 1f, 0f);
            PaintShades(b, dark);
            if (card.Cost >= ObsidianMinCost) PaintGleam(b);
            Quiet(Theme.RoundedPanel(face, new Color(1, 1, 1, 0.55f), Pad, Pad, BW, BH, 14, "Line", outline: true));
            Quiet(Theme.RoundedPanel(face, new Color(1, 1, 1, 0.22f), 16, 16, FW - 32, FH - 32, 9, "InnerLine", outline: true));
        }

        /// <summary>Dark top and bottom, so the name and the footer stay readable.</summary>
        static void PaintShades(Transform b, Color dark, float topAlpha = 0.75f, float bottomAlpha = 0.95f)
        {
            var top = Quiet(UI.Panel(b, dark, 0, 0, BW, 95, "ShadeTop"));
            top.sprite = Theme.Gradient(false, 0f, topAlpha);
            var bottom = Quiet(UI.Panel(b, dark, 0, 190, BW, BH - 190, "ShadeBottom"));
            bottom.sprite = Theme.Gradient(false, bottomAlpha, 0f);
        }

        /// <summary>Every legend, Obsidian or not: weapons in the middle, ATK and HP on crests in the bottom corners.</summary>
        static void PaintLegendFooter(RectTransform face, LegendCard legend, Color accent)
        {
            WeaponChips(face, legend, accent);

            Transform atk = Crest(face, 14, accent, new Color32(226, 112, 28, 255), 1);
            Texture2D sword = Art.Weapon(Weapon.Sword);
            if (sword != null) UI.Picture(atk, sword, 24, 6, 20, 20, cover: false);
            CrestNumber(atk, legend.Power, AtkNumberColor(legend, Color.white), 30);

            // The red drains from the top as the legend takes damage.
            float ratio = legend.BaseHealth > 0 ? Mathf.Clamp01((float)legend.CurrentHP / legend.BaseHealth) : 0;
            Transform hp = Crest(face, FW - 14 - CrestSize, accent, new Color32(224, 44, 70, 255), ratio);
            var heart = Quiet(UI.Panel(hp, Color.white, 24, 7, 20, 18, "Heart"));
            heart.sprite = Theme.Heart;
            bool hurt = legend.CurrentHP < legend.BaseHealth;
            CrestNumber(hp, legend.CurrentHP, HpNumberColor(legend, Color.white), hurt ? 26 : 30);
            if (hurt)
                Theme.AddOutline(Theme.Label(hp, "/" + legend.BaseHealth, 13, Color.white, 0, 49, CrestSize, 14, TextAnchor.MiddleCenter, display: true), 1, 0.7f);
        }

        const float CrestSize = 68;

        static Transform Crest(RectTransform face, float x, Color line, Color fill, float amount)
        {
            var edge = Quiet(UI.Panel(face, line, x, FH - 14 - CrestSize, CrestSize, CrestSize, "Crest"));
            edge.sprite = _crest ??= MakeCrest(false);
            var back = Quiet(UI.Panel(edge.transform, new Color(0.1f, 0.03f, 0.08f, 1), 3, 3, CrestSize - 6, CrestSize - 6, "Back"));
            back.sprite = _crest;
            var front = Quiet(UI.Panel(edge.transform, fill, 3, 3, CrestSize - 6, CrestSize - 6, "Fill"));
            front.sprite = _crestShaded ??= MakeCrest(true);
            front.type = Image.Type.Filled;
            front.fillMethod = Image.FillMethod.Vertical;
            front.fillOrigin = (int)Image.OriginVertical.Bottom;
            front.fillAmount = amount;
            return edge.transform;
        }

        static void CrestNumber(Transform crest, int value, Color color, int size)
        {
            var t = Theme.Label(crest, value.ToString(), size, color, 0, 24, CrestSize, 30, TextAnchor.MiddleCenter, display: true);
            Theme.AddOutline(t, 1.5f, 0.6f);
        }

        // ───────────── Sprites made at runtime ─────────────

        static Sprite ToSprite(Color32[] px, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100);
        }

        /// <summary>The whole card shape in bands of stone and colour, cut at hard diagonal edges.</summary>
        static Sprite MakeObsidianRim(Color[] c)
        {
            const int scale = 2, tw = (int)FW * scale, th = (int)FH * scale;
            var stops = new (float t, Color c)[]
            {
                (0, Stone), (0.2f, c[0]), (0.21f, Stone), (0.48f, c[2]), (0.49f, Stone), (0.62f, c[1]), (0.63f, Stone), (1, c[0]),
            };
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / scale, y = FH - (j + 0.5f) / scale; // texture rows go bottom-up
                float t = (x + y) / (FW + FH);
                int k = 0;
                while (k < stops.Length - 2 && t > stops[k + 1].t) k++;
                Color col = Color.Lerp(stops[k].c, stops[k + 1].c, (t - stops[k].t) / (stops[k + 1].t - stops[k].t));
                col.a = Mathf.Clamp01(0.5f - RoundedRectDistance(x, y, 0, 0, FW, FH, 22) * scale);
                px[j * tw + i] = col;
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The whole card shape, shading from top to bottom through a middle colour.</summary>
        static Sprite MakeVerticalRim(Color top, Color middle, float at, Color bottom)
        {
            const int scale = 2, tw = (int)FW * scale, th = (int)FH * scale;
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / scale, y = FH - (j + 0.5f) / scale, t = y / FH;
                Color col = t < at ? Color.Lerp(top, middle, t / at) : Color.Lerp(middle, bottom, (t - at) / (1 - at));
                col.a = Mathf.Clamp01(0.5f - RoundedRectDistance(x, y, 0, 0, FW, FH, 22) * scale);
                px[j * tw + i] = col;
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>Cosmic B's rim: dark blue, lighter at the bottom, with tiny stars in it.</summary>
        static Sprite MakeStarRim()
        {
            const int scale = 2, tw = (int)FW * scale, th = (int)FH * scale;
            Color top = new Color32(11, 16, 51, 255), bottom = new Color32(34, 42, 120, 255);
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / scale, y = FH - (j + 0.5f) / scale;
                Color col = Color.Lerp(top, bottom, y / FH);
                col.a = Mathf.Clamp01(0.5f - RoundedRectDistance(x, y, 0, 0, FW, FH, 22) * scale);
                px[j * tw + i] = col;
            }
            var rng = new System.Random(11);
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int s = 0; s < 150; s++)
            {
                // A spot in the band outside the body, on a side picked by its length.
                float along = Range(0, 2 * (FW + FH)), depth = Range(1, Pad - 1), x, y;
                if (along < FW) { x = along; y = depth; }
                else if (along < 2 * FW) { x = along - FW; y = FH - depth; }
                else if (along < 2 * FW + FH) { x = depth; y = along - 2 * FW; }
                else { x = FW - depth; y = along - 2 * FW - FH; }
                if (RoundedRectDistance(x, y, 0, 0, FW, FH, 22) > -1.5f) continue; // off the rounded corners
                float radius = Range(0.4f, 1.2f) * scale, bright = Range(0.4f, 1);
                int ci = (int)(x * scale), cj = (int)((FH - y) * scale);
                for (int dj = -3; dj <= 3; dj++)
                for (int di = -3; di <= 3; di++)
                {
                    int pi = ci + di, pj = cj + dj;
                    if (pi < 0 || pj < 0 || pi >= tw || pj >= th) continue;
                    float cover = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(di * di + dj * dj)) * bright;
                    Color32 old = px[pj * tw + pi];
                    Color mixed = Color.Lerp(old, Color.white, cover);
                    mixed.a = old.a / 255f;
                    px[pj * tw + pi] = mixed;
                }
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The Shadow face's vignette: clear around the legend, near black at the edges.</summary>
        static Sprite MakeShadowVignette()
        {
            const int tw = (int)BW, th = (int)BH;
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                // An ellipse 62% of the width and 52% of the height across, centred 40% down.
                float dx = ((i + 0.5f) / tw - 0.5f) / 0.62f, dy = (1 - (j + 0.5f) / th - 0.4f) / 0.52f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                // One smooth curve, with no corners in it: a corner shows as a ring.
                float a = 0.98f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.22f, 0.9f, d));
                a += (Dither(i, j) - 0.5f) / 255; // breaks up the steps between shades
                px[j * tw + i] = new Color32(5, 2, 12, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255), 0, 255));
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The Wild face's warmth: clear around the legend, dark brown at the edges.</summary>
        static Sprite MakeAuraShade()
        {
            const int tw = (int)BW, th = (int)BH;
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                // An ellipse 70% of the width and 60% of the height across, centred 46% across and 42% down.
                float dx = ((i + 0.5f) / tw - 0.46f) / 0.7f, dy = (1 - (j + 0.5f) / th - 0.42f) / 0.6f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = 0.55f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f, 1.1f, d));
                a += (Dither(i, j) - 0.5f) / 255; // breaks up the steps between shades
                px[j * tw + i] = new Color32(60, 20, 0, (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255), 0, 255));
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>Warm sun rays all the way round, faded out in the middle so the legend stays clear.</summary>
        static Sprite MakeAuraRays()
        {
            const int size = 512;
            var px = new Color32[size * size];
            for (int j = 0; j < size; j++)
            for (int i = 0; i < size; i++)
            {
                float dx = (i + 0.5f) / size - 0.5f, dy = (j + 0.5f) / size - 0.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy) * 2; // 0 in the middle, 1 at the edge
                float deg = Mathf.Repeat(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, 22); // one ray every 22 degrees
                float ray = Mathf.Clamp01(Mathf.Min(deg - 7, 14 - deg) / 2); // 9 to 12 degrees lit, 2 degree soft sides
                float mask = Mathf.Clamp01((r - 0.3f) / 0.35f) * Mathf.Clamp01((1 - r) / 0.05f); // clear for 120 px around the legend, full from 260 px
                px[j * size + i] = new Color32(255, 210, 140, (byte)Mathf.RoundToInt(0.22f * ray * mask * 255));
            }
            return ToSprite(px, size, size);
        }

        /// <summary>A fixed scatter between 0 and 1 for each pixel.</summary>
        static float Dither(int i, int j) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + j * 78.233f) * 43758.547f, 1);

        /// <summary>Dark blue towards the edges, clear around the art's subject.</summary>
        static Sprite MakeIceVignette()
        {
            const int tw = (int)BW, th = (int)BH;
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float dx = ((i + 0.5f) / tw - 0.55f) / 0.75f, dy = (1 - (j + 0.5f) / th - 0.36f) / 0.62f;
                float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.48f) / 0.64f) * 0.75f;
                px[j * tw + i] = new Color32(8, 34, 60, (byte)(a * 255));
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The pixels of a part of the art, at the given size.</summary>
        static Color32[] ReadArt(Texture2D art, Rect uv, int tw, int th)
        {
            RenderTexture previous = RenderTexture.active;
            RenderTexture rt = RenderTexture.GetTemporary(tw, th, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(art, rt, uv.size, uv.position);
            RenderTexture.active = rt;
            var copy = new Texture2D(tw, th, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect(0, 0, tw, th), 0, 0);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] px = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            return px;
        }

        /// <summary>The art, see-through at the corners and edges.</summary>
        static Sprite FadeEdges(string key, Texture2D art, Rect uv)
        {
            if (FadedArt.TryGetValue(key, out Sprite done) && done != null) return done;
            const int tw = (int)BW * 2, th = (int)BH * 2;
            Color32[] px = ReadArt(art, uv, tw, th);
            if (!CosmicBrightness.TryGetValue(key, out float bright)) bright = 1;
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float dx = Mathf.Abs((i + 0.5f) / 2 - BW / 2) / 152.5f, dy = Mathf.Abs(BH - (j + 0.5f) / 2 - 160) / 172.5f;
                float d = Mathf.Pow(dx * dx * dx + dy * dy * dy, 1 / 3f); // between an ellipse and a rectangle
                Color col = (Color)px[j * tw + i] * bright;
                col.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.68f, 1.02f, d));
                px[j * tw + i] = col;
            }
            return FadedArt[key] = ToSprite(px, tw, th);
        }

        /// <summary>A different colour glowing from each corner and side; <paramref name="turn"/> moves them around.</summary>
        static Sprite MakeRainbow(int turn)
        {
            const int tw = (int)BW / 2, th = (int)BH / 2;
            var at = new[] { new Vector2(0, 0.12f), new Vector2(0.5f, 0), new Vector2(1, 0.18f), new Vector2(1.04f, 0.58f), new Vector2(0.9f, 1), new Vector2(0.45f, 1.06f), new Vector2(0, 0.92f), new Vector2(-0.04f, 0.52f) };
            var colors = new Color[]
            {
                new Color32(255, 50, 170, 242), new Color32(255, 110, 90, 204), new Color32(70, 120, 255, 242), new Color32(30, 215, 255, 230),
                new Color32(60, 240, 190, 191), new Color32(120, 70, 255, 242), new Color32(255, 60, 220, 242), new Color32(255, 150, 80, 179),
            };
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / tw, y = 1 - (j + 0.5f) / th;
                Color sum = Color.clear; // premultiplied, the first glow on top
                for (int k = 0; k < at.Length; k++)
                {
                    float dx = (x - at[k].x) / 0.46f, dy = (y - at[k].y) / 0.36f;
                    Color col = colors[(k + turn) % colors.Length];
                    float a = col.a * Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy)) * (1 - sum.a);
                    sum += new Color(col.r * a, col.g * a, col.b * a, a);
                }
                px[j * tw + i] = sum.a > 0 ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear;
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The art in orange light, and its outlines as glowing lines.</summary>
        static (Sprite art, Sprite lines) ElectricArt(string key, Texture2D art, Rect uv)
        {
            if (Electric.TryGetValue(key, out (Sprite art, Sprite lines) done) && done.art != null && done.lines != null) return done;
            const int tw = (int)BW * 2, th = (int)BH * 2;
            Color32[] px = ReadArt(art, uv, tw, th);

            // Outlines: where the colour changes between neighbouring pixels of a slightly blurred copy.
            var edge = new float[tw * th];
            for (int channel = 0; channel < 3; channel++)
            {
                var v = new float[tw * th];
                for (int k = 0; k < v.Length; k++) v[k] = px[k][channel];
                v = BoxBlur(BoxBlur(v, tw, th, 1), tw, th, 1);
                for (int j = 1; j < th - 1; j++)
                for (int i = 1; i < tw - 1; i++)
                {
                    float min = 255, max = 0;
                    for (int dj = -1; dj <= 1; dj++)
                    for (int di = -1; di <= 1; di++)
                    {
                        float n = v[(j + dj) * tw + i + di];
                        if (n < min) min = n;
                        if (n > max) max = n;
                    }
                    edge[j * tw + i] = Mathf.Max(edge[j * tw + i], Mathf.Clamp01((max - min - 16) * 5 / 255));
                }
            }
            float[] glow = BoxBlur(BoxBlur(edge, tw, th, 5), tw, th, 5);
            Color hot = new Color32(255, 240, 215, 255), orange = new Color32(255, 130, 30, 255);
            var lines = new Color32[tw * th];
            for (int k = 0; k < lines.Length; k++)
            {
                float core = edge[k], around = Mathf.Clamp01(glow[k] * 1.3f) * (1 - core), a = core + around;
                Color col = a > 0 ? Color.Lerp(orange, hot, core / a) : orange;
                col.a = a;
                lines[k] = col;
            }

            // The art: darker and redder towards the edges, or only a little warmer where it keeps its own colour.
            bool keep = KeepColour.Contains(key);
            Color near = keep ? new Color32(255, 240, 215, 255) : new Color32(255, 232, 205, 255);
            Color far = keep ? new Color32(140, 80, 20, 255) : new Color32(122, 44, 10, 255);
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                Color p = px[j * tw + i];
                float dx = ((i + 0.5f) / tw - 0.5f) / 0.85f, dy = (1 - (j + 0.5f) / th - 0.38f) / 0.7f;
                p *= Color.Lerp(near, far, (Mathf.Sqrt(dx * dx + dy * dy) - 0.3f) / 0.7f);
                p.a = 1;
                px[j * tw + i] = p;
            }
            return Electric[key] = (ToSprite(px, tw, th), ToSprite(lines, tw, th));
        }

        /// <summary>Each value becomes the average of those within <paramref name="r"/> of it.</summary>
        static float[] BoxBlur(float[] v, int w, int h, int r)
        {
            var across = new float[v.Length];
            var result = new float[v.Length];
            float n = 2 * r + 1;
            for (int j = 0; j < h; j++)
            {
                float sum = 0;
                for (int i = -r; i <= r; i++) sum += v[j * w + Mathf.Clamp(i, 0, w - 1)];
                for (int i = 0; i < w; i++)
                {
                    across[j * w + i] = sum / n;
                    sum += v[j * w + Mathf.Min(i + r + 1, w - 1)] - v[j * w + Mathf.Max(i - r, 0)];
                }
            }
            for (int i = 0; i < w; i++)
            {
                float sum = 0;
                for (int j = -r; j <= r; j++) sum += across[Mathf.Clamp(j, 0, h - 1) * w + i];
                for (int j = 0; j < h; j++)
                {
                    result[j * w + i] = sum / n;
                    sum += across[Mathf.Min(j + r + 1, h - 1) * w + i] - across[Mathf.Max(j - r, 0) * w + i];
                }
            }
            return result;
        }

        /// <summary>A dark copy of the art in shades of one colour (white: grey), see-through around the middle.</summary>
        static Sprite Ash(string key, Texture2D art, Rect uv, float brightness, float contrast, Color tint)
        {
            if (Ashes.TryGetValue(key, out Sprite done) && done != null) return done;
            const int tw = (int)BW * 2, th = (int)BH * 2;
            Color32[] px = ReadArt(art, uv, tw, th);
            float tintGrey = 0.21f * tint.r + 0.72f * tint.g + 0.07f * tint.b;
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                Color32 p = px[j * tw + i];
                float grey = ((0.21f * p.r + 0.72f * p.g + 0.07f * p.b) / 255 * brightness - 0.5f) * contrast + 0.5f;
                float dx = ((i + 0.5f) / tw - 0.5f) / 0.62f, dy = (1 - (j + 0.5f) / th - 0.38f) / 0.48f;
                float a = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - 0.45f) / 0.4f);
                grey = Mathf.Clamp01(grey);
                Color col = grey < tintGrey ? tint * (grey / tintGrey) : Color.Lerp(tint, Color.white, (grey - tintGrey) / Mathf.Max(0.001f, 1 - tintGrey));
                col.a = a;
                px[j * tw + i] = col;
            }
            return Ashes[key] = ToSprite(px, tw, th);
        }

        /// <summary>Soft white beams of light (tinted as sun or moonlight) from the top right corner.</summary>
        static Sprite MakeSunbeams()
        {
            const int tw = (int)BW, th = (int)BH;
            var beams = new (float angle, float width, float strength)[] { (8, 16, 0.33f), (20, 28, 0.27f), (34, 18, 0.36f), (47, 30, 0.24f), (62, 20, 0.27f) };
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = i + 0.5f - 244, y = BH - (j + 0.5f) + 60; // from where the beams start, just above the card
                float clear = 1;
                foreach (var (angle, width, strength) in beams)
                {
                    float sin = Mathf.Sin(angle * Mathf.Deg2Rad), cos = Mathf.Cos(angle * Mathf.Deg2Rad);
                    float along = -sin * x + cos * y, off = (cos * x + sin * y) / (width * 0.55f);
                    clear *= 1 - strength * Mathf.Exp(-off * off) * Mathf.Clamp01(1 - along / 426);
                }
                float gx = (x + 18) / 254, gy = (y - 60) / 229; // a glow in the corner
                clear *= 1 - 0.18f * Mathf.Clamp01(1 - Mathf.Sqrt(gx * gx + gy * gy) / 0.75f);
                px[j * tw + i] = new Color32(255, 255, 255, (byte)((1 - clear) * 255));
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The light of a fire below the card.</summary>
        static Sprite MakeEmberGlow()
        {
            const int tw = (int)BW, th = (int)BH;
            var px = new Color32[tw * th];
            Color hot = new Color(1, 0.43f, 0.08f, 0.7f), warm = new Color(1, 0.22f, 0, 0.3f), none = new Color(1, 0.2f, 0, 0);
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float dx = (i + 0.5f) / tw - 0.5f, dy = (1.04f - (1 - (j + 0.5f) / th)) / 0.48f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                px[j * tw + i] = d < 0.5f ? Color.Lerp(hot, warm, d / 0.5f) : Color.Lerp(warm, none, (d - 0.5f) / 0.5f);
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The ground of a tarot card: violet rays from behind the ring, and a star in each corner.</summary>
        static Sprite MakeTarot()
        {
            const int scale = 2, tw = (int)BW * scale, th = (int)BH * scale;
            Color middle = new Color32(43, 26, 76, 255), outer = new Color32(13, 7, 25, 255), starColor = new Color32(217, 194, 255, 255);
            var stars = new[] { new Vector3(26, 88, 7), new Vector3(256, 82, 9), new Vector3(26, 230, 9), new Vector3(256, 230, 7) };
            const float step = Mathf.PI / 18;
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / scale, y = BH - (j + 0.5f) / scale;
                float dx = x - BW / 2, dy = y - TarotY, d = Mathf.Sqrt(dx * dx + dy * dy);
                Color col = Color.Lerp(middle, outer, d / 200);
                float angle = Mathf.Atan2(dy, dx), off = Mathf.Abs(angle - Mathf.Round(angle / step) * step) * d;
                col = Color.Lerp(col, TarotViolet, 0.45f * Mathf.Clamp01(1 - off * scale + 0.5f));
                foreach (Vector3 star in stars) // four points, pinched in between
                {
                    float sx = Mathf.Abs(x - star.x) / star.z, sy = Mathf.Abs(y - star.y) / star.z;
                    float edge = 1 - (Mathf.Sqrt(sx) + Mathf.Sqrt(sy));
                    col = Color.Lerp(col, starColor, Mathf.Clamp01(edge * 8 + 0.5f));
                }
                col.a = 1;
                px[j * tw + i] = col;
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>The whole card shape in violet, with a bright band across the middle.</summary>
        static Sprite MakeSpellRim()
        {
            Color deep = new Color32(42, 10, 74, 255);
            return MakeSlantedRim(new Vector2(0.5f, 0.866f), (0, deep), (0.45f, new Color32(160, 84, 232, 255)), (0.52f, SpellPink), (0.62f, new Color32(122, 53, 192, 255)), (1, deep));
        }

        /// <summary>The whole card shape, from moonlight at the top to dark green at the bottom.</summary>
        static Sprite MakeMoonRim() => MakeSlantedRim(new Vector2(-0.342f, 0.94f), (0, new Color32(232, 246, 255, 255)),
            (0.3f, new Color32(111, 192, 216, 255)), (0.7f, new Color32(31, 122, 90, 255)), (1, new Color32(12, 59, 38, 255)));

        /// <summary>The whole card shape in a gradient running along <paramref name="way"/> (y is down).</summary>
        static Sprite MakeSlantedRim(Vector2 way, params (float t, Color c)[] stops)
        {
            const int scale = 2, tw = (int)FW * scale, th = (int)FH * scale;
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / scale, y = FH - (j + 0.5f) / scale;
                float t = ((x - FW / 2) * way.x + (y - FH / 2) * way.y) / (FW * Mathf.Abs(way.x) + FH * Mathf.Abs(way.y)) + 0.5f;
                int k = 1;
                while (k < stops.Length - 1 && t > stops[k].t) k++;
                Color col = Color.Lerp(stops[k - 1].c, stops[k].c, Mathf.InverseLerp(stops[k - 1].t, stops[k].t, t));
                col.a = Mathf.Clamp01(0.5f - RoundedRectDistance(x, y, 0, 0, FW, FH, 22) * scale);
                px[j * tw + i] = col;
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>Violet light behind the spell circle.</summary>
        static Sprite MakeSpellBack()
        {
            const int tw = (int)BW, th = (int)BH;
            Color middle = new Color32(90, 36, 144, 255);
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float dx = i + 0.5f - BW / 2, dy = BH - (j + 0.5f) - TarotY;
                px[j * tw + i] = Color.Lerp(middle, SpellNight, Mathf.Sqrt(dx * dx + dy * dy) / 196);
            }
            return ToSprite(px, tw, th);
        }

        /// <summary>A magic circle in white lines: rings, a six-pointed star and a band of runes.</summary>
        static Sprite MakeSpellCircle()
        {
            const int scale = 2, n = (int)SpellSize * scale;
            const float c = SpellSize / 2, outer = 176, half = 0.75f;
            var alpha = new float[n * n];
            void Line(Vector2 p, Vector2 q)
            {
                int x0 = Mathf.Max(0, (int)((Mathf.Min(p.x, q.x) - 2) * scale)), x1 = Mathf.Min(n - 1, (int)((Mathf.Max(p.x, q.x) + 2) * scale));
                int y0 = Mathf.Max(0, (int)((Mathf.Min(p.y, q.y) - 2) * scale)), y1 = Mathf.Min(n - 1, (int)((Mathf.Max(p.y, q.y) + 2) * scale));
                Vector2 d = q - p;
                for (int j = y0; j <= y1; j++)
                for (int i = x0; i <= x1; i++)
                {
                    var at = new Vector2((i + 0.5f) / scale, (j + 0.5f) / scale);
                    float off = Vector2.Distance(at, p + d * Mathf.Clamp01(Vector2.Dot(at - p, d) / d.sqrMagnitude));
                    alpha[j * n + i] = Mathf.Max(alpha[j * n + i], Mathf.Clamp01((half - off) * scale + 0.5f));
                }
            }
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float d = Vector2.Distance(new Vector2((i + 0.5f) / scale, (j + 0.5f) / scale), new Vector2(c, c));
                float off = Mathf.Min(Mathf.Abs(d - 106), Mathf.Min(Mathf.Abs(d - 132), Mathf.Abs(d - outer)));
                alpha[j * n + i] = Mathf.Clamp01((half - off) * scale + 0.5f);
            }
            Vector2 Turn(Vector2 v, float degrees)
            {
                float a = -degrees * Mathf.Deg2Rad, sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                return new Vector2(c + v.x * cos - v.y * sin, c + v.x * sin + v.y * cos);
            }
            for (int k = 0; k < 6; k++) // two triangles
                Line(Turn(new Vector2(0, outer), k * 60), Turn(new Vector2(0, outer), k * 60 + 120));
            float[][] shapes = // strokes: x1, y1, x2, y2
            {
                new float[] { -4, 7, -4, -7, -4, 7, 4, 2, 4, 2, -4, -2 },
                new float[] { 0, 8, 0, -8, -5, 3, 0, 8, 0, 8, 5, 3 },
                new float[] { -4, 7, 4, -7, 4, 7, -4, -7 },
                new float[] { -4, -7, -4, 7, -4, 7, 4, 0, 4, 0, -4, -7 },
                new float[] { 0, 8, 5, 0, 5, 0, 0, -8, 0, -8, -5, 0, -5, 0, 0, 8 },
            };
            const string runes = "310114421343320124101112"; // which shape each rune is
            for (int k = 0; k < runes.Length; k++)
            {
                float[] shape = shapes[runes[k] - '0'];
                for (int m = 0; m < shape.Length; m += 4)
                    Line(Turn(new Vector2(shape[m], 119 + shape[m + 1]), k * 360f / runes.Length), Turn(new Vector2(shape[m + 2], 119 + shape[m + 3]), k * 360f / runes.Length));
            }
            var px = new Color32[n * n];
            for (int k = 0; k < px.Length; k++) px[k] = new Color(1, 1, 1, alpha[k]);
            return ToSprite(px, n, n);
        }

        static Sprite MakeDisc()
        {
            const int n = 512;
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
                px[j * n + i] = new Color(1, 1, 1, Mathf.Clamp01(0.5f - RoundedRectDistance(i + 0.5f, j + 0.5f, 0, 0, n, n, n / 2f)));
            return ToSprite(px, n, n);
        }

        /// <summary>A white ring with a glow around it.</summary>
        static Sprite MakeTarotRing()
        {
            const int n = (int)RingSize * 2;
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float dx = i + 0.5f - n / 2f, dy = j + 0.5f - n / 2f, d = Mathf.Sqrt(dx * dx + dy * dy) / 2;
                float line = Mathf.Clamp01(2.5f - Mathf.Abs(d - 93) * 2 + 0.5f);
                float glow = d > 93 ? Mathf.Clamp01(1 - (d - 93) / 33) : 0;
                px[j * n + i] = new Color(1, 1, 1, Mathf.Max(line, 0.45f * glow * glow));
            }
            return ToSprite(px, n, n);
        }

        /// <summary>A jittered grid of triangles, clear around the art's subject and solid towards the edges.</summary>
        static Sprite MakeFacets(Element element, bool cover)
        {
            const int scale = 2, tw = (int)BW * scale, th = (int)BH * scale, nx = 6, ny = 8;
            var rng = new System.Random(21 + (int)element * 2 + (cover ? 1 : 0)); // the same stone every time
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            Color[] colors = ObsidianColors(element);
            Vector2 subject = cover ? new Vector2(BW * 0.56f, 130) : new Vector2(BW / 2, 157);

            var p = new Vector2[nx + 1, ny + 1];
            for (int j = 0; j <= ny; j++)
            for (int i = 0; i <= nx; i++)
                p[i, j] = new Vector2(i * BW / nx + (i > 0 && i < nx ? Range(-18, 18) : 0), j * BH / ny + (j > 0 && j < ny ? Range(-18, 18) : 0));

            var px = new Color32[tw * th];
            Color edge = Color.Lerp(colors[2], Color.white, 0.4f);
            for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            for (int half = 0; half < 2; half++)
            {
                Vector2 a = p[i, j], b = half == 0 ? p[i + 1, j] : p[i + 1, j + 1], c = half == 0 ? p[i + 1, j + 1] : p[i, j + 1];
                float far = Mathf.Clamp01((((a + b + c) / 3 - subject).magnitude - 60) / 110);
                int pick = rng.Next(7);
                Color fill = pick < 3 ? Stone : pick < 6 ? colors[pick - 3] : Color.white;
                fill.a = far * (pick < 3 ? Range(0.55f, 0.85f) : Range(0.15f, 0.42f));
                edge.a = 0.12f + 0.4f * far;
                FillTriangle(px, tw, th, scale, a, b, c, fill, edge);
            }
            return ToSprite(px, tw, th);
        }

        static void FillTriangle(Color32[] px, int tw, int th, int scale, Vector2 a, Vector2 b, Vector2 c, Color fill, Color edge)
        {
            Vector2 min = Vector2.Min(a, Vector2.Min(b, c)), max = Vector2.Max(a, Vector2.Max(b, c));
            int x0 = Mathf.Max(0, (int)(min.x * scale)), x1 = Mathf.Min(tw - 1, (int)(max.x * scale));
            int y0 = Mathf.Max(0, (int)(min.y * scale)), y1 = Mathf.Min(th - 1, (int)(max.y * scale));
            for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var q = new Vector2((x + 0.5f) / scale, (y + 0.5f) / scale);
                float d = Mathf.Min(Inside(a, b, q), Mathf.Min(Inside(b, c, q), Inside(c, a, q)));
                if (d < 0) continue;
                float line = edge.a * Mathf.Clamp01(0.9f - d); // each neighbour draws its half of the shared line
                float alpha = line + fill.a * (1 - line);
                if (alpha <= 0) continue;
                Color o = (edge * line + fill * (fill.a * (1 - line))) / alpha;
                o.a = alpha;
                px[(th - 1 - y) * tw + x] = o;
            }
        }

        /// <summary>Distance from the line a-b, positive on the inside of a triangle wound like the ones in MakeFacets.</summary>
        static float Inside(Vector2 a, Vector2 b, Vector2 q)
        {
            Vector2 d = (b - a).normalized;
            return d.x * (q.y - a.y) - d.y * (q.x - a.x);
        }

        /// <summary>A shield-like crest: slightly rounded at the top, round at the bottom. Shaded: darker towards the bottom.</summary>
        static Sprite MakeCrest(bool shaded)
        {
            const int n = 136;
            var px = new Color32[n * n];
            for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                float x = i + 0.5f, y = n - j - 0.5f, r = y < n / 2f ? 32 : 67;
                float a = Mathf.Clamp01(0.5f - RoundedRectDistance(x, y, 0, 0, n, n, r));
                float v = shaded ? Mathf.Lerp(1f, 0.38f, y / n) : 1;
                px[j * n + i] = new Color(v, v, v, a);
            }
            return ToSprite(px, n, n);
        }

        /// <summary>A heavily blurred copy of small art: shrunk in halves on the GPU, then stretched with smooth filtering.</summary>
        static Texture2D Blur(string key, Texture2D art)
        {
            if (Blurred.TryGetValue(key, out Texture2D done) && done != null) return done;
            const int n = 8;
            RenderTexture previous = RenderTexture.active, rt = null;
            for (int size = 64; size >= n; size /= 2)
            {
                RenderTexture next = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                next.filterMode = FilterMode.Bilinear;
                Graphics.Blit(rt != null ? (Texture)rt : art, next);
                if (rt != null) RenderTexture.ReleaseTemporary(rt);
                rt = next;
            }
            var tex = new Texture2D(n, n, TextureFormat.RGB24, false) { name = "Blurred " + key, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, n, n), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(rt);
            return Blurred[key] = tex;
        }
    }

    /// <summary>Sweeps a streak of light across an Obsidian card every few seconds.</summary>
    public sealed class CardGleam : MonoBehaviour
    {
        const float Sweep = 1.3f;
        Image _streak;
        float _w, _h, _every, _at;

        public void Init(Image streak, float w, float h, float every, float at)
        {
            _every = every;
            _at = at;
            _streak = streak;
            _w = w;
            _h = h;
            streak.enabled = false;
            Update();
        }

        void Update()
        {
            if (_streak == null) return;
            // Shared clock: a card that is redrawn during a match carries on where it was.
            float t = Mathf.Repeat(Time.unscaledTime - _at, _every) / Sweep;
            bool on = t < 1;
            if (_streak.enabled != on) _streak.enabled = on;
            if (on) _streak.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-260, _w + 260, Mathf.SmoothStep(0, 1, t)), -_h / 2);
        }
    }

    /// <summary>Turns a spell circle slowly: once a minute, unless told otherwise.</summary>
    public sealed class CardSpin : MonoBehaviour
    {
        public float Seconds = 60;

        void Update() => transform.localRotation = Quaternion.Euler(0, 0, -360 * Mathf.Repeat(Time.unscaledTime, Seconds) / Seconds); // shared clock, like the gleam
    }

    /// <summary>A glow that slowly brightens and fades: once every 8 seconds.</summary>
    public sealed class CardBreathe : MonoBehaviour
    {
        Graphic _glow;
        float _alpha;

        void Awake()
        {
            _glow = GetComponent<Graphic>();
            _alpha = _glow.color.a;
        }

        void Update()
        {
            float t = Mathf.Repeat(Time.unscaledTime, 8) / 8; // shared clock, like the gleam
            Color c = _glow.color;
            c.a = _alpha * Mathf.Lerp(0.5f, 1, 0.5f - 0.5f * Mathf.Cos(t * 2 * Mathf.PI));
            _glow.color = c;
        }
    }

    /// <summary>Snow and gusts of wind blowing across a Blizzard card, all in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardSnow : MaskableGraphic
    {
        const int Flakes = 60, Gusts = 6, CalmFlakes = 30;

        /// <summary>Snow falling gently instead of blowing past.</summary>
        public bool Calm;

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var rng = new System.Random(5); // the same flakes every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float time = Time.unscaledTime;
            const float margin = 40;
            float w = r.width + 2 * margin, h = r.height + 2 * margin;
            if (Calm)
            {
                for (int i = 0; i < CalmFlakes; i++)
                {
                    float fall = Range(22, 45), sway = Range(0, 6.28f), size = Range(1.6f, 4.5f);
                    float x = Range(0, r.width) + Mathf.Sin(time * 0.5f + sway) * 12;
                    float y = Mathf.Repeat(Range(0, h) + time * fall, h) - margin;
                    Quad(vh, new Vector2(r.xMin + x, r.yMax - y), new Vector2(size, 0), new Vector2(0, size), new Color(1, 1, 1, Range(0.5f, 1f)));
                }
                return;
            }
            for (int i = 0; i < Flakes + Gusts; i++)
            {
                bool gust = i >= Flakes;
                float speed = gust ? Range(170, 240) : Range(18, 48);
                float x = Mathf.Repeat(Range(0, w) - time * speed, w) - margin;
                float y = Mathf.Repeat(Range(0, h) + time * speed * 0.66f, h) - margin;
                var centre = new Vector2(r.xMin + x, r.yMax - y);
                float size = gust ? 1.6f : Range(1.6f, 5f);
                var along = new Vector2(-0.835f, -0.55f) * (gust ? 22 : size); // down and to the left, like the wind
                Vector2 across = gust ? new Vector2(0.55f, -0.835f) * size : new Vector2(along.y, -along.x);
                Quad(vh, centre, along, across, new Color(1, 1, 1, gust ? 0.4f : Range(0.5f, 1f)));
            }
        }

        static void Quad(VertexHelper vh, Vector2 c, Vector2 a, Vector2 b, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c - a - b, color, new Vector2(0, 0));
            vh.AddVert(c - a + b, color, new Vector2(0, 1));
            vh.AddVert(c + a + b, color, new Vector2(1, 1));
            vh.AddVert(c + a - b, color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>Embers rising from the bottom of a Fire card, all in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardEmbers : MaskableGraphic
    {
        const int Embers = 34;
        static readonly Color[] Hot = { new Color32(255, 240, 176, 255), new Color32(255, 208, 96, 255), new Color32(255, 166, 43, 255), new Color32(255, 122, 26, 255) };

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var rng = new System.Random(6); // the same embers every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float time = Time.unscaledTime;
            for (int i = 0; i < Embers; i++)
            {
                float life = Range(10f, 20f), t = Mathf.Repeat(time / life + Range(0, 1), 1);
                float across = Range(-1, 1); // more at the sides than in front of the art's subject
                float x = r.center.x + Mathf.Sign(across) * Mathf.Pow(Mathf.Abs(across), 0.6f) * r.width / 2;
                float sway = Range(6, 18), phase = Range(0, 6.28f), turns = Range(5, 9);
                var centre = new Vector2(x + Mathf.Sin(phase + t * turns) * sway, r.yMin - 15 + t * (r.height + 20));
                float big = Range(0, 1), size = Mathf.Lerp(4.5f, 9, big * big) * Mathf.Lerp(1, 0.4f, t);
                Color color = Hot[rng.Next(Hot.Length)];
                float alpha = Mathf.Clamp01(t / 0.08f) * Mathf.Clamp01((1 - t) / 0.3f) * (0.85f + 0.15f * Mathf.Sin(time * 3 + phase));
                Quad(vh, centre, size * 2.4f, new Color(1, 0.35f, 0.05f, 0.5f * alpha));
                color.a = alpha;
                Quad(vh, centre, size, color);
                Quad(vh, centre, size * 0.6f, color); // the soft dot twice: a solid core
            }
        }

        static void Quad(VertexHelper vh, Vector2 c, float s, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c + new Vector2(-s, -s), color, new Vector2(0, 0));
            vh.AddVert(c + new Vector2(-s, s), color, new Vector2(0, 1));
            vh.AddVert(c + new Vector2(s, s), color, new Vector2(1, 1));
            vh.AddVert(c + new Vector2(s, -s), color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>The sun over a forest card: hidden most of the time, out for a few seconds in every cycle.</summary>
    public sealed class CardSun : MonoBehaviour
    {
        public const float Every = 20, GleamAt = 16.5f;
        const float Rise = 12, Out = 14, Set = 16.5f, Gone = 18.5f;
        Image _moss, _beams;
        float _shown = -1;

        /// <summary>How much the sun shines now, 0 to 1. Shared clock, like the gleam.</summary>
        public static float Shine
        {
            get
            {
                float t = Mathf.Repeat(Time.unscaledTime, Every);
                return Mathf.SmoothStep(0, 1, t < Set ? Mathf.InverseLerp(Rise, Out, t) : Mathf.InverseLerp(Gone, Set, t));
            }
        }

        public void Init(Image moss, Image beams)
        {
            _moss = moss;
            _beams = beams;
            Update();
        }

        void Update()
        {
            if (_moss == null) return;
            float shine = Shine;
            if (shine == _shown) return;
            _shown = shine;
            _moss.color = new Color(1, 1, 1, Mathf.Lerp(1, 0.15f, shine));
            _beams.color = new Color(CardArt.SunColor.r, CardArt.SunColor.g, CardArt.SunColor.b, shine);
        }
    }

    /// <summary>Moonbeams that slowly brighten and dim.</summary>
    public sealed class CardMoon : MonoBehaviour
    {
        Image _beams;

        void Update()
        {
            if (_beams == null) _beams = GetComponent<Image>();
            Color c = CardArt.MoonColor;
            c.a = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 0.9f);
            _beams.color = c;
        }
    }

    /// <summary>Fireflies drifting and blinking on a forest card, all in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardFireflies : MaskableGraphic
    {
        const int Flies = 20;

        /// <summary>Whether they stop glowing while <see cref="CardSun"/> is out.</summary>
        public bool HideFromSun;

        /// <summary>Fewer of them, and pale blue.</summary>
        public bool Moonlit;

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float glow = HideFromSun ? 1 - CardSun.Shine : 1;
            if (glow <= 0) return;
            Rect r = rectTransform.rect;
            var rng = new System.Random(9); // the same fireflies every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float time = Time.unscaledTime;
            for (int i = 0; i < (Moonlit ? 14 : Flies); i++)
            {
                var home = new Vector2(r.xMin + Range(4, r.width - 4), r.yMin + Range(10, r.height - 70));
                float speed = Range(0.25f, 0.5f), phase = Range(0, 6.28f), size = Range(4, 7.5f);
                Vector2 centre = home + new Vector2(Mathf.Sin(time * speed + phase) * 16, Mathf.Sin(time * speed * 1.7f + phase * 2) * 12);
                float alpha = glow * Mathf.Lerp(0.12f, 1, Mathf.Clamp01(0.5f + 0.8f * Mathf.Sin(time * Range(0.7f, 1.3f) + phase)));
                Quad(vh, centre, size * 2.4f, Moonlit ? new Color(0.5f, 0.85f, 1, 0.45f * alpha) : new Color(0.55f, 0.95f, 0.25f, 0.45f * alpha));
                Quad(vh, centre, size, Moonlit ? new Color(0.78f, 0.96f, 1, alpha) : new Color(0.85f, 1, 0.55f, alpha));
                Quad(vh, centre, size * 0.55f, new Color(1, 1, 0.85f, alpha));
            }
        }

        static void Quad(VertexHelper vh, Vector2 c, float s, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c + new Vector2(-s, -s), color, new Vector2(0, 0));
            vh.AddVert(c + new Vector2(-s, s), color, new Vector2(0, 1));
            vh.AddVert(c + new Vector2(s, s), color, new Vector2(1, 1));
            vh.AddVert(c + new Vector2(s, -s), color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>The glowing outlines of an electric card: always faintly lit, with a surge rolling down through them.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardSurge : MaskableGraphic
    {
        const float Every = 6, Rest = 0.35f;
        const int Rows = 24;

        public Texture Lines;

        public override Texture mainTexture => Lines != null ? Lines : base.mainTexture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float surge = Mathf.Repeat(Time.unscaledTime, Every) / Every * 3 - 1; // from above the card to below it, and a rest
            for (int k = 0; k <= Rows; k++)
            {
                float t = (float)k / Rows, y = Mathf.Lerp(r.yMax, r.yMin, t);
                float lit = Mathf.Clamp01((0.4f - Mathf.Abs(t - surge)) / 0.36f);
                Color col = Color.Lerp(new Color(1, 0.72f, 0.4f, Rest), Color.white, lit);
                vh.AddVert(new Vector2(r.xMin, y), col, new Vector2(0, 1 - t));
                vh.AddVert(new Vector2(r.xMax, y), col, new Vector2(1, 1 - t));
                if (k == 0) continue;
                int n = 2 * k;
                vh.AddTriangle(n - 2, n - 1, n + 1);
                vh.AddTriangle(n - 2, n + 1, n);
            }
        }
    }

    /// <summary>The lightning around an electric card: a glow that hums, a thin jagged line, and current running along it.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardCharge : MaskableGraphic
    {
        public enum Part { Glow, Line, Current }

        const float Step = 6, Gap = 260, Pulse = 70, Speed = 74; // the current: a pulse in every gap, in design units (a second)
        static readonly Color GlowColor = new Color32(255, 138, 36, 105), LineColor = new Color32(255, 176, 90, 205), Hot = new Color32(255, 246, 230, 255);

        /// <summary>Jagged loops, in design units from the top left: the card, its type and its text.</summary>
        static readonly Vector2[][] Loops = MakeLoops(2.2f), SmoothLoops = MakeLoops(0);

        static Vector2[][] MakeLoops(float jag) => new[] { Loop(4.5f, 4.5f, 291, 391, 18, 1, jag), Loop(45, 254, 210, 30, 14, 2, jag), Loop(18, 294, 264, 92, 10, 3, jag) };

        public Part Layer;

        public override Texture mainTexture => Theme.Soft.texture;

        void Update()
        {
            if (Layer == Part.Glow) canvasRenderer.SetAlpha(0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 1.57f)); // without remaking the mesh
            else if (Layer == Part.Current) SetVerticesDirty();
        }

        /// <summary>A rectangle with its corners cut off and its sides jagged.</summary>
        static Vector2[] Loop(float x, float y, float w, float h, float cut, int seed, float jag)
        {
            var rng = new System.Random(seed);
            float Jag() => ((float)rng.NextDouble() * 2 - 1) * jag;
            var corners = new[]
            {
                new Vector2(x + cut, y), new Vector2(x + w - cut, y), new Vector2(x + w, y + cut), new Vector2(x + w, y + h - cut),
                new Vector2(x + w - cut, y + h), new Vector2(x + cut, y + h), new Vector2(x, y + h - cut), new Vector2(x, y + cut),
            };
            var points = new System.Collections.Generic.List<Vector2>();
            for (int k = 0; k < corners.Length; k++)
            {
                Vector2 a = corners[k], b = corners[(k + 1) % corners.Length];
                int n = Mathf.Max(1, Mathf.RoundToInt((b - a).magnitude / Step));
                for (int i = 0; i < n; i++) points.Add(Vector2.Lerp(a, b, (float)i / n) + new Vector2(Jag(), Jag()));
            }
            return points.ToArray();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 At(Vector2 p) => new Vector2(r.xMin + p.x, r.yMax - p.y);
            foreach (Vector2[] loop in Layer == Part.Glow ? SmoothLoops : Loops)
            {
                float around = 0, length = 0;
                for (int k = 0; k < loop.Length; k++) length += (loop[(k + 1) % loop.Length] - loop[k]).magnitude;
                float gap = length / Mathf.Max(1, Mathf.Round(length / Gap)); // a whole number of pulses
                // The direction across the line at each point, so that neighbouring segments share their corners.
                var across = new Vector2[loop.Length];
                for (int k = 0; k < loop.Length; k++)
                {
                    Vector2 along = At(loop[(k + 1) % loop.Length]) - At(loop[(k + loop.Length - 1) % loop.Length]);
                    across[k] = new Vector2(-along.y, along.x).normalized;
                }
                for (int k = 0; k < loop.Length; k++)
                {
                    int next = (k + 1) % loop.Length;
                    Vector2 a = At(loop[k]), b = At(loop[next]), sideA = across[k], sideB = across[next];
                    float middle = around + (b - a).magnitude / 2;
                    around += (b - a).magnitude;
                    if (Layer == Part.Glow) Segment(vh, a, b, sideA, sideB, 7, GlowColor);
                    else if (Layer == Part.Line) Segment(vh, a, b, sideA, sideB, 1.8f, LineColor);
                    else
                    {
                        float t = Mathf.Repeat(middle - Time.unscaledTime * Speed, gap);
                        if (t > Pulse) continue;
                        float lit = Mathf.Clamp01(Mathf.Min(t, Pulse - t) / 12); // soft ends
                        Color glow = GlowColor, hot = Hot;
                        glow.a *= lit;
                        hot.a *= lit;
                        Segment(vh, a, b, sideA, sideB, 6, glow);
                        Segment(vh, a, b, sideA, sideB, 2.4f, hot);
                    }
                }
            }
            if (Layer != Part.Glow) return;
            Vector2 cost = At(new Vector2(44, 44));
            Vector2 Out(int k) => new Vector2(Mathf.Cos(k * Mathf.PI / 18), Mathf.Sin(k * Mathf.PI / 18));
            for (int k = 0; k < 36; k++) Segment(vh, cost + Out(k) * 34, cost + Out(k + 1) * 34, Out(k), Out(k + 1), 8, GlowColor);
        }

        /// <summary>A line whose sides fade out: a strip through the middle of the soft glow.</summary>
        static void Segment(VertexHelper vh, Vector2 a, Vector2 b, Vector2 sideA, Vector2 sideB, float halfWidth, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a - sideA * halfWidth, color, new Vector2(0.5f, 0));
            vh.AddVert(a + sideA * halfWidth, color, new Vector2(0.5f, 1));
            vh.AddVert(b + sideB * halfWidth, color, new Vector2(0.5f, 1));
            vh.AddVert(b - sideB * halfWidth, color, new Vector2(0.5f, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>Moves the space behind a cosmic card: the rainbow changes colour, the clouds drift and the galaxy turns.</summary>
    public sealed class CardSky : MonoBehaviour
    {
        const float RainbowEvery = 18, CloudsEvery = 10, DriftEvery = 11, TurnEvery = 150;

        public Graphic[] RainbowsBehind, RainbowsInFront, Clouds, Stars;
        public RectTransform Galaxy;
        Vector2[] _home;

        void Update() => Show();

        public void Show()
        {
            float time = Time.unscaledTime; // shared clock, like the gleam
            _home ??= System.Array.ConvertAll(Clouds, c => c.rectTransform.anchoredPosition);
            for (int k = 0; k < 2; k++)
            {
                float rainbow = Wave(time / RainbowEvery + k * 0.5f);
                Fade(RainbowsBehind[k], 0.6f * rainbow);
                Fade(RainbowsInFront[k], 0.15f * rainbow);
                Fade(Clouds[k], Wave(time / CloudsEvery + k * 0.5f));
                float drift = 2 * Wave(time / DriftEvery + k * 0.45f) - 1;
                Clouds[k].rectTransform.localScale = new Vector3(1.12f, 1.12f, 1);
                Clouds[k].rectTransform.anchoredPosition = _home[k] + new Vector2(-9, -7) * drift;
            }
            for (int k = 0; k < Stars.Length; k++) Fade(Stars[k], 0.15f + 0.85f * Wave(time / (3 + 0.7f * k) + 0.3f * k));
            Galaxy.localRotation = Quaternion.Euler(0, 0, -360 * Mathf.Repeat(time / TurnEvery, 1));
        }

        /// <summary>1, down to 0 and back once every 1.</summary>
        static float Wave(float t) => 0.5f + 0.5f * Mathf.Cos(Mathf.Repeat(t, 1) * 2 * Mathf.PI);

        static void Fade(Graphic g, float alpha) => g.canvasRenderer.SetAlpha(alpha); // without remaking its mesh
    }

    /// <summary>Smoke drifting over the edges of a Magic legend, thin in the middle: two layers in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardSmoke : MaskableGraphic
    {
        const int Columns = 12, Rows = 16;

        public override Texture mainTexture => CardArt.Smoke;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            float time = Time.unscaledTime; // shared clock, like the gleam
            Layer(vh, new Vector2(0.9f, 1.2f), new Vector2(time / 47, -time / 31), new Color(0.5f, 0.16f, 0.95f, 0.9f));
            Layer(vh, new Vector2(0.75f, 1f), new Vector2(0.4f - time / 37, 0.2f - time / 23), new Color(0.95f, 0.45f, 1, 0.8f));
        }

        void Layer(VertexHelper vh, Vector2 tiles, Vector2 offset, Color tint)
        {
            Rect r = rectTransform.rect;
            offset = new Vector2(Mathf.Repeat(offset.x, 1), Mathf.Repeat(offset.y, 1));
            int first = vh.currentVertCount;
            for (int j = 0; j <= Rows; j++)
            for (int i = 0; i <= Columns; i++)
            {
                float x = (float)i / Columns, y = (float)j / Rows; // y up
                float away = new Vector2((x - 0.48f) / 0.47f, (y - 0.63f) / 0.42f).magnitude;
                Color col = tint;
                col.a *= Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.55f, 1.1f, away)); // clear over the legend
                vh.AddVert(new Vector3(r.xMin + x * r.width, r.yMin + y * r.height), col, new Vector2(x * tiles.x + offset.x, y * tiles.y + offset.y));
            }
            for (int j = 0; j < Rows; j++)
            for (int i = 0; i < Columns; i++)
            {
                int n = first + j * (Columns + 1) + i, up = n + Columns + 1;
                vh.AddTriangle(n, up, up + 1);
                vh.AddTriangle(n, up + 1, n + 1);
            }
        }
    }

    /// <summary>Stars on a cosmic card, all in one mesh: drifting outward with a shooting star now and then, or twinkling around the edges.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardStars : MaskableGraphic
    {
        const int Drifting = 36, Twinkling = 9;
        static readonly Color[] Tints = { Color.white, new Color32(207, 214, 255, 255), new Color32(255, 233, 176, 255) };

        public bool Twinkle;
        public Color[] Colors = Tints;
        public int Count = Twinkling;

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var rng = new System.Random(Twinkle ? 7 : 3); // the same stars every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float time = Time.unscaledTime;
            if (Twinkle)
            {
                for (int i = 0; i < Count; )
                {
                    float x = Range(6, r.width - 6), y = Range(60, r.height - 6);
                    if (new Vector2((x - r.width / 2) / 100, (y - 150) / 115).sqrMagnitude < 1) continue; // not over the legend
                    float size = Range(7, 13), lit = 0.5f + 0.5f * Mathf.Sin(time * Range(1.7f, 3.2f) + Range(0, 6.28f));
                    Color col = Colors[rng.Next(Colors.Length)];
                    col.a = lit;
                    var centre = new Vector2(r.xMin + x, r.yMax - y);
                    size *= 0.3f + 0.7f * lit;
                    Quad(vh, centre, new Vector2(size, 0), new Vector2(0, size * 0.2f), col);
                    Quad(vh, centre, new Vector2(size * 0.2f, 0), new Vector2(0, size), col);
                    Quad(vh, centre, new Vector2(size * 0.4f, 0), new Vector2(0, size * 0.4f), col);
                    i++;
                }
                return;
            }
            var middle = new Vector2(r.center.x, r.yMax - 150);
            for (int i = 0; i < Drifting; i++)
            {
                float angle = Range(0, 6.28f), t = Mathf.Repeat(Range(0, 1) + time / Range(7, 12), 1), size = Range(2.2f, 4.5f) * Mathf.Lerp(0.3f, 1.5f, t);
                Vector2 centre = middle + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Mathf.Lerp(88, 255, t);
                float alpha = Mathf.Clamp01(Mathf.Min(t / 0.25f, (1 - t) / 0.15f));
                Quad(vh, centre, new Vector2(size * 2, 0), new Vector2(0, size * 2), new Color(0.75f, 0.7f, 1, alpha * 0.45f));
                Quad(vh, centre, new Vector2(size, 0), new Vector2(0, size), new Color(1, 1, 1, alpha));
            }
            for (int i = 0; i < 2; i++) // shooting stars, down to the left
            {
                float t = Mathf.Repeat(time + i * 7, 9 + 4 * i) / 1.3f;
                if (t >= 1) continue;
                var way = new Vector2(-0.81f, -0.59f);
                Vector2 centre = new Vector2(r.xMin + 290 - 40 * i, r.yMax - 40 - 30 * i) + way * Mathf.Lerp(-60, 430, t);
                Quad(vh, centre, way * 42, new Vector2(-way.y, way.x) * 2.2f, new Color(0.9f, 0.92f, 1, Mathf.Clamp01(Mathf.Min(t, 1 - t) * 5)));
            }
        }

        static void Quad(VertexHelper vh, Vector2 c, Vector2 a, Vector2 b, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c - a - b, color, new Vector2(0, 0));
            vh.AddVert(c - a + b, color, new Vector2(0, 1));
            vh.AddVert(c + a + b, color, new Vector2(1, 1));
            vh.AddVert(c + a - b, color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>
    /// Cosmic B's shooting stars: five slow ones, one at a time, each from its own side of the card. Each takes 11 seconds
    /// to cross, and the next starts 12 seconds after the last, so the whole round takes a minute.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardShootingStars : MaskableGraphic
    {
        const float Slot = 12, Cross = 11, Travel = 430;
        static readonly Color Tail = new Color32(160, 190, 255, 255);

        // Where each starts (from the top left of the body) and which way it goes (degrees, clockwise from right), tail length and width.
        static readonly (float x, float y, float angle, float length, float width)[] Stars =
        {
            (292, 60, 148, 60, 2.6f), // from the top right, down to the left
            (-12, 300, -28, 56, 2.4f), // from the bottom left, up to the right
            (170, -12, 104, 54, 2.3f), // from the top, almost straight down
            (294, 240, 196, 48, 2.0f), // from the right, to the left
            (-12, 30, 32, 52, 2.2f), // from the top left, down to the right
        };

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            float time = Mathf.Repeat(Time.unscaledTime, Slot * Stars.Length); // shared clock, like the gleam
            int i = (int)(time / Slot);
            float t = (time - i * Slot) / Cross;
            if (t >= 1) return;
            var s = Stars[i];
            float alpha = 0.9f * (t < 0.15f ? t / 0.15f : t > 0.7f ? (1 - t) / 0.3f : 1);
            float rad = s.angle * Mathf.Deg2Rad;
            var way = new Vector2(Mathf.Cos(rad), -Mathf.Sin(rad)); // y up
            var side = new Vector2(-way.y, way.x);
            Vector2 head = new Vector2(r.xMin + s.x, r.yMax - s.y) + way * (Mathf.Lerp(-(s.length + 20), Travel, t) + s.length);
            Vector2 end = head - way * s.length;

            // The tail: clear at its end, blue, then white at the head; soft across its width.
            Color clear = Tail, blue = Tail, white = Color.white;
            clear.a = 0;
            blue.a = 0.8f * alpha;
            white.a = alpha;
            Vector2 mid = Vector2.Lerp(end, head, 0.65f);
            float half = s.width * 1.5f; // the soft texture fades at its edges, so draw it wider
            int n = vh.currentVertCount;
            foreach ((Vector2 at, Color col) in new[] { (end, clear), (mid, blue), (head, white) })
            {
                vh.AddVert(at - side * half, col, new Vector2(0.5f, 0));
                vh.AddVert(at + side * half, col, new Vector2(0.5f, 1));
            }
            for (int k = 0; k < 2; k++)
            {
                int a = n + 2 * k;
                vh.AddTriangle(a, a + 1, a + 3);
                vh.AddTriangle(a, a + 3, a + 2);
            }

            // The head: a blue glow round a white dot.
            Color glow = new Color(Tail.r, Tail.g, Tail.b, 0.9f * alpha);
            Quad(vh, head, new Vector2(s.width * 5, 0), new Vector2(0, s.width * 5), glow);
            Quad(vh, head, new Vector2(s.width * 1.6f, 0), new Vector2(0, s.width * 1.6f), white);
        }

        static void Quad(VertexHelper vh, Vector2 c, Vector2 a, Vector2 b, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c - a - b, color, new Vector2(0, 0));
            vh.AddVert(c - a + b, color, new Vector2(0, 1));
            vh.AddVert(c + a + b, color, new Vector2(1, 1));
            vh.AddVert(c + a - b, color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>Violet sparks rising slowly up the sides of a Shadow legend, all in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardMotes : MaskableGraphic
    {
        const int Count = 14;
        static readonly Color Core = new Color32(201, 162, 255, 255), Glow = new Color(0.59f, 0.35f, 1, 0.7f);

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var rng = new System.Random(4); // the same sparks every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float time = Time.unscaledTime;
            for (int i = 0; i < Count; i++)
            {
                float x = rng.Next(2) == 0 ? Range(4, 60) : Range(222, 278); // near the sides, off the legend
                float every = Range(8.75f, 15f), t = Mathf.Repeat(time / every + Range(0, 1), 1);
                float y = Range(200, 380) - 200 * t, size = Range(2, 4);
                float alpha = t < 0.2f ? t / 0.2f : t > 0.7f ? (1 - t) / 0.3f : 1;
                var centre = new Vector2(r.xMin + x, r.yMax - y);
                Color glow = Glow, core = Core;
                glow.a *= alpha;
                core.a = alpha;
                Quad(vh, centre, size + 8, glow);
                Quad(vh, centre, size * 0.9f, core);
            }
        }

        static void Quad(VertexHelper vh, Vector2 c, float half, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c + new Vector2(-half, -half), color, new Vector2(0, 0));
            vh.AddVert(c + new Vector2(-half, half), color, new Vector2(0, 1));
            vh.AddVert(c + new Vector2(half, half), color, new Vector2(1, 1));
            vh.AddVert(c + new Vector2(half, -half), color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }

    /// <summary>Soft orange flames rising slowly up both sides of a Wild legend, all in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CardAura : MaskableGraphic
    {
        const int PerSide = 9;
        static readonly Color Outer = new Color(1, 0.47f, 0.12f, 0.5f), Core = new Color(1, 0.78f, 0.35f, 0.85f);

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var rng = new System.Random(11); // the same flames every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            float time = Time.unscaledTime;
            for (int i = 0; i < 2 * PerSide; i++)
            {
                bool left = i < PerSide;
                float w = Range(40, 70), every = Range(12.5f, 17.5f), start = Range(0, 1), inset = Range(-30, 0);
                float t = Mathf.Repeat(time / every + start, 1), rise = Mathf.SmoothStep(0, 1, t);
                float alpha = t < 0.2f ? t / 0.2f : (1 - t) / 0.8f;
                float scale = Mathf.Lerp(1, 0.4f, rise), h = w * 1.8f;
                float x = left ? r.xMin + inset + w / 2 : r.xMax - inset - w / 2;
                var centre = new Vector2(x, r.yMin - 40 + h * 0.5f + 330 * rise);
                Color outer = Outer, core = Core;
                outer.a *= alpha;
                core.a *= alpha;
                Quad(vh, centre, w * 0.6f * scale, h * 0.6f * scale, outer);
                Quad(vh, centre - new Vector2(0, h * 0.1f * scale), w * 0.3f * scale, h * 0.3f * scale, core);
            }
        }

        static void Quad(VertexHelper vh, Vector2 c, float hw, float hh, Color color)
        {
            int n = vh.currentVertCount;
            vh.AddVert(c + new Vector2(-hw, -hh), color, new Vector2(0, 0));
            vh.AddVert(c + new Vector2(-hw, hh), color, new Vector2(0, 1));
            vh.AddVert(c + new Vector2(hw, hh), color, new Vector2(1, 1));
            vh.AddVert(c + new Vector2(hw, -hh), color, new Vector2(1, 0));
            vh.AddTriangle(n, n + 1, n + 2);
            vh.AddTriangle(n, n + 2, n + 3);
        }
    }
}
