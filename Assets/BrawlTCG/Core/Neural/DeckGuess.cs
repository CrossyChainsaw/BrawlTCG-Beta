using System;
using System.Collections.Generic;
using System.Linq;

namespace BrawlTCG.Core
{
    /// <summary>
    /// What the opponent could be holding, guessed the way a player would: from the cards they have shown, and from
    /// knowing which decks people play (the game's own decks). Never looks at their real hand or deck.
    /// </summary>
    sealed class DeckGuess
    {
        /// <summary>How much less likely a deck gets for every card shown that isn't in it (their own version of a deck).</summary>
        const double NotInDeck = 0.12;

        static readonly List<Dictionary<int, int>> Known =
            StarterDecks.Premade.Select(s => s.Cards.GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count())).ToList();
        static readonly Card[] Cards = CardCatalogue.All.Where(c => !(c is EssenceCard)).ToArray();

        readonly Dictionary<int, int> _shown = new Dictionary<int, int>();
        readonly double[] _weight = new double[Known.Count];
        readonly bool _fitsKnown;
        readonly HashSet<Element> _elements = new HashSet<Element>();

        /// <param name="view">A <see cref="Game.FairView"/>.</param>
        public DeckGuess(Game view, int them)
        {
            Player p = view.Players[them];
            foreach (Card c in p.DiscardPile) Show(c);
            foreach (LegendCard l in p.PlayingField)
            {
                Show(l);
                foreach (Card c in l.StackedCards) if (c.Owner == p) Show(c);
            }
            // The first Essence on the field is the one everybody starts with.
            for (int i = 1; i < p.EssenceField.Count; i++) Show(p.EssenceField[i]);
            if (view.ActiveStage != null && view.ActiveStageOwner == p) Show(view.ActiveStage);

            double best = double.MinValue;
            var log = new double[Known.Count];
            int fewest = int.MaxValue;
            for (int d = 0; d < Known.Count; d++)
            {
                int odd = 0;
                foreach (KeyValuePair<int, int> s in _shown)
                {
                    int have = Known[d].TryGetValue(s.Key, out int n) ? n : 0;
                    odd += Math.Max(0, s.Value - have);
                    // More copies in the deck: more likely to have seen this many.
                    if (have > 0) log[d] += Math.Min(s.Value, have) * Math.Log(have / 4.0);
                }
                log[d] += odd * Math.Log(NotInDeck);
                fewest = Math.Min(fewest, odd);
                best = Math.Max(best, log[d]);
            }
            for (int d = 0; d < log.Length; d++) _weight[d] = Math.Exp(log[d] - best);
            _fitsKnown = fewest <= 2;
        }

        void Show(Card c)
        {
            if (c.CraftedBy != null) return; // marked on the card: it didn't come from the deck
            _shown[c.Id] = (_shown.TryGetValue(c.Id, out int n) ? n : 0) + 1;
            if (!(c is EssenceCard)) _elements.Add(c.Element);
        }

        /// <summary>Deals the opponent of <paramref name="game"/> a hand and a deck they could have.</summary>
        public void Deal(Game game, int them, Random rng)
        {
            Player p = game.Players[them];
            int hidden = p.Hand.Count + p.Deck.Count; // counted now: a move can give them cards
            double roll = rng.NextDouble() * _weight.Sum();
            int pick = 0;
            while (pick < _weight.Length - 1 && (roll -= _weight[pick]) > 0) pick++;

            var pool = new List<int>(hidden + 8);
            foreach (KeyValuePair<int, int> c in Known[pick])
            {
                int left = c.Value - (_shown.TryGetValue(c.Key, out int n) ? n : 0);
                // A deck of their own: keep its Essence, but only the cards that go with what they have shown.
                if (!_fitsKnown && c.Key != 0 && !_elements.Contains(CardCatalogue.Get(c.Key).Element)) continue;
                for (int i = 0; i < left; i++) pool.Add(c.Key);
            }
            if (!_fitsKnown)
                foreach (KeyValuePair<int, int> s in _shown) // more copies of what they have shown
                    for (int i = s.Value; s.Key != 0 && i < 3; i++) pool.Add(s.Key);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            while (pool.Count < hidden)
            {
                // Short (they crafted cards, or the deck is bigger): a third Essence, else a card of their elements.
                Card c = Cards[rng.Next(Cards.Length)];
                for (int i = 0; i < 20 && _elements.Count > 0 && !_elements.Contains(c.Element); i++) c = Cards[rng.Next(Cards.Length)];
                pool.Insert(rng.Next(pool.Count + 1), rng.Next(3) == 0 ? 0 : c.Id);
            }
            int hand = p.Hand.Count, deck = p.Deck.Count, at = 0;
            p.Hand.Clear();
            p.Deck.Clear();
            for (int i = 0; i < hand; i++) p.Hand.Add(CardCatalogue.Get(pool[at++]).CopyForTake(p));
            for (int i = 0; i < deck; i++) p.Deck.Add(CardCatalogue.Get(pool[at++])); // copied when drawn
        }
    }
}
