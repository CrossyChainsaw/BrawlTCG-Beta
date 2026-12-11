using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BrawlTCG.Core
{
    public static class DeckRules
    {
        public const int MinimumCardsToPlay = 40;
        public const int MinimumEssenceToPlay = 10;
        public const int MaxCopies = 4;
        const int EssenceId = 0;

        public static int CountCopies(IEnumerable<int> deck, int cardId) => deck.Count(id => id == cardId);

        /// <summary>
        /// Decks named DEBUG_... are for testing: they ignore the deck rules (size, Essence, copies) in offline play
        /// (vs bot, hot-seat) and can be saved as they are. Online they must follow the rules like any deck.
        /// </summary>
        public const string DebugPrefix = "DEBUG_";
        public static bool IsDebugDeck(string name) => name != null && name.StartsWith(DebugPrefix, StringComparison.Ordinal);
        /// <summary>Offline, a player using a debug deck starts every turn with this much Essence.</summary>
        public const int DebugTurnEssence = 50;

        /// <summary>Returns null if another copy may be added, otherwise why not. Debug decks take any number of copies.</summary>
        public static string CanAddCard(IList<int> deck, int cardId, string deckName = null)
        {
            if (!CardCatalogue.Exists(cardId)) return $"Unknown card {cardId}";
            if (cardId != EssenceId && !IsDebugDeck(deckName) && CountCopies(deck, cardId) >= MaxCopies)
                return $"You can only add up to {MaxCopies} copies of this card!";
            return null;
        }

        public static string ValidateForSave(IList<int> deck, string deckName = null)
        {
            // An unfinished deck can be saved (too small, too little Essence); ValidateForPlay keeps it out of matches.
            if (IsDebugDeck(deckName)) return UnknownCard(deck);
            return ValidateCards(deck);
        }

        public static string ValidateForPlay(IList<int> deck)
        {
            if (deck == null || deck.Count == 0)
                return "Your deck is empty! Please select or build a deck before playing.";
            if (deck.Count < MinimumCardsToPlay)
                return $"Your deck does not contain at least {MinimumCardsToPlay} cards. Your deck: {deck.Count}";
            if (deck.Count(id => id == EssenceId) < MinimumEssenceToPlay)
                return $"Your deck must contain at least {MinimumEssenceToPlay} Essence cards!";
            return ValidateCards(deck);
        }

        /// <summary>
        /// Offline play (vs bot, hot-seat): <see cref="ValidateForPlay"/>, except that a debug deck
        /// (<see cref="IsDebugDeck"/>) only needs a card in it.
        /// </summary>
        public static string ValidateForOfflinePlay(IList<int> deck, string deckName)
        {
            if (!IsDebugDeck(deckName)) return ValidateForPlay(deck);
            if (deck == null || deck.Count == 0)
                return "Your deck is empty! Please select or build a deck before playing.";
            return UnknownCard(deck);
        }

        static string UnknownCard(IList<int> deck)
        {
            foreach (int id in deck.Distinct())
                if (!CardCatalogue.Exists(id)) return $"Unknown card id {id} in deck.";
            return null;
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
            /// <summary>Place in the 32-deck Hard-bot round robin (1 = strongest).</summary>
            public int Rank;
            /// <summary>Win rate in that round robin, in percent.</summary>
            public float WinRate;
            /// <summary>One line on how the deck wins.</summary>
            public string Description;
            /// <summary>Set for decks that belong to one difficulty whatever their rank (the Extreme decks).</summary>
            public Bot.Level? FixedLevel;

            /// <summary>Strength in stars from the win rate: 5 for 80%+, 4 for 70-80%, 3 for 60-70%, 2 for 50-60%, 1 below 50%.</summary>
            public int Stars => WinRate >= 80 ? 5 : WinRate >= 70 ? 4 : WinRate >= 60 ? 3 : WinRate >= 50 ? 2 : 1;

            /// <summary>A starter-pool deck: handed out as a starter, never played by the bot and never unlocked.</summary>
            public bool IsStarterPool => FixedLevel == null && Rank >= StarterPoolFirstRank;

            /// <summary>
            /// The bot difficulty that plays this deck, and that you beat to unlock it: ranks 1-8 Hard, 9-16 Normal,
            /// 17-24 Easy. Starter-pool decks report Easy but are in no bot's pool.
            /// </summary>
            public Bot.Level UnlockLevel => FixedLevel ?? (Rank <= DecksPerBot ? Bot.Level.Hard : Rank <= 2 * DecksPerBot ? Bot.Level.Normal : Bot.Level.Easy);
        }

        /// <summary>Starter decks are picked from these ranks of <see cref="Premade"/>.</summary>
        public const int DecksPerBot = 8, StarterPoolFirstRank = 3 * DecksPerBot + 1, StarterPoolLastRank = 32, StarterDeckCount = 3;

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
        /// The 32 decks that ship with the game, strongest first: a 32-deck round robin with the Hard bot (1,984 games,
        /// 4 per matchup), most decks built around one strategy card played 4 times. docs/DECK_ANALYSIS_32.md has the
        /// plans and results. Ranks 1-24 are bot decks (8 per difficulty), ranks 25-32 the starter pool.
        /// </summary>
        public static readonly IReadOnlyList<Starter> Premade = new[]
        {
            // Extreme: eight decks, strongest first. Win rates are from 5,000 games with the Extreme bot (the learned one) on
            // both sides and random decks, 35 premade decks and 8 player decks (Tools/RL, 2026-12-11).
            Extreme(84.0f, "Scythe 2", Element.Shadow, "Necro Aura and Scythe Forever arm Artemis, Fait and Dark Mage; Mastermind locks the stage and Fallout resets the board.",
                (0, 14), (111, 3), (526, 4), (530, 1), (3000, 3), (4001, 3), (4002, 2), (4004, 3), (5002, 3), (23005, 4)),
            Extreme(84.0f, "Chaos Workshop", Element.Magic, "The Workshop crafts a random card every turn and chests craft more; Bats and Crows keep up the pressure.",
                (0, 13), (103, 3), (506, 4), (513, 2), (516, 3), (517, 3), (523, 3), (5010, 4), (6002, 4), (5008, 2), (20000, 3)),
            Extreme(81.0f, "Midnight Blitz", Element.Shadow, "Evil Hideout, Bats and Dander: hit first, hit hard, win by turn 11.",
                (0, 11), (104, 2), (5010, 4), (6002, 4), (5008, 2), (5004, 4), (5006, 2), (20000, 4), (25000, 3), (521, 2), (505, 2)),
            Extreme(70.0f, "Endless Vigil", Element.Nature, "50 cards, walls and Leaves From the Vine: nobody deals damage until your deck runs out.",
                (0, 15), (111, 4), (107, 4), (105, 1), (1004, 4), (1001, 3), (3008, 4), (6003, 2), (7000, 1), (510, 2), (507, 2), (544, 2), (537, 2), (524, 2), (528, 2)),
            Extreme(70.0f, "Silent Commander", Element.Cosmic, "Silent Galaxy stops every non-Cosmic legend; Astro Commander and Aurora Brynn hit.",
                (0, 14), (107, 4), (512, 2), (3001, 2), (3003, 3), (3004, 2), (3007, 2), (13003, 1), (13014, 1), (15004, 2), (15005, 1), (24002, 2), (24003, 2), (24008, 2)),
            Extreme(68.0f, "Gauntlets 1", Element.Shadow, "Caspian and Kor punch with cheap Gauntlets; Atlantis and Death's Hour soften the board for Final Form Petra.",
                (0, 16), (105, 2), (106, 3), (109, 1), (522, 2), (1004, 4), (4003, 2), (5000, 4), (5007, 2), (7000, 2), (17000, 4), (17001, 4)),
            Extreme(67.0f, "Fangwild Stall", Element.Nature, "Stall under Leaves From the Vine, grow Faerie Queens with Fangwild, then flood the board with Nature legends and weapons.",
                (0, 20), (101, 4), (111, 4), (521, 2), (533, 3), (1000, 2), (1001, 2), (1002, 2), (1004, 2), (1006, 2), (1007, 2), (1008, 4), (2007, 2), (4000, 2), (5006, 1), (18000, 4), (24001, 4), (24004, 2), (24006, 4)),
            Extreme(65.0f, "Cody Control", Element.Shadow, "Cody Travis and Tombstone remove threats; Mastermind locks the stage, Raymesis and Dark Mage win.",
                (0, 15), (500, 2), (517, 1), (525, 3), (528, 2), (530, 1), (535, 1), (4002, 2), (5001, 2), (5002, 2), (5006, 1), (13004, 2), (22001, 1), (22003, 1), (23005, 2), (24007, 1), (25000, 1)),

            // #1 (was Silent Commander, now an Extreme deck: 2 Cosmic Chest became 2 Shooting Star)
            Make(1, 83.5f, "Silent Starfall", Element.Cosmic, "Silent Galaxy stops every non-Cosmic legend; Shooting Star fetches Astro Commander and Aurora Brynn.",
                (0, 14), (107, 4), (543, 2), (3001, 2), (3003, 3), (3004, 2), (3007, 2), (13003, 1), (13014, 1), (15004, 2), (15005, 1), (24002, 2), (24003, 2), (24008, 2)),
            // #2, 75.4%
            Make(2, 75.4f, "Frostbite Blades", Element.Shadow, "Frozen Edge lets Ninja Spirit freeze a legend by burning a sword; Dullahan Jiro makes more Ninja Spirits.",
                (0, 14), (511, 2), (523, 2), (524, 1), (533, 1), (537, 2), (5003, 4), (5004, 2), (5005, 3), (5006, 1), (15001, 2), (25000, 2), (25001, 1), (25002, 3)),
            // #3, 65.3%
            Make(3, 65.3f, "Hideout Gang", Element.Shadow, "Evil Hideout gives Shadow and Wild legends +3 power; a swarm of cheap hitters.",
                (0, 13), (104, 4), (513, 1), (516, 2), (5003, 2), (5004, 2), (5005, 2), (5008, 2), (6000, 1), (6002, 3), (15001, 2), (20000, 2), (20002, 2), (25000, 2)),
            // #4, 65.3%
            Make(4, 65.3f, "Permafrost Lords", Element.Arctic, "Axe legends with Chopsicle and Permafrost freeze every target they hit; Superfan Brynn pumps.",
                (0, 14), (531, 3), (1003, 3), (2004, 2), (3003, 2), (6000, 3), (13003, 2), (13005, 2), (13006, 3), (13007, 1), (13008, 2), (13011, 1), (13012, 2)),
            // #5 (was Cody Control, now an Extreme deck: 1 Fallout and 1 Wanted became 2 Snow Globe)
            Make(5, 65.3f, "Cody's Gambit", Element.Shadow, "Cody Travis, Tombstone and Snow Globe stop threats; Mastermind locks the stage, Raymesis and Dark Mage win.",
                (0, 15), (500, 2), (517, 1), (525, 3), (528, 2), (537, 2), (4002, 2), (5001, 2), (5002, 2), (5006, 1), (13004, 2), (22001, 1), (22003, 1), (23005, 2), (24007, 1), (25000, 1)),
            // #6, 64.9%
            Make(6, 64.9f, "Scorch Axes", Element.Fire, "Big axe legends with Flashfire set every target on fire; Molten Kor brings Mustafar.",
                (0, 14), (505, 2), (508, 1), (514, 2), (1003, 2), (2002, 2), (2003, 1), (2004, 3), (5001, 2), (13000, 2), (13002, 1), (13004, 2), (13009, 3), (13010, 2), (13013, 1)),
            // #7, 63.3%
            Make(7, 63.3f, "Lance Constellation", Element.Cosmic, "Orion and Artemis with Galaxy Lances and Spark of Madness; Scythe Forever refills.",
                (0, 14), (512, 2), (526, 2), (2000, 1), (3000, 3), (3001, 3), (3005, 2), (17003, 1), (21000, 3), (21001, 1), (21002, 1), (21003, 2), (23001, 1), (23002, 2), (24002, 2)),
            // #8, 60.9%
            Make(8, 60.9f, "Fangwild Grove", Element.Nature, "Fangwild grows Nature and Magic walls every turn; Forest Guardian swings for 7.",
                (0, 14), (101, 4), (521, 2), (1000, 2), (1001, 3), (1004, 1), (1005, 2), (1008, 2), (4000, 2), (18000, 2), (18001, 2), (19000, 2), (24001, 2)),
            // #9, 60.5%
            Make(9, 60.5f, "Double Tap", Element.Shadow, "Hellshot Hattori's Double Shot, then Psycho Power or Adrenaline to fire it again.",
                (0, 14), (500, 2), (521, 2), (540, 2), (2001, 2), (3004, 1), (5004, 4), (5008, 2), (15000, 2), (15001, 3), (15003, 1), (15004, 2), (15005, 1), (25000, 2)),
            // #10, 59.7%
            Make(10, 59.7f, "Rock Bottom", Element.Wild, "Did Shaw Win Yet? crafts The Rocks; Minotaurs and stun hammers hit back.",
                (0, 14), (503, 2), (527, 3), (529, 2), (535, 2), (6000, 2), (6001, 2), (6002, 2), (6003, 2), (19001, 2), (19004, 2), (19005, 2), (19006, 1), (20000, 2)),
            // #11, 59.3%
            Make(11, 59.3f, "Knuckle Grove", Element.Nature, "Rayman's Power Punch with plenty of Gauntlets; Adrenaline punches twice.",
                (0, 14), (503, 1), (505, 1), (521, 3), (1003, 4), (1004, 2), (1008, 2), (2006, 2), (3002, 2), (13000, 2), (17001, 2), (17002, 1), (17003, 1), (17004, 3)),
            // #12, 56.0%
            Make(12, 56.0f, "Ymir's Winter", Element.Arctic, "Snowman Kor and Ymir's Breath freeze the enemy board while the Arctic legends hit.",
                (0, 15), (509, 2), (515, 2), (524, 3), (537, 2), (7000, 3), (7002, 1), (7003, 2), (7004, 2), (16001, 2), (19002, 2), (20001, 2), (24004, 2)),
            // #13, 55.2%
            Make(13, 55.2f, "Atlantis Tide", Element.Arctic, "Atlantean Ada sets Atlantis: non-Arctic legends hit for 2 less and lose 1 health a turn.",
                (0, 13), (106, 4), (502, 2), (509, 2), (510, 2), (7001, 3), (7002, 2), (7003, 2), (7004, 2), (15002, 2), (15003, 1), (16001, 2), (20001, 2), (24004, 1)),
            // #14, 54.8%
            Make(14, 54.8f, "Reef Needles", Element.Wild, "Mako's Reef sets every legend to 1 max health; Fox Spirit's Orbs and Danders pick them off.",
                (0, 14), (110, 4), (504, 4), (511, 2), (1005, 2), (5008, 2), (6001, 3), (6002, 3), (16000, 1), (19001, 2), (19004, 1), (20000, 2)),
            // #15, 53.6%
            Make(15, 53.6f, "Arcadia's Bloom", Element.Magic, "Arcadia's Pink Roses with Magic spears and greatswords; Psycho Power swings twice.",
                (0, 14), (507, 2), (540, 2), (542, 1), (1000, 2), (1007, 2), (4000, 4), (4005, 2), (18000, 2), (18001, 2), (24001, 2), (24006, 3), (25001, 2)),
            // #16, 53.2%
            Make(16, 53.2f, "Mustafar Blaze", Element.Fire, "Molten Kor brings Mustafar; Heatblast and Jhala burn through the chip damage.",
                (0, 14), (100, 4), (508, 2), (2001, 3), (2003, 2), (2004, 2), (2005, 2), (2006, 2), (13002, 2), (15000, 2), (17002, 1), (24000, 2), (25003, 2)),
            // #17, 51.6%
            Make(17, 51.6f, "Starfall Fists", Element.Cosmic, "Space Time draws extra cards; Wu Shang's Dsig hits a legend and both its neighbours.",
                (0, 13), (105, 4), (526, 1), (543, 2), (3000, 2), (3001, 2), (3002, 3), (4006, 2), (17003, 3), (21000, 2), (21003, 1), (22002, 1), (23002, 2), (24002, 2)),
            // #18, 51.6%
            Make(18, 51.6f, "Eclipse Ascendant", Element.Arctic, "Arctic walls and Owl Spirits; Full Eclipse gives them +5/+5.",
                (0, 15), (109, 4), (509, 1), (515, 2), (537, 1), (7000, 2), (7001, 2), (7002, 2), (7003, 2), (7004, 2), (16001, 2), (19002, 2), (20001, 2), (24004, 1)),
            // #19, 48.4%
            Make(19, 48.4f, "Witching Hour", Element.Magic, "Witch Party crafts a coven; Fait draws three and Star Speaker crafts Shooting Stars.",
                (0, 15), (506, 3), (518, 3), (542, 1), (543, 1), (3006, 2), (4001, 1), (4004, 3), (4006, 2), (21000, 1), (22000, 2), (22001, 2), (22002, 1), (23004, 3)),
            // #20, 45.6%
            Make(20, 45.6f, "Arrow Storm", Element.Arctic, "Bow legends with Empress' Favor burn and stun; Forest Spirits and Art Class fill the board.",
                (0, 14), (502, 2), (509, 1), (510, 2), (532, 2), (537, 1), (1005, 2), (1006, 3), (7002, 2), (7004, 3), (16000, 2), (16001, 2), (16002, 2), (24005, 2)),
            // #21, 45.2%
            Make(21, 45.2f, "Armored Glass", Element.Fire, "Full Armor keeps glass cannons like Jhala and Astro Commander alive; Wanted draws the hits.",
                (0, 14), (534, 1), (535, 2), (536, 3), (541, 2), (2004, 3), (3004, 2), (3008, 2), (5008, 2), (13002, 2), (15004, 2), (18000, 2), (20002, 1), (25003, 2)),
            // #22, 44.8%
            Make(22, 44.8f, "Matrix Breakers", Element.Cosmic, "Witch Scarlet sets Matrix to cancel the enemy stage; Breaker Shang crafts Cosmic cards.",
                (0, 14), (102, 4), (512, 2), (3002, 2), (3003, 2), (3005, 3), (3006, 3), (13003, 1), (13014, 2), (17003, 3), (19003, 2), (24002, 2)),
            // #23, 44.4%
            Make(23, 44.4f, "Brawlfest Bloodbath", Element.Shadow, "Brawlfest draws a card for every elimination; Blood Shard grows a survivor with every elimination.",
                (0, 13), (112, 4), (500, 2), (533, 1), (539, 3), (5000, 2), (5001, 2), (5003, 3), (5005, 2), (5006, 1), (13004, 2), (17000, 2), (24007, 1), (25000, 2)),
            // #24, 42.7%
            Make(24, 42.7f, "Priestess Shift", Element.Cosmic, "High Priestess shifts between Cosmic and Magic; Shooting Star finds her, Psycho Power swings twice.",
                (0, 14), (540, 2), (542, 2), (543, 2), (3007, 3), (4005, 2), (4006, 3), (22002, 1), (23001, 2), (23002, 2), (24002, 2), (24003, 2), (24006, 2), (24008, 1)),
            // #25, 38.7%
            Make(25, 38.7f, "Workshop Forge", Element.Fire, "Ulgrim sets The Workshop; Iron Lady's Meltdown and Seven's weapons fill the board.",
                (0, 14), (103, 4), (514, 2), (2000, 3), (2002, 3), (2007, 3), (13013, 2), (21001, 3), (23000, 2), (23003, 2), (26000, 2)),
            // #26, 36.3%
            Make(26, 36.3f, "Vine Artillery", Element.Fire, "Leaves From the Vine stops every attack; Fireballs, Bombs, Snowballs and Orbs still hit.",
                (0, 14), (111, 4), (500, 2), (502, 2), (519, 2), (541, 3), (1005, 1), (5000, 3), (6001, 2), (7002, 2), (16000, 1), (17000, 2), (19001, 2)),
            // #27, 34.7%
            Make(27, 34.7f, "Pack Howl", Element.Wild, "Danders swarm early; A-Oooooo gives every Wild legend +4 power.",
                (0, 14), (503, 1), (513, 2), (521, 2), (529, 3), (535, 1), (5008, 2), (6000, 1), (6001, 2), (6002, 4), (13001, 1), (13012, 1), (17001, 2), (19004, 1), (20000, 3)),
            // #28, 31.9%
            Make(28, 31.9f, "Comet Rising", Element.Fire, "Cheap Fire legends grow with Fury Shang and Fire Nation, then Sozin's Comet gives +5/+5.",
                (0, 14), (108, 4), (505, 2), (508, 2), (2000, 1), (2001, 2), (2004, 2), (2005, 3), (2006, 3), (13002, 2), (13010, 1), (23003, 1), (24000, 1), (25003, 2)),
            // #29, 29.4%
            Make(29, 29.4f, "Plague Alchemy", Element.Magic, "Plague Knight crafts Vials and battle cards every turn; Arcadia and Fait do the hitting.",
                (0, 14), (501, 2), (506, 2), (519, 1), (532, 1), (534, 1), (4000, 2), (4001, 1), (4003, 3), (4004, 2), (5000, 2), (17000, 2), (18000, 1), (20002, 1), (22000, 2), (23004, 1), (24006, 2)),
            // #30, 29.0%
            Make(30, 29.0f, "Temple Walls", Element.Wild, "Western Air Temple swaps health and power: Spectral Guardian and Forest Guardian hit for 28 and 13, Full Armor keeps them alive.",
                (0, 14), (113, 4), (511, 2), (535, 1), (536, 2), (1001, 3), (3008, 3), (6003, 2), (18000, 3), (18001, 2), (19000, 1), (19001, 2), (20000, 1)),
            // #31, 16.5%
            Make(31, 16.5f, "Midnight Orbs", Element.Nature, "Death's Hour sets every legend to 1 health; Deathcap's Storm, Orbs and Snowballs finish them.",
                (0, 14), (500, 1), (502, 2), (504, 4), (522, 2), (541, 1), (1000, 2), (1002, 3), (1005, 1), (1007, 2), (6001, 2), (22001, 2), (22004, 2), (24001, 2)),
            // #32, 12.9%
            Make(32, 12.9f, "Petra's Ascension", Element.Shadow, "Walls and Promotions stall until Final Form Petra lands; Afterlife brings her back.",
                (0, 16), (501, 2), (519, 2), (520, 1), (533, 2), (538, 1), (1004, 2), (4002, 1), (5000, 2), (5001, 2), (5007, 2), (6003, 2), (13004, 1), (17000, 2), (22000, 1), (23005, 1)),
        };

        static Starter Extreme(float winRate, string name, Element element, string description, params (int id, int count)[] entries)
        {
            Starter s = Make(0, winRate, name, element, description, entries);
            s.FixedLevel = Bot.Level.Extreme;
            return s;
        }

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
