using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// Colours words in card text: keywords (craft in gold), statuses in the colour of their badge (stun, freeze,
    /// on fire, bleed, Wanted, armor, immune) and card names in their element's colour. Only the display changes:
    /// card data stays plain text, so search, the bot and the sim never see the rich-text tags.
    /// </summary>
    public static class Keywords
    {
        static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);

        /// <summary>
        /// Word patterns (case ignored) and their colour. Longer phrases first: the regex takes the first alternative
        /// that matches at a position. Trigger labels ("When Played:", ...) are coloured separately, in Highlight.
        /// "burning" is left out on purpose: in weapon text it means discarding weapons, not the fire status.
        /// Earlier keyword list, for when more come back: draw, summon, set stage, return, revive, shuffle,
        /// lose health, eliminate, heal, max health, swap, cure, Essence, additional attack, attack again, shift.
        /// </summary>
        static readonly (string pattern, Color color)[] Words =
        {
            (@"craft(s|ed|ing)?", Theme.Gold),
            (@"stun(s|ned)?", TriggerIcons.StunnedColor),
            (@"freez(e|es|ing)|frozen", TriggerIcons.IceColor),
            (@"set(s)? (the )?(target(s)? |it |them )?on fire|on fire|burn(s|ed)?", TriggerIcons.FireColor),
            (@"bleed(s|ing)?", TriggerIcons.BloodColor),
            (@"wanted", TriggerIcons.WantedColor),
            (@"armor|immune", TriggerIcons.ArmorColor),
        };

        static Regex _pattern;
        static List<string> _colors; // group i+2 of the pattern -> colour of Words[i]
        static Dictionary<string, string> _cardColors; // card name -> its element colour

        /// <summary>
        /// Built on first use: it needs the card catalogue for the card names. Static is fine with Reload Domain
        /// off, because the catalogue only changes with a code change, which reloads the domain anyway.
        /// </summary>
        static void Build()
        {
            // Card names (every card but Essence, which is the resource word), case-sensitive and longest first
            // ("Promotion II" before "Promotion I", "Snowman Kor" before "Kor"). A name printed twice (High Priestess,
            // Shooting Star) takes the element of the first card in the catalogue. Names may end in "?" or start
            // with "<", so they are bounded by "no letter or digit next to it" instead of \b.
            _cardColors = new Dictionary<string, string>();
            foreach (Card c in CardCatalogue.All)
                if (!(c is EssenceCard) && !_cardColors.ContainsKey(c.Name))
                    _cardColors[c.Name] = Hex(CardArt.Accent(c.PrintedElement));
            string names = string.Join("|", _cardColors.Keys.OrderByDescending(n => n.Length).Select(Regex.Escape));

            _colors = Words.Select(w => Hex(w.color)).ToList();
            // Group 1 = a card name, group i+2 = Words[i]; inner groups are made non-capturing so the numbers hold.
            string words = string.Join("|", Words.Select(w => "(" + Regex.Replace(w.pattern, @"\((?!\?)", "(?:") + ")"));
            _pattern = new Regex(@"(?<!\w)(?-i:(" + names + @"))(?!\w)|\b(?:" + words + @")\b", RegexOptions.IgnoreCase);
        }

        static string Colour(string line) =>
            _pattern.Replace(line, m =>
            {
                if (m.Groups[1].Success) return $"<color={_cardColors[m.Value]}>{m.Value}</color>";
                for (int g = 2; g < m.Groups.Count; g++)
                    if (m.Groups[g].Success) return $"<color={_colors[g - 2]}>{m.Value}</color>";
                return m.Value;
            });

        /// <summary>
        /// The text with every keyword, status and legend name coloured. A line that starts with a trigger label
        /// ("When Eliminated:", "Start Turn:", ...) gets that label in its badge colour (<see cref="TriggerIcons.ColorFor"/>).
        /// </summary>
        public static string Highlight(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            if (_pattern == null) Build();
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i], label = "";
                TriggerIcons.Trigger? trigger = TriggerIcons.LineTrigger(line);
                int colon = line.IndexOf(':');
                if (trigger != null && colon >= 0)
                {
                    label = $"<color={Hex(TriggerIcons.ColorFor(trigger.Value))}>{line.Substring(0, colon + 1)}</color>";
                    line = line.Substring(colon + 1);
                }
                lines[i] = label + Colour(line);
            }
            return string.Join("\n", lines);
        }

        /// <summary>Sets a label's text with highlighted keywords and turns rich text on.</summary>
        public static Text Apply(Text label)
        {
            label.supportRichText = true;
            label.text = Highlight(label.text);
            return label;
        }
    }
}
