using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BrawlTCG.Core
{
    public static class DeckRules
    {
        public const int MinimumCardsToPlay = 40;
        public const int MinimumCardsToSave = 40; // was 20 in the WinForms version; raised to match the play minimum
        public const int MinimumEssenceToSave = 10;
        public const int MaxCopies = 4;
        const int EssenceId = 0;

        public static int CountCopies(IEnumerable<int> deck, int cardId) => deck.Count(id => id == cardId);

        /// <summary>Returns null if another copy may be added, otherwise why not.</summary>
        public static string CanAddCard(IList<int> deck, int cardId)
        {
            if (!CardCatalogue.Exists(cardId)) return $"Unknown card {cardId}";
            if (cardId != EssenceId && CountCopies(deck, cardId) >= MaxCopies)
                return $"You can only add up to {MaxCopies} copies of this card!";
            return null;
        }

        public static string ValidateForSave(IList<int> deck)
        {
            if (deck.Count(id => id == EssenceId) < MinimumEssenceToSave)
                return $"Your deck must contain at least {MinimumEssenceToSave} Essence cards!";
            if (deck.Count < MinimumCardsToSave)
                return $"Your deck must contain at least {MinimumCardsToSave} cards!";
            return ValidateCards(deck);
        }

        public static string ValidateForPlay(IList<int> deck)
        {
            if (deck == null || deck.Count == 0)
                return "Your deck is empty! Please select or build a deck before playing.";
            if (deck.Count < MinimumCardsToPlay)
                return $"Your deck does not contain at least {MinimumCardsToPlay} cards. Your deck: {deck.Count}";
            return ValidateCards(deck);
        }

        static string ValidateCards(IList<int> deck)
        {
            foreach (int id in deck.Distinct())
            {
                if (!CardCatalogue.Exists(id)) return $"Unknown card id {id} in deck.";
                if (id != EssenceId && CountCopies(deck, id) > MaxCopies)
                    return $"{CardCatalogue.Get(id).Name}: more than {MaxCopies} copies.";
            }
            return null;
        }

        public static List<int> Shuffle(IList<int> deck, Random rng)
        {
            var list = deck.ToList();
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
            return list;
        }
    }

    /// <summary>Deck files: one card id per line (same format as the WinForms version).</summary>
    public static class DeckFormat
    {
        public static List<int> Parse(string text, List<string> errors = null)
        {
            var ids = new List<int>();
            if (string.IsNullOrEmpty(text)) return ids;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.Length == 0) continue;
                if (int.TryParse(line, NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) && CardCatalogue.Exists(id))
                    ids.Add(id);
                else
                    errors?.Add($"Invalid card ID found in deck file: {line}");
            }
            return ids;
        }

        public static string Serialize(IEnumerable<int> ids) => string.Join("\n", ids.Select(i => i.ToString(CultureInfo.InvariantCulture)));
    }

    /// <summary>
    /// The decks that come with the game (<see cref="Premade"/>). Players never get them as editable files: each player
    /// owns <see cref="StarterDeckCount"/> starter decks picked from <see cref="StarterPool"/>, and unlocks the rest by
    /// beating the bot while it plays them (see <see cref="Starter.UnlockLevel"/>). <see cref="All"/> holds the original
    /// per-element starter decks (40 cards, 14 Essence each); they are no longer handed out, but tests and the deck
    /// simulator still use them as a benchmark.
    /// </summary>
    public static class StarterDecks
    {
        public sealed class Starter
        {
            public string Name;
            public Element Element;
            public List<int> Cards;
            /// <summary>Place in the 40-deck Hard-bot round robin (1 = strongest).</summary>
            public int Rank;
            /// <summary>Win rate in that round robin, in percent.</summary>
            public float WinRate;
            /// <summary>One line on how the deck wins.</summary>
            public string Description;

            /// <summary>Strength in stars from the win rate: 4 for 70%+, 3 for 60-70%, 2 for 50-60%, 1 below 50%.</summary>
            public int Stars => WinRate >= 70 ? 4 : WinRate >= 60 ? 3 : WinRate >= 50 ? 2 : 1;

            /// <summary>A starter-pool deck: handed out as a starter, never played by the bot and never unlocked.</summary>
            public bool IsStarterPool => Rank >= StarterPoolFirstRank;

            /// <summary>
            /// The bot difficulty that plays this deck, and that you beat to unlock it: ranks 1-10 Hard, 11-20 Normal,
            /// 21-30 Easy. Starter-pool decks report Easy but are in no bot's pool.
            /// </summary>
            public Bot.Level UnlockLevel => Rank <= DecksPerBot ? Bot.Level.Hard : Rank <= 2 * DecksPerBot ? Bot.Level.Normal : Bot.Level.Easy;
        }

        /// <summary>Starter decks are picked from these ranks of <see cref="Premade"/>.</summary>
        public const int DecksPerBot = 10, StarterPoolFirstRank = 3 * DecksPerBot + 1, StarterPoolLastRank = 40, StarterDeckCount = 3;

        public static IEnumerable<Starter> StarterPool => Premade.Where(s => s.Rank >= StarterPoolFirstRank && s.Rank <= StarterPoolLastRank);

        /// <summary>The premade deck with this exact name, or null.</summary>
        public static Starter Find(string name) => Premade.FirstOrDefault(s => s.Name == name);

        /// <summary>The premade decks the bot plays at this difficulty, strongest first.</summary>
        public static List<Starter> ForLevel(Bot.Level level) => Premade.Where(s => !s.IsStarterPool && s.UnlockLevel == level).ToList();

        public static readonly IReadOnlyList<Starter> All = new[]
        {
            Make("Starter - Fire", Element.Fire,
                (0, 14), (2004, 2), (2005, 3), (2006, 2), (2001, 2), (2007, 2),
                (25003, 4), (24000, 4), (15000, 3), (23000, 2), (508, 2)),
            Make("Starter - Nature", Element.Nature,
                (0, 14), (1000, 3), (1003, 2), (1007, 2), (1008, 2), (1001, 2),
                (24001, 4), (13000, 3), (18000, 3), (19000, 2), (501, 2), (101, 1)),
            // Arcadia and Fait hit; Enchantress buffs/curses; Plague Knight crafts battle cards.
            Make("Starter - Magic", Element.Magic,
                (0, 14), (4000, 4), (4004, 4), (4001, 1), (4003, 1),
                (24006, 4), (22000, 3), (23004, 4), (507, 3), (518, 1), (519, 1)),
            // Rocket lances and spears; Galaxy Lance x4 powers Flamethrower.
            Make("Starter - Cosmic", Element.Cosmic,
                (0, 14), (3000, 3), (3001, 3), (3005, 3), (3002, 2), (3006, 1),
                (21000, 4), (24002, 3), (23002, 2), (24003, 1), (23001, 1), (512, 2), (105, 1)),
            // Only two Arctic legends exist, so Hellshot Hattori and The Rock join to wield the Arctic weapons
            // (blasters, sword, hammer, katars). No Atlantis: it would weaken those two.
            Make("Starter - Arctic", Element.Arctic,
                (0, 14), (7001, 4), (7000, 3), (5004, 2), (6003, 2),
                (15002, 3), (15003, 1), (24004, 2), (19002, 2), (20001, 1), (25002, 1),
                (502, 2), (509, 1), (510, 1), (524, 1)),
            // Cheap Dander pressure into Minotaur and The Rock.
            Make("Starter - Wild", Element.Wild,
                (0, 14), (6002, 3), (6001, 4), (6000, 1), (6003, 2),
                (19001, 4), (20000, 3), (13001, 2), (17001, 1), (513, 3), (503, 1), (525, 1), (527, 1)),
            // Swords, blasters and scythes; Dark Mage and Mastermind as finishers.
            Make("Starter - Shadow", Element.Shadow,
                (0, 14), (5000, 3), (5003, 2), (5004, 3), (5005, 3), (5002, 1), (4002, 1),
                (25000, 4), (15001, 3), (23005, 2), (501, 2), (500, 1), (516, 1)),
        };

        /// <summary>
        /// The 40 decks that ship with the game, strongest first: a 40-deck round robin with the Hard bot (31,200 games,
        /// v1.11 rules), each deck built around one or two key cards. docs/DECK_ANALYSIS_NEW40.md has the plans,
        /// results and how the decks were built. Ranks 1-30 are bot decks (10 per difficulty), ranks 31-40 the starter pool.
        /// </summary>
        public static readonly IReadOnlyList<Starter> Premade = new[]
        {
            // #1, 72.0%
            Make(1, 72.0f, "Frostbite Blades", Element.Arctic, "Frozen Edge on Ninja Spirit freezes a legend every turn; Dullahan Jiro makes more Ninja Spirits.",
                (0, 14), (104, 2), (500, 1), (501, 2), (2004, 1), (5003, 4), (5004, 2), (5005, 3), (5006, 2), (7003, 1), (24007, 1), (25000, 3), (25002, 4)),
            // #2, 70.4%
            Make(2, 70.4f, "Ymir's Winter", Element.Arctic, "Snowman Kor and Ymir's Breath freeze the enemy board while the Arctic legends hit.",
                (0, 15), (109, 1), (502, 2), (524, 3), (7000, 3), (7001, 2), (7002, 1), (7003, 2), (7004, 2), (15002, 1), (16001, 2), (17001, 2), (17004, 2), (24004, 2)),
            // #3, 69.8%
            Make(3, 69.8f, "Phantom Legion", Element.Shadow, "Dullahan Jiro summons a free Ninja Spirit every turn; Afterlife and Cursed Kunai refill.",
                (0, 13), (500, 2), (516, 2), (523, 1), (533, 2), (5002, 2), (5003, 4), (5005, 4), (5006, 2), (6003, 2), (23005, 1), (24007, 1), (25000, 4)),
            // #4, 69.4%
            Make(4, 69.4f, "Scorch Axes", Element.Fire, "Big axe legends with Flashfire set every target on fire; Molten Kor brings Mustafar.",
                (0, 14), (500, 2), (501, 1), (505, 2), (1003, 2), (2002, 2), (2003, 2), (2004, 2), (5001, 2), (6000, 2), (13002, 3), (13004, 2), (13009, 4)),
            // #5, 69.0%
            Make(5, 69.0f, "Bifrost Titans", Element.Cosmic, "Aurora Brynn with Bifrost Edge and Shattering Star; Superfan Brynn pumps every axe and spear.",
                (0, 14), (503, 2), (512, 1), (531, 3), (3001, 2), (3002, 1), (3003, 4), (5001, 2), (6000, 2), (13003, 4), (24003, 3), (24005, 2)),
            // #6, 66.4%
            Make(6, 66.4f, "Permafrost Lords", Element.Arctic, "Axe legends with Chopsicle and Permafrost freeze every target they hit; Superfan Brynn pumps.",
                (0, 15), (512, 1), (531, 3), (1003, 2), (3003, 3), (5001, 2), (6000, 2), (7002, 1), (13003, 1), (13005, 2), (13006, 3), (13007, 2), (13008, 1), (24003, 2)),
            // #7, 65.7%
            Make(7, 65.7f, "Silent Commander", Element.Cosmic, "Astro Commander hits for 14 and Silences the stage: only Cosmic legends can deal damage.",
                (0, 14), (107, 3), (512, 2), (536, 2), (3000, 2), (3001, 2), (3002, 2), (3004, 4), (15004, 4), (17003, 1), (21000, 2), (24003, 2)),
            // #8, 65.6%
            Make(8, 65.6f, "Rock Bottom", Element.Wild, "Did Shaw Win Yet? crafts The Rocks; Minotaurs and hammers hit back.",
                (0, 15), (104, 2), (507, 2), (513, 2), (525, 2), (527, 4), (6000, 3), (6003, 3), (19001, 4), (19004, 2), (20000, 1)),
            // #9, 63.4%
            Make(9, 63.4f, "Cody Control", Element.Wild, "Cody Travis and Tombstone remove threats; Raymesis, Dark Mage and Mastermind win the long game.",
                (0, 15), (501, 1), (513, 1), (516, 2), (525, 3), (528, 3), (4002, 2), (5001, 2), (5002, 2), (6003, 2), (13004, 2), (17000, 1), (19001, 1), (23005, 3)),
            // #10, 62.8%
            Make(10, 62.8f, "Owl Parliament", Element.Arctic, "Snow Stalker summons a free Owl Spirit every turn; Atlantis and Ymir's Breath hold the rest.",
                (0, 14), (106, 1), (502, 2), (509, 2), (510, 1), (524, 1), (7002, 2), (7003, 3), (7004, 4), (16000, 2), (16001, 3), (20001, 3), (24004, 2)),
            // #11, 62.1%
            Make(11, 62.1f, "Shadow Summit", Element.Shadow, "Kitsune Hattori finishes; Dark Duo, Forgeborne Chests and Tombstone keep the cards coming.",
                (0, 14), (501, 1), (516, 1), (517, 3), (528, 3), (4002, 2), (5000, 1), (5004, 2), (5006, 4), (15001, 1), (23005, 2), (24007, 3), (25000, 3)),
            // #12, 60.6%
            Make(12, 60.6f, "Queen's Court", Element.Nature, "Every Nature card grows the board while Faerie Queen is out; Fangwild keeps them alive.",
                (0, 13), (101, 1), (521, 2), (1000, 4), (1001, 2), (1003, 2), (1006, 3), (1008, 4), (13000, 1), (17004, 2), (18000, 2), (18001, 1), (24001, 3)),
            // #13, 56.7%
            Make(13, 56.7f, "Devourer", Element.Shadow, "Raymesis Devours the biggest legend and heals to full; Evil Hideout and Tombstone help.",
                (0, 13), (104, 2), (501, 2), (516, 2), (528, 1), (5000, 2), (5001, 4), (5002, 2), (6000, 2), (13001, 2), (13004, 4), (17000, 2), (20002, 2)),
            // #14, 56.2%
            Make(14, 56.2f, "Lance Constellation", Element.Cosmic, "Orion and Artemis with Galaxy Lances; Silent Galaxy stops the non-Cosmic legends.",
                (0, 13), (107, 1), (512, 1), (521, 2), (526, 2), (2000, 2), (3000, 4), (3001, 4), (21000, 4), (21001, 2), (23001, 3), (23002, 2)),
            // #15, 56.0%
            Make(15, 56.0f, "Knuckle Grove", Element.Nature, "Rayman's Power Punch with plenty of Gauntlets; Adrenaline punches twice.",
                (0, 12), (107, 1), (501, 1), (507, 2), (521, 3), (1003, 4), (3002, 2), (3005, 2), (5000, 2), (5003, 1), (13000, 2), (17001, 2), (17003, 2), (17004, 4)),
            // #16, 55.7%
            Make(16, 55.7f, "Last Ember", Element.Fire, "Walls and Promotion stall; when the board is lost, Fallout wipes it and Iron Lady rebuilds first.",
                (0, 15), (501, 1), (519, 2), (530, 3), (1004, 2), (2000, 2), (2002, 2), (2003, 3), (6003, 2), (19001, 2), (21001, 3), (23000, 2), (23003, 1)),
            // #17, 55.0%
            Make(17, 55.0f, "Pack Howl", Element.Wild, "Danders swarm early; A-Oooooo gives every Wild legend +4 attack.",
                (0, 14), (104, 1), (513, 2), (523, 2), (527, 1), (529, 3), (6000, 2), (6001, 2), (6002, 4), (6003, 1), (13001, 2), (19001, 2), (20000, 4)),
            // #18, 54.2%
            Make(18, 54.2f, "Arcadia's Bloom", Element.Magic, "Arcadia's Pink Roses with Magic spears and Nature greatswords.",
                (0, 13), (506, 2), (507, 2), (521, 2), (1000, 2), (1001, 2), (1008, 2), (4000, 4), (18000, 4), (18001, 3), (24006, 4)),
            // #19, 53.2%
            Make(19, 53.2f, "Workshop Meltdown", Element.Fire, "Ulgrim sets The Workshop; Iron Lady's Meltdown and Artemis's Gimp finish.",
                (0, 14), (505, 2), (514, 2), (2000, 3), (2002, 4), (2007, 2), (3000, 2), (13002, 2), (21001, 4), (23000, 3), (23003, 2)),
            // #20, 53.0%
            Make(20, 53.0f, "Wildfire Blasters", Element.Fire, "Blasters legends with Blazing Fire set every target on fire; Mustafar adds chip damage.",
                (0, 13), (500, 2), (505, 2), (521, 1), (2001, 4), (2003, 2), (3002, 1), (3004, 2), (5004, 3), (15000, 4), (15001, 3), (24000, 2), (25000, 1)),
            // #21, 52.8%
            Make(21, 52.8f, "Starfall Fists", Element.Cosmic, "Space Time draws extra cards; Wu Shang's Dsig hits every enemy legend.",
                (0, 13), (105, 3), (500, 1), (512, 2), (521, 1), (3002, 4), (3005, 3), (4004, 2), (5000, 1), (5003, 1), (5006, 1), (17001, 2), (17003, 4), (24002, 2)),
            // #22, 49.9%
            Make(22, 49.9f, "Bouncy Bombers", Element.Shadow, "Caspian crafts a Bouncy Bomb every turn; Tombstone and Chests do the rest.",
                (0, 13), (500, 4), (501, 1), (516, 2), (528, 1), (1003, 2), (3005, 2), (4003, 1), (5000, 4), (5001, 2), (13004, 2), (17000, 4), (17001, 2)),
            // #23, 49.3%
            Make(23, 49.3f, "Plague Alchemy", Element.Magic, "Plague Knight crafts Vials and battle cards every turn; Chests keep the hand full.",
                (0, 14), (500, 2), (506, 4), (521, 1), (1003, 1), (3002, 3), (3005, 2), (4003, 4), (5000, 2), (17000, 3), (17001, 2), (17003, 1), (20000, 1)),
            // #24, 48.6%
            Make(24, 48.6f, "Double Tap", Element.Shadow, "Hellshot Hattori's Double Shot, then Adrenaline to fire it again.",
                (0, 13), (500, 2), (501, 1), (505, 2), (521, 4), (523, 1), (2001, 1), (3004, 2), (5003, 2), (5004, 4), (15001, 4), (15004, 2), (25000, 2)),
            // #25, 46.1%
            Make(25, 46.1f, "Stampede Chest", Element.Wild, "The Minotaur with Buzz Axes; Wild Chests find more Wild cards.",
                (0, 14), (503, 1), (506, 2), (513, 4), (521, 2), (529, 1), (6000, 4), (6001, 2), (6002, 2), (13001, 4), (19004, 2), (20000, 2)),
            // #26, 43.6%
            Make(26, 43.6f, "Wanted Saiyan", Element.Wild, "Wanted on The Rock forces the opponent to hit a wall; Super Saiyan makes it a threat.",
                (0, 14), (503, 3), (525, 3), (535, 2), (6000, 3), (6002, 3), (6003, 3), (13001, 2), (19001, 3), (19004, 2), (20000, 2)),
            // #27, 43.6%
            Make(27, 43.6f, "Eclipse Ascendant", Element.Arctic, "Arctic legends and Owl Spirits; Full Eclipse gives them +5/+5.",
                (0, 15), (109, 3), (509, 2), (515, 1), (7000, 2), (7001, 3), (7002, 3), (7003, 3), (7004, 2), (15002, 1), (16001, 1), (20001, 1), (24004, 3)),
            // #28, 41.8%
            Make(28, 41.8f, "Bubble Tide", Element.Arctic, "Bubble stuns the biggest threat; Water Tribe and Krabby Patty keep the Arctic legends up.",
                (0, 12), (509, 3), (510, 3), (511, 4), (515, 1), (7001, 4), (7003, 4), (7004, 2), (15003, 3), (20001, 2), (24004, 2)),
            // #29, 40.5%
            Make(29, 40.5f, "Armored Glass", Element.Fire, "Full Armor keeps glass cannons like Jhala and Astro Commander alive; Wanted draws the hits.",
                (0, 14), (521, 2), (535, 2), (536, 4), (2004, 4), (3004, 3), (5004, 2), (5006, 1), (13002, 1), (15001, 1), (15004, 3), (25003, 3)),
            // #30, 38.2%
            Make(30, 38.2f, "Evergrowth", Element.Nature, "Fangwild grows Nature and Magic walls every turn; Yumiko's Gimp finishes.",
                (0, 13), (101, 3), (1001, 3), (1004, 1), (1005, 3), (1008, 1), (4000, 2), (4001, 2), (4004, 2), (18000, 2), (18001, 2), (19000, 3), (23004, 3)),
            // #31, 37.3%
            Make(31, 37.3f, "Matrix Breakers", Element.Cosmic, "Witch Scarlet sets Matrix to cancel the enemy stage; Breaker Shang crafts Cosmic cards.",
                (0, 13), (512, 2), (3000, 2), (3001, 2), (3005, 4), (3006, 3), (4002, 1), (5002, 2), (17003, 2), (19003, 2), (21000, 3), (23002, 2), (24002, 2)),
            // #32, 37.2%
            Make(32, 37.2f, "Midnight Orbs", Element.Shadow, "Death's Hour sets every legend to 1 HP; Fox Spirit's Orbs finish them.",
                (0, 14), (502, 1), (504, 4), (522, 3), (1005, 2), (3002, 2), (6001, 4), (6003, 2), (7000, 1), (7003, 1), (17003, 2), (19000, 1), (19001, 3)),
            // #33, 36.4%
            Make(33, 36.4f, "Snowball Fight", Element.Arctic, "Alpine Kaya crafts Snowballs every turn; Atlantis drains everything that isn't Arctic.",
                (0, 14), (106, 3), (502, 4), (509, 2), (510, 1), (7000, 2), (7001, 3), (7002, 4), (7003, 1), (7004, 1), (15002, 2), (16001, 1), (24004, 2)),
            // #34, 35.9%
            Make(34, 35.9f, "Comet Rising", Element.Fire, "Cheap Fire legends grow with Fury Shang, then Sozin's Comet gives them +5/+5.",
                (0, 13), (103, 1), (108, 3), (508, 2), (2001, 2), (2004, 3), (2005, 3), (2006, 4), (2007, 2), (17002, 1), (23000, 1), (24000, 2), (25003, 3)),
            // #35, 33.6%
            Make(35, 33.6f, "Ember Storm", Element.Fire, "The Firehawk sets every Storm target on fire; Leaves From the Vine lets the burn tick.",
                (0, 13), (111, 1), (500, 2), (506, 2), (1002, 3), (2003, 2), (4002, 2), (4004, 2), (5002, 1), (22000, 2), (22001, 3), (22003, 3), (23000, 2), (24001, 2)),
            // #36, 33.6%
            Make(36, 33.6f, "Spore Storm", Element.Nature, "Deathcap's Storm with Nature Orbs hits every enemy legend.",
                (0, 14), (506, 1), (518, 1), (521, 2), (1000, 2), (1002, 3), (1005, 2), (1008, 2), (4004, 2), (22000, 1), (22001, 4), (22002, 2), (24001, 3), (24003, 1)),
            // #37, 31.0%
            Make(37, 31.0f, "Witching Hour", Element.Magic, "Witch Party crafts a coven; Fait draws three.",
                (0, 15), (506, 3), (507, 2), (518, 4), (519, 1), (3005, 2), (3006, 2), (4001, 1), (4003, 2), (4004, 3), (22000, 2), (23004, 3)),
            // #38, 30.1%
            Make(38, 30.1f, "Spirit Garden", Element.Nature, "Art Class crafts cheap legends; Ulgrim and Aurora Brynn are the big finishers.",
                (0, 13), (506, 3), (532, 3), (1006, 3), (2002, 1), (2005, 1), (2007, 1), (3003, 1), (3005, 2), (5000, 2), (5003, 2), (6001, 2), (16000, 2), (17001, 2), (24002, 1), (25000, 1)),
            // #39, 20.7%
            Make(39, 20.7f, "Enchanted Ward", Element.Magic, "Enchantress buffs and curses; Promotions make the player hard to kill.",
                (0, 14), (501, 1), (518, 1), (519, 2), (520, 2), (523, 1), (1001, 2), (4001, 4), (4002, 2), (4003, 2), (6003, 2), (19001, 1), (22000, 2), (23004, 3), (23005, 1)),
            // #40, 12.6%
            Make(40, 12.6f, "Petra's Ascension", Element.Shadow, "Ramp to Final Form Petra; Afterlife brings her back.",
                (0, 16), (501, 2), (519, 2), (533, 2), (1004, 2), (4002, 2), (5000, 1), (5001, 2), (5003, 1), (5007, 3), (13000, 1), (17000, 2), (22000, 2), (23005, 2)),
        };

        static Starter Make(int rank, float winRate, string name, Element element, string description, params (int id, int count)[] entries)
        {
            Starter s = Make(name, element, entries);
            s.Rank = rank;
            s.WinRate = winRate;
            s.Description = description;
            return s;
        }

        static Starter Make(string name, Element element, params (int id, int count)[] entries)
        {
            var cards = new List<int>();
            foreach (var (id, count) in entries)
                cards.AddRange(Enumerable.Repeat(id, count));
            return new Starter { Name = name, Element = element, Cards = cards };
        }
    }
}
