using System;
using System.Collections.Generic;

namespace BrawlTCG.Core
{
    /// <summary>
    /// The random generator of a search copy. Counts how often it is used, so a search can tell a move with a random
    /// result from one that always comes out the same.
    /// </summary>
    public sealed class SearchRandom : Random
    {
        ulong _state;
        public int Uses { get; private set; }

        public SearchRandom(int seed) : base(0) => _state = ((ulong)(uint)seed + 1) * 0x9E3779B97F4A7C15UL;

        ulong NextBits()
        {
            Uses++;
            _state += 0x9E3779B97F4A7C15UL;
            ulong z = _state;
            z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
            z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
            return z ^ (z >> 31);
        }

        public override int Next() => (int)(NextBits() >> 33) % int.MaxValue;
        public override int Next(int maxValue) => maxValue <= 1 ? 0 : (int)((NextBits() >> 32) * (ulong)maxValue >> 32);
        public override int Next(int minValue, int maxValue) => minValue + Next(maxValue - minValue);
        public override double NextDouble() => Sample();
        protected override double Sample() => (NextBits() >> 11) * (1.0 / (1UL << 53));
    }

    public sealed partial class Game
    {
        /// <summary>Stands in for every card the viewer can't see. Never played, never read.</summary>
        static readonly Card HiddenCard = CardCatalogue.Create(EssenceCardId);

        /// <summary>The generator's use count (search copies made by <see cref="FairView"/> / <see cref="FastClone"/> only).</summary>
        internal int RandomUses => Rng is SearchRandom r ? r.Uses : 0;

        /// <summary>
        /// The match as <paramref name="viewer"/> sees it, and nothing more:
        /// <list type="bullet">
        /// <item>the opponent's hand and deck are blanks: only how many cards there are is kept;</item>
        /// <item>an opposing Imposter decoy is the legend it looks like, and the opponent's Essence is what they show;</item>
        /// <item>the viewer's own deck is shuffled: they know what is left in it, not the order.</item>
        /// </list>
        /// A bot that only ever gets this can't cheat, whatever it does with it.
        /// </summary>
        public Game FairView(int viewer, int seed)
        {
            Game view = FastClone(seed);
            Player them = view._players[1 - viewer];
            for (int i = 0; i < them.Hand.Count; i++) them.Hand[i] = HiddenCard;
            for (int i = 0; i < them.Deck.Count; i++) them.Deck[i] = HiddenCard;
            foreach (LegendCard legend in them.PlayingField) legend.ImposterSource = null;
            them.Essence = them.ShownEssence;
            them.BluffEssence = 0;
            view.ShuffleForSearch(viewer);
            return view;
        }

        internal void ShuffleForSearch(int player) => ShuffleDeck(_players[player]);

        /// <summary>
        /// A quick search copy. Only what a move can change is copied (the field and the hands); cards in the decks and
        /// piles are shared with this match and copied the moment they leave (see <see cref="Player.TakesCopies"/>).
        /// The deck order is kept: only use it on a <see cref="FairView"/> or a copy of one.
        /// </summary>
        internal Game FastClone(int seed)
        {
            var players = new Player[2];
            var copy = new Game(players, new SearchRandom(seed));
            Dictionary<LegendCard, LegendCard> stalkedMap = null;

            for (int i = 0; i < 2; i++)
            {
                Player src = _players[i];
                var p = new Player(src.Index, src.Name) { TakesCopies = true };
                p.SetHealth(src.Health, src.MaxHealth);
                p.Essence = src.Essence;
                p.PlayedEssenceCardThisTurn = src.PlayedEssenceCardThisTurn;
                p.BluffEssence = src.BluffEssence;
                p.NoDrawStreak = src.NoDrawStreak;
                p.DebugTurnEssence = src.DebugTurnEssence;
                players[i] = p;
                p.Deck.AddRange(src.Deck);
                p.DiscardPile.AddRange(src.DiscardPile);
                p.EssenceField.AddRange(src.EssenceField);
                foreach (Card c in src.Hand) p.Hand.Add(ReferenceEquals(c, HiddenCard) ? c : c.CopyForTake(p));
                foreach (LegendCard c in src.PlayingField)
                {
                    var legend = (LegendCard)c.CopyForTake(p);
                    foreach (Card s in c.StackedCards) legend.StackedCards.Add(s.CopyForTake(p, s.Owner == null ? null : players[s.Owner.Index] ?? p));
                    if (c.ImposterSource != null) legend.ImposterSource = (BattleCard)c.ImposterSource.CopyForTake(p);
                    if (c.Stalked.Count > 0) (stalkedMap ??= new Dictionary<LegendCard, LegendCard>())[c] = legend;
                    p.PlayingField.Add(legend);
                }
            }
            if (stalkedMap != null)
                foreach (KeyValuePair<LegendCard, LegendCard> pair in stalkedMap)
                    foreach ((LegendCard target, int turn) in pair.Key.Stalked)
                    {
                        // Only legends still on the field matter: find the target's copy by its tile.
                        Player side = target.Owner == null ? null : _players[target.Owner.Index];
                        int at = side == null ? -1 : side.PlayingField.IndexOf(target);
                        if (at >= 0) pair.Value.Stalked.Add((players[side.Index].PlayingField[at], turn));
                    }

            copy.ActiveIndex = ActiveIndex;
            copy.ActiveStageOwner = ActiveStageOwner == null ? null : players[ActiveStageOwner.Index];
            copy.ActiveStage = ActiveStage == null ? null : (StageCard)ActiveStage.CopyForTake(copy.ActiveStageOwner);
            copy.DrawCardStartTurn = DrawCardStartTurn;
            copy.IsStarted = IsStarted;
            copy.IsOver = IsOver;
            copy.Winner = Winner == null ? null : players[Winner.Index];
            copy.TurnNumber = TurnNumber;
            copy.StartingHandRedraw = StartingHandRedraw;
            copy.ChoosingStartingHands = ChoosingStartingHands;
            copy._chosenStartingHand[0] = _chosenStartingHand[0];
            copy._chosenStartingHand[1] = _chosenStartingHand[1];
            if (_redrawRng != null) copy._redrawRng = new Random[] { copy.Rng, copy.Rng };
            return copy;
        }
    }
}
