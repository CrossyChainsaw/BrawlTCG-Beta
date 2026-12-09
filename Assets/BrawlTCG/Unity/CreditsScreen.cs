using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// Extra > Credits: every card in a roomy grid that scrolls, with who made its art under it. Clicking a credit with a
    /// link opens the original. The credits come from Resources/BrawlTCG/ArtCredits.txt, by art name.
    /// In the editor, EDIT SOURCES puts a field under each card: paste a link (or type "who | link") and press Enter to save.
    /// </summary>
    public sealed class CreditsScreen
    {
        const float Scale = 1.5f, CardW = CardView.W * Scale, CardH = CardView.H * Scale; // CardView.W is 150: 1.5x is 225 x 300
        const float CellW = 262, CellH = CardH + 100, EditH = 170, GapX = 52, GapY = 56; // 6 in a row
        const string Header = "# Card art credits shown in Extra > Credits. One card art per line: ArtKey | who made it | link (optional) | fan or official.\n" +
                              "# ArtKey is the card's art name in CardCatalogue.cs. Keep CREDITS.txt in step.\n";

        // Kept for the session: after a save, Resources.Load still returns the old file until Unity reimports it.
        static Dictionary<string, (string who, string link)> _credits;
        static List<string> _order;
        static HashSet<string> _official; // arts in the OFFICIAL ART section; the other credited ones are FAN ART
        static bool _edit;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _credits = null;
            _order = null;
            _official = null;
            _edit = false;
        }

        readonly RectTransform _layer;
        ScrollRect _scroll;
        RowSnap _snap;

        CreditsScreen(RectTransform layer) => _layer = layer;

        public static void Open(RectTransform layer) => new CreditsScreen(layer).Build(1);

        void Build(float scrollAt)
        {
            if (_credits == null) Load();
            UI.Clear(_layer);
            _layer.SetAsLastSibling();

            var back = UI.FullPanel(_layer, new Color32(9, 12, 30, 252), "Credits");
            UI.Clicks(back.gameObject, e => { });
            Transform t = back.transform;

            UI.Panel(t, Theme.Gold, 96, 56, 6, 40, "Accent").raycastTarget = false;
            Theme.Label(t, "CREDITS", 46, Theme.Text, 118, 46, 600, 60, display: true);
            string hint = _edit
                ? $"Type who made it and paste the link, then press Enter: it saves to ArtCredits.txt. A link alone fills in the name. Both empty removes it. {Missing()} left to find."
                : "Who made the art on every card. Click a credit to open the original.  ·  Body font: Chakra Petch (SIL Open Font License).";
            Theme.Label(t, hint, 18, _edit ? Theme.Gold : Theme.TextDim, 98, 112, 1500, 26);
            if (Application.isEditor) // writing the file only works in the project
                Theme.Ghost(t, _edit ? "DONE" : "EDIT SOURCES", App.Width - 400, 50, 230, 52, () => { _edit = !_edit; Rebuild(); }, 18);
            var close = Theme.Ghost(t, "×", App.Width - 152, 50, 56, 52, Close, 32);
            close.GetComponentInChildren<Text>().font = Theme.Body; // the display font has no multiplication sign

            var area = UI.Place(UI.Rect("Area", t), 40, 160, App.Width - 80, App.Height - 180);
            _scroll = area.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.scrollSensitivity = 0; // the wheel goes through RowSnap: one notch, one row
            _snap = area.gameObject.AddComponent<RowSnap>();
            _snap.Scroll = _scroll;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            var viewport = UI.Stretch(UI.Rect("Viewport", area));
            viewport.gameObject.AddComponent<RectMask2D>();
            viewport.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            var content = UI.Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = content.offsetMax = Vector2.zero;
            var column = content.gameObject.AddComponent<VerticalLayoutGroup>();
            column.childControlWidth = column.childControlHeight = true;
            column.childForceExpandWidth = true;
            column.childForceExpandHeight = false;
            column.padding = new RectOffset(0, 0, 8, 60);
            column.spacing = 10;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.viewport = viewport;
            _scroll.content = content;

            // Sections: fan art, official art, and art whose source isn't known yet. Editing keeps the same cards in the same
            // places, so you edit what you were looking at; cards move to their new section only after DONE.
            List<Card> cards = CardCatalogue.All.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase).ToList(); // A to Z within each section
            var fan = cards.Where(c => Known(c) && !_official.Contains(c.Art)).ToList();
            var official = cards.Where(c => Known(c) && _official.Contains(c.Art) && !IsBrawlhalla(c)).ToList();
            var brawlhalla = cards.Where(c => Known(c) && _official.Contains(c.Art) && IsBrawlhalla(c)).ToList();
            var unknown = cards.Where(c => !Known(c)).ToList();
            Section(content, "FAN ART", "Made by fans of Brawlhalla and other games. Thank you!", fan);
            Section(content, "OFFICIAL ART", "From the official makers of other games and shows.", official);
            Section(content, "BLUE MAMMOTH GAMES", "Official Brawlhalla art by Blue Mammoth Games.", brawlhalla);
            Section(content, "SOURCE NOT LISTED YET", "We're still looking for who made these.", unknown);

            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = scrollAt;
        }

        static bool Known(Card c) => _credits.ContainsKey(c.Art ?? "");

        /// <summary>Official art from Brawlhalla itself: credited to Blue Mammoth Games or Brawlhalla's own account.</summary>
        static bool IsBrawlhalla(Card c)
        {
            string who = _credits.TryGetValue(c.Art ?? "", out var credit) ? (credit.who ?? "").ToLowerInvariant() : "";
            return who.Contains("blue mammoth") || who.Contains("@brawlhalla");
        }

        /// <summary>A heading with a count, then the cards in a grid.</summary>
        void Section(RectTransform content, string title, string subtitle, List<Card> cards)
        {
            if (cards.Count == 0) return;
            var head = UI.Rect(title, content);
            head.gameObject.AddComponent<LayoutElement>().preferredHeight = 110;
            UI.Panel(head, Theme.Gold, 56, 40, 6, 34, "Accent").raycastTarget = false;
            Theme.Label(head, $"{title}  ·  {cards.Count}", 34, Theme.Text, 76, 32, 1200, 48, display: true);
            Theme.Label(head, subtitle, 18, Theme.TextDim, 58, 80, 1400, 26);

            var block = UI.Rect(title + " Cards", content);
            var grid = block.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(CellW, CellH + (Application.isEditor ? EditH : 0)); // same in both modes: DONE and EDIT keep the view
            grid.spacing = new Vector2(GapX, GapY);
            grid.padding = new RectOffset(0, 0, 16, 50);
            grid.childAlignment = TextAnchor.UpperCenter;
            foreach (Card proto in cards) Cell(block, proto);

            // Scroll stops: the heading (with the first row under it), then the top of every row after it.
            _snap.Stops.Add(head);
            _snap.Rows.Add((block, grid, cards.Count));
        }

        void Cell(RectTransform content, Card proto)
        {
            var cell = UI.Rect(proto.Name, content);
            CardView.Create(cell, proto.Clone(), true, (CellW - CardW) / 2, 0, Scale);
            Theme.Label(cell, proto.Name, 20, Theme.Text, 0, CardH + 14, CellW, 30, TextAnchor.MiddleCenter, display: true);
            var who = Theme.Label(cell, "", 16, Theme.Gold, 0, CardH + 48, CellW, 52, TextAnchor.UpperCenter);
            void Show()
            {
                bool known = _credits.TryGetValue(proto.Art ?? "", out var credit);
                who.text = known ? credit.who : "Source not listed yet";
                who.color = known ? Theme.Gold : Theme.TextFaint;
            }
            Show();
            if (_edit)
            {
                _credits.TryGetValue(proto.Art, out var current);
                Button kind = null;
                Text kindLabel = null;
                // Two boxes: who made it, and the link. A link with no name fills the name in from the link.
                InputField name = Theme.Field(cell, null, "Who made it…", current.who ?? "", 0, CardH + 100, CellW);
                InputField link = Theme.Field(cell, null, "Paste a link…", current.link ?? "", 0, CardH + 158, CellW);
                void Changed()
                {
                    SetParts(proto.Art, name.text, link.text);
                    _credits.TryGetValue(proto.Art, out var now);
                    name.SetTextWithoutNotify(now.who ?? "");
                    link.SetTextWithoutNotify(now.link ?? "");
                    Show();
                    ShowKind();
                }
                name.onEndEdit.AddListener(_ => Changed());
                link.onEndEdit.AddListener(_ => Changed());
                kind = Theme.Ghost(cell, "", 0, CardH + 216, CellW, 44, () =>
                {
                    if (!Known(proto)) return;
                    if (!_official.Remove(proto.Art)) _official.Add(proto.Art);
                    Save();
                    ShowKind();
                }, 15);
                kindLabel = kind.GetComponentInChildren<Text>();
                void ShowKind()
                {
                    kind.gameObject.SetActive(Known(proto));
                    kindLabel.text = _official.Contains(proto.Art ?? "") ? "OFFICIAL ART  (click: fan art)" : "FAN ART  (click: official)";
                }
                ShowKind();
                return;
            }
            if (!_credits.TryGetValue(proto.Art ?? "", out var linked) || string.IsNullOrEmpty(linked.link)) return;

            // A link looks like one: underlined, and on hover it lights up and says where it goes.
            float width = Mathf.Min(who.preferredWidth, CellW - 10);
            var underline = UI.Panel(cell, new Color(Theme.Gold.r, Theme.Gold.g, Theme.Gold.b, 0.55f), (CellW - width) / 2, CardH + 72, width, 1.5f, "Underline");
            underline.raycastTarget = false;
            var tip = Theme.Label(cell, "Open in browser", 14, Theme.TextDim, 0, CardH + 78, CellW, 20, TextAnchor.MiddleCenter);
            tip.gameObject.SetActive(false);
            who.raycastTarget = true;
            UI.Clicks(who.gameObject, e => Application.OpenURL(linked.link));
            var hover = who.gameObject.AddComponent<LinkHover>();
            hover.Text = who;
            hover.Underline = underline;
            hover.Tip = tip;
        }

        int Missing() => CardCatalogue.All.Select(c => c.Art).Where(a => !string.IsNullOrEmpty(a)).Distinct().Count(a => !_credits.ContainsKey(a));

        void Close() => UI.Clear(_layer);

        void Rebuild() => Build(_scroll != null ? _scroll.verticalNormalizedPosition : 1);

        /// <summary>Saves the two boxes of one art. No name but a link: the name comes from the link. Both empty removes the credit.</summary>
        static void SetParts(string art, string who, string link)
        {
            who = (who ?? "").Trim();
            link = (link ?? "").Trim();
            if (link.StartsWith("www.", StringComparison.OrdinalIgnoreCase)) link = "https://" + link;
            if (who.Length == 0 && link.Length > 0) who = Derive(link);
            Store(art, who, link);
        }

        /// <summary>Saves what was typed for one art: a link, "who | link", or just who. Empty removes the credit.</summary>
        static void Set(string art, string text)
        {
            text = (text ?? "").Trim();
            string who, link;
            int bar = text.IndexOf('|');
            if (bar >= 0)
            {
                who = text.Substring(0, bar).Trim();
                link = text.Substring(bar + 1).Trim();
                if (who.Length == 0) who = Derive(link);
            }
            else if (text.StartsWith("http", StringComparison.OrdinalIgnoreCase) || text.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
            {
                link = text.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? "https://" + text : text;
                who = Derive(link);
            }
            else
            {
                who = text;
                link = _credits.TryGetValue(art, out var kept) ? kept.link ?? "" : ""; // typing just a name keeps the link
            }
            Store(art, who, link);
        }

        static void Store(string art, string who, string link)
        {
            _credits.TryGetValue(art, out var before);
            if ((before.who ?? "") == who && (before.link ?? "") == link) return; // nothing changed: don't write
            if (who.Length == 0) _credits.Remove(art);
            else
            {
                if (!_credits.ContainsKey(art))
                {
                    _order.Add(art);
                    if (LooksOfficial(who)) _official.Add(art);
                }
                _credits[art] = (who, link);
            }
            Save();
        }

        /// <summary>The first guess for a new credit: official if it names the game's makers or another official source.</summary>
        static bool LooksOfficial(string who)
        {
            who = (who ?? "").ToLowerInvariant();
            return who.Contains("blue mammoth") || who.Contains("@brawlhalla on x") || who.Contains("nickelodeon") || who.Contains("official");
        }

        /// <summary>A short "who" from a link: "@name on X", "name on DeviantArt", or the site.</summary>
        static string Derive(string link)
        {
            if (!Uri.TryCreate(link, UriKind.Absolute, out Uri uri)) return link;
            string host = uri.Host.ToLowerInvariant();
            if (host.StartsWith("www.")) host = host.Substring(4);
            string[] path = uri.AbsolutePath.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            string First(params string[] skip) => path.Length > 0 && !skip.Contains(path[0].ToLowerInvariant()) ? path[0] : null;
            string Sub(string site) => host.EndsWith("." + site) ? host.Substring(0, host.Length - site.Length - 1) : null;
            string name;
            switch (host)
            {
                case "x.com":
                case "twitter.com":
                case "mobile.twitter.com":
                    return (name = First("i", "home", "search")) != null ? $"@{name} on X" : "X";
                case "instagram.com":
                    return (name = First("p", "reel", "explore")) != null ? $"@{name} on Instagram" : "Instagram";
                case "deviantart.com":
                    return (name = First("art")) != null ? $"{name} on DeviantArt" : "DeviantArt";
                case "newgrounds.com":
                    return path.Length >= 3 && path[0] == "art" && path[1] == "view" ? $"{path[2]} on Newgrounds" : "Newgrounds";
                case "artstation.com":
                    return (name = First("artwork", "search")) != null ? $"{name} on ArtStation" : "ArtStation";
                case "reddit.com":
                case "old.reddit.com":
                    return path.Length >= 2 && (path[0] == "user" || path[0] == "u") ? $"u/{path[1]} on Reddit" : "Fan art on Reddit";
                case "gamebanana.com":
                    return "Mod on GameBanana";
                case "youtube.com":
                case "youtu.be":
                    return "YouTube";
                case "pixiv.net":
                    return "Pixiv";
            }
            if ((name = Sub("deviantart.com")) != null) return $"{name} on DeviantArt";
            if ((name = Sub("artstation.com")) != null) return $"{name} on ArtStation";
            if ((name = Sub("newgrounds.com")) != null) return $"{name} on Newgrounds";
            if ((name = Sub("tumblr.com")) != null) return $"{name} on Tumblr";
            return host;
        }

        /// <summary>Art name to credit and link, from the lines "ArtKey | who | link".</summary>
        static void Load()
        {
            _credits = new Dictionary<string, (string, string)>();
            _order = new List<string>();
            _official = new HashSet<string>();
            var file = Resources.Load<TextAsset>("BrawlTCG/ArtCredits");
            if (file == null) return;
            foreach (string raw in file.text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                string[] parts = line.Split('|');
                if (parts.Length < 2) continue;
                string art = parts[0].Trim();
                if (!_credits.ContainsKey(art)) _order.Add(art);
                _credits[art] = (parts[1].Trim(), parts.Length > 2 ? parts[2].Trim() : "");
                string kind = parts.Length > 3 ? parts[3].Trim().ToLowerInvariant() : "";
                if (kind == "official" || (kind != "fan" && LooksOfficial(parts[1]))) _official.Add(art);
            }
        }

        static void Save()
        {
            if (!Application.isEditor) return;
            var lines = _order.Where(_credits.ContainsKey)
                .Select(a => $"{a} | {_credits[a].who} | {_credits[a].link} | {(_official.Contains(a) ? "official" : "fan")}");
            File.WriteAllText(Path.Combine(Application.dataPath, "Resources/BrawlTCG/ArtCredits.txt"), Header + string.Join("\n", lines) + "\n");
            App.Instance?.Toast("Saved", 1f);
        }
    }

    /// <summary>A credit link on hover: brighter, with a solid underline and an "Open in browser" hint under it.</summary>
    public sealed class LinkHover : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public Text Text;
        public Image Underline;
        public Text Tip;

        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) => Show(true);
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) => Show(false);

        void Show(bool on)
        {
            Text.color = on ? Color.white : Theme.Gold;
            Underline.color = on ? Color.white : new Color(Theme.Gold.r, Theme.Gold.g, Theme.Gold.b, 0.55f);
            Tip.gameObject.SetActive(on);
        }
    }

    /// <summary>
    /// The credits' mouse wheel: each notch scrolls exactly one row, so a new row lands at the top. Stops are each section's
    /// heading and the top of each row of cards, worked out from the layout when the wheel turns.
    /// </summary>
    public sealed class RowSnap : MonoBehaviour, UnityEngine.EventSystems.IScrollHandler
    {
        public ScrollRect Scroll;
        public readonly List<RectTransform> Stops = new List<RectTransform>();
        public readonly List<(RectTransform block, GridLayoutGroup grid, int count)> Rows = new List<(RectTransform, GridLayoutGroup, int)>();
        float? _target;

        public void OnScroll(UnityEngine.EventSystems.PointerEventData e)
        {
            if (e.scrollDelta.y == 0) return;
            RectTransform content = Scroll.content;
            float now = _target ?? content.anchoredPosition.y;
            List<float> stops = Positions(content);
            float max = Mathf.Max(0, content.rect.height - Scroll.viewport.rect.height);
            float next = now;
            if (e.scrollDelta.y < 0) // down
            {
                foreach (float s in stops) if (s > now + 1) { next = s; break; }
                if (next == now) next = max;
            }
            else
            {
                for (int i = stops.Count - 1; i >= 0; i--) if (stops[i] < now - 1) { next = stops[i]; break; }
                if (next == now) next = 0;
            }
            _target = Mathf.Clamp(next, 0, max);
            Scroll.StopMovement();
        }

        /// <summary>How far down the content each stop is, in order.</summary>
        List<float> Positions(RectTransform content)
        {
            var result = new List<float>();
            float Top(RectTransform rt, float below = 0)
            {
                var corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                Vector3 local = content.InverseTransformPoint(corners[1]); // top left
                return content.rect.yMax - local.y + below;
            }
            foreach (RectTransform head in Stops) result.Add(Top(head));
            foreach (var (block, grid, count) in Rows)
            {
                float width = block.rect.width - grid.padding.horizontal;
                int perRow = Mathf.Max(1, Mathf.FloorToInt((width + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
                int rows = (count + perRow - 1) / perRow;
                for (int r = 1; r < rows; r++) result.Add(Top(block, grid.padding.top + r * (grid.cellSize.y + grid.spacing.y) - 24)); // a little of the row above shows
            }
            result.Sort();
            return result;
        }

        void Update()
        {
            if (_target == null || Scroll == null) return;
            RectTransform content = Scroll.content;
            Vector2 p = content.anchoredPosition;
            p.y = Mathf.Lerp(p.y, _target.Value, 1 - Mathf.Exp(-18 * Time.unscaledDeltaTime));
            if (Mathf.Abs(p.y - _target.Value) < 0.5f)
            {
                p.y = _target.Value;
                _target = null;
            }
            content.anchoredPosition = p;
        }
    }
}
