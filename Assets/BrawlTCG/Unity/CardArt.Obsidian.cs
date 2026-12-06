using System.Collections.Generic;
using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// The Obsidian face, for cards that cost <see cref="ObsidianMinCost"/> or more: the art fills the card under cut
    /// black stone whose facets catch the element's colours, a gleam sweeps across, and legends have corner stat crests.
    /// </summary>
    public static partial class CardArt
    {
        /// <summary>The cost of the cheapest Obsidian cards.</summary>
        public const int ObsidianMinCost = 8;

        const float Pad = 9, BW = FW - 2 * Pad, BH = FH - 2 * Pad; // the body inside the rim
        static readonly Color Stone = new Color32(5, 2, 8, 255);

        /// <summary>Where the subject sits across wide art (0 left, 1 right), for art whose subject isn't in the middle.</summary>
        static readonly Dictionary<string, float> ArtFocus = new Dictionary<string, float> { ["FinalFormPetra"] = 0.64f };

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
            _crest = _crestShaded = null;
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
            Theme.RoundedPanel(face, Stone, 0, 0, FW, FH, 22, "Frame"); // receives pointer events
            var rim = Quiet(UI.Panel(face, Color.white, 0, 0, FW, FH, "ObsidianRim"));
            if (!ObsidianRims.TryGetValue(card.Element, out Sprite rimSprite))
                ObsidianRims[card.Element] = rimSprite = MakeObsidianRim(ObsidianColors(card.Element));
            rim.sprite = rimSprite;

            var body = Quiet(Theme.RoundedPanel(face, Stone, Pad, Pad, BW, BH, 14, "Body"));
            body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Transform b = body.transform;
            Texture2D art = Art.Get(card.Art);
            if (cover)
            {
                RawImage picture = UI.Picture(b, art, 0, 0, BW, BH, cover: true);
                if (art != null && ArtFocus.TryGetValue(card.Art, out float focus))
                {
                    Rect uv = picture.uvRect;
                    picture.uvRect = new Rect((1 - uv.width) * focus, uv.y, uv.width, uv.height);
                }
                picture.color *= new Color(0.82f, 0.8f, 0.86f, 1);
            }
            else if (art != null) // small icon art: a blurred copy fills the card behind it
                UI.Picture(b, Blur(card.Art, art), 0, 0, BW, BH, cover: true).color = new Color(0.6f, 0.6f, 0.6f, 1);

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

            // The gleam has its own canvas, so moving it doesn't rebuild the canvas of the whole screen.
            var gleam = UI.Place(UI.Rect("Gleam", b), 0, 0, BW, BH);
            gleam.gameObject.AddComponent<Canvas>();
            var streak = Quiet(UI.Panel(gleam, new Color(1, 1, 1, 0.75f), 0, 0, 120, BH * 1.7f, "Streak"));
            streak.sprite = Theme.Soft;
            streak.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            streak.rectTransform.localRotation = Quaternion.Euler(0, 0, -25);
            gleam.gameObject.AddComponent<CardGleam>().Init(streak, BW, BH);

            // Dark top and bottom, so the name and the footer stay readable.
            var top = Quiet(UI.Panel(b, Stone, 0, 0, BW, 95, "ShadeTop"));
            top.sprite = Theme.Gradient(false, 0f, 0.75f);
            var bottom = Quiet(UI.Panel(b, Stone, 0, 190, BW, BH - 190, "ShadeBottom"));
            bottom.sprite = Theme.Gradient(false, 0.95f, 0f);
            PaintStatusBadges(face, card);
        }

        /// <summary>Weapons and attacks in the middle, ATK and HP on crests in the bottom corners.</summary>
        static void PaintObsidianFooter(RectTransform face, LegendCard legend, Color accent, bool detailed)
        {
            WeaponChipsAndAttacks(face, legend, accent, detailed, 38, 290, 50, 292, new Rect(86, 342, FW - 172, 36));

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
        const float Every = 4f, Sweep = 1.3f;
        Image _streak;
        float _w, _h;

        public void Init(Image streak, float w, float h)
        {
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
            float t = Mathf.Repeat(Time.unscaledTime, Every) / Sweep;
            bool on = t < 1;
            if (_streak.enabled != on) _streak.enabled = on;
            if (on) _streak.rectTransform.anchoredPosition = new Vector2(Mathf.Lerp(-260, _w + 260, Mathf.SmoothStep(0, 1, t)), -_h / 2);
        }
    }
}
