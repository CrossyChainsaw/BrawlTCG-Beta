using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>The Essence card: the game's butterfly glowing in a neon frame, without a cost, type or text box.</summary>
    public static partial class CardArt
    {
        const float NeonMargin = 14; // how far the neon's glow reaches outside the card
        static Sprite _essenceBack, _neon;

        // No domain reload on Play: forget the sprites made at runtime so they are made again.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetEssence() => _essenceBack = _neon = null;

        static void PaintEssence(RectTransform face)
        {
            Theme.RoundedPanel(face, new Color32(18, 2, 28, 255), 0, 0, FW, FH, 22, "Frame"); // receives pointer events
            var body = Quiet(Theme.RoundedPanel(face, new Color32(6, 1, 16, 255), Pad, Pad, BW, BH, 14, "Body"));
            body.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            Transform b = body.transform;
            Quiet(UI.Panel(b, Color.white, 0, 0, BW, BH, "Back")).sprite = _essenceBack ??= MakeEssenceBack();

            // What moves is on its own canvas, so it doesn't rebuild the canvas of the whole screen.
            var fx = UI.Place(UI.Rect("Fx", b), 0, 0, BW, BH);
            fx.gameObject.AddComponent<Canvas>();
            Image halo = Quiet(UI.Panel(fx, new Color32(255, 60, 235, 255), BW / 2 - 165, 150 - 165, 330, 330, "Halo"));
            halo.sprite = Theme.Soft;
            Centre(halo.rectTransform);
            Sparks(fx, 18, 7, 2.5f, 5);
            Texture2D art = Art.Get("EssenceButterfly");
            if (art != null) UI.Picture(fx, art, -24, -15, 330, 330, cover: true);
            Sparks(fx, 7, 31, 2, 4);
            fx.gameObject.AddComponent<EssenceGlow>().Init(halo);
            Quiet(UI.Panel(b, new Color32(5, 2, 16, 255), 0, 232, BW, BH - 232, "Fade")).sprite = Theme.Gradient(false, 0.85f, 0f);

            const float m = NeonMargin;
            Quiet(UI.Panel(face, Color.white, -m, -m, FW + 2 * m, FH + 2 * m, "Neon")).sprite = _neon ??= MakeNeon();
            var run = UI.Place(UI.Rect("NeonLight", face), 0, 0, FW, FH);
            run.gameObject.AddComponent<Canvas>();
            run.gameObject.AddComponent<NeonLight>().raycastTarget = false;

            Theme.AddShadow(Theme.Label(face, "ESSENCE", 42, Color.white, 10, 306, FW - 20, 50, TextAnchor.MiddleCenter, display: true), 2, 0.8f);
            Theme.AddShadow(Theme.Label(face, "+1 Essence every turn", 17, Color.white, 10, 354, FW - 20, 24, TextAnchor.MiddleCenter), 1, 0.8f);
        }

        static void Sparks(Transform parent, int count, int seed, float smallest, float biggest)
        {
            var sparks = UI.Place(UI.Rect("Sparks", parent), 0, 0, BW, BH).gameObject.AddComponent<EssenceSparks>();
            sparks.raycastTarget = false;
            sparks.Count = count;
            sparks.Seed = seed;
            sparks.Smallest = smallest;
            sparks.Biggest = biggest;
        }

        /// <summary>Purple around the butterfly, fading to black.</summary>
        static Sprite MakeEssenceBack()
        {
            const int tw = (int)BW, th = (int)BH;
            Color near = new Color32(74, 10, 102, 255), far = new Color32(6, 1, 16, 255);
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
                px[j * tw + i] = Color.Lerp(near, far, new Vector2(i + 0.5f - tw / 2f, th - j - 0.5f - 160).magnitude / 204);
            return ToSprite(px, tw, th);
        }

        /// <summary>A glowing pink tube around the card, white in the middle.</summary>
        static Sprite MakeNeon()
        {
            const int scale = 2, tw = (int)(FW + 2 * NeonMargin) * scale, th = (int)(FH + 2 * NeonMargin) * scale;
            Color pink = new Color32(255, 60, 230, 255), white = new Color32(255, 224, 251, 255);
            var px = new Color32[tw * th];
            for (int j = 0; j < th; j++)
            for (int i = 0; i < tw; i++)
            {
                float x = (i + 0.5f) / scale - NeonMargin, y = (j + 0.5f) / scale - NeonMargin;
                float d = Mathf.Abs(RoundedRectDistance(x, y, 4.5f, 4.5f, FW - 9, FH - 9, 17.5f));
                float tube = Mathf.Clamp01((2.25f - d) * scale + 0.5f), glow = Mathf.Clamp01(1 - d / 13);
                Color col = Color.Lerp(pink, white, Mathf.Clamp01((0.9f - d) * scale + 0.5f));
                col.a = Mathf.Max(tube, 0.45f * glow * glow);
                px[j * tw + i] = col;
            }
            return ToSprite(px, tw, th);
        }
    }

    /// <summary>The halo behind the butterfly breathes slowly.</summary>
    public sealed class EssenceGlow : MonoBehaviour
    {
        Image _halo;

        public void Init(Image halo)
        {
            _halo = halo;
            Update();
        }

        void Update()
        {
            if (_halo == null) return;
            float time = Time.unscaledTime; // shared clock, like the gleam
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * Mathf.PI / 5);
            _halo.canvasRenderer.SetAlpha(0.6f * Mathf.Lerp(0.45f, 1, pulse));
            float size = Mathf.Lerp(0.94f, 1.06f, pulse);
            _halo.rectTransform.localScale = new Vector3(size, size, 1);
        }
    }

    /// <summary>Pink sparks floating up an Essence card, all in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class EssenceSparks : MaskableGraphic
    {
        public int Count, Seed;
        public float Smallest, Biggest;

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            var rng = new System.Random(Seed); // the same sparks every frame, moved along by the shared clock
            float Range(float a, float b) => a + (float)rng.NextDouble() * (b - a);
            for (int i = 0; i < Count; i++)
            {
                float x = Range(20, r.width - 20), y = Range(290, 370), aside = Range(-26, 26), size = Range(Smallest, Biggest);
                float t = Mathf.Repeat(Range(0, 1) + Time.unscaledTime / Range(16, 28), 1);
                float alpha = Mathf.Clamp01(Mathf.Min(t / 0.15f, (1 - t) / 0.25f));
                var centre = new Vector2(r.xMin + x + aside * t, r.yMax - y + 330 * t);
                Quad(vh, centre, size * 3.4f, new Color(1, 0.35f, 0.94f, alpha * 0.6f));
                Quad(vh, centre, size, new Color(1, 1, 1, alpha));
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

    /// <summary>Two lights running around an Essence card's neon tube.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class NeonLight : MaskableGraphic
    {
        const float Lap = 18, Length = 0.06f; // seconds around the card; part of the way around
        const int Pieces = 16;
        const float Inset = 4.5f, Radius = 17.5f, HalfWidth = 4.5f;

        public override Texture mainTexture => Theme.Soft.texture;

        void Update() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            for (int light = 0; light < 2; light++)
            {
                float start = Mathf.Repeat(Time.unscaledTime / Lap, 1) + 0.5f * light;
                for (int k = 0; k <= Pieces; k++)
                {
                    float part = (float)k / Pieces;
                    (Vector2 at, Vector2 outward) = Point(r, Mathf.Repeat(start + Length * part, 1));
                    var col = new Color(1, 1, 1, Mathf.Clamp01(Mathf.Min(part, 1 - part) * 6)); // soft ends
                    vh.AddVert(at - outward * HalfWidth, col, new Vector2(0.5f, 0));
                    vh.AddVert(at + outward * HalfWidth, col, new Vector2(0.5f, 1));
                    if (k == 0) continue;
                    int n = vh.currentVertCount - 4;
                    vh.AddTriangle(n, n + 1, n + 3);
                    vh.AddTriangle(n, n + 3, n + 2);
                }
            }
        }

        /// <summary>The point that part of the way (0 to 1) clockwise around the tube, and the direction out of the card there.</summary>
        static (Vector2 at, Vector2 outward) Point(Rect r, float part)
        {
            float w = r.width - 2 * (Inset + Radius), h = r.height - 2 * (Inset + Radius), arc = Radius * Mathf.PI / 2;
            float left = part * 2 * (w + h + 2 * arc);
            Vector2 centre = r.center, half = new Vector2(w, h) / 2;
            // Each side in turn, then the corner after it: top, right, bottom, left.
            for (int side = 0; ; side = (side + 1) % 4)
            {
                float length = side % 2 == 0 ? w : h;
                float angle = (90 - 90 * side) * Mathf.Deg2Rad;
                var outward = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                var along = new Vector2(outward.y, -outward.x);
                Vector2 end = centre + Vector2.Scale(outward + along, half); // the centre of the corner's curve
                if (left <= length) return (end - along * (length - left) + outward * Radius, outward);
                left -= length;
                if (left <= arc)
                {
                    float turned = angle - left / Radius;
                    var way = new Vector2(Mathf.Cos(turned), Mathf.Sin(turned));
                    return (end + way * Radius, way);
                }
                left -= arc;
            }
        }
    }
}
