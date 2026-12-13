using System;
using System.Collections.Generic;
using System.Linq;
using BrawlTCG.Core;

/// <summary>Decks for training: the game's own, changed versions of them, and fresh random builds (like a player's own deck).</summary>
static class TrainDecks
{
    static readonly List<List<int>> Known = StarterDecks.Premade.Concat(StarterDecks.All).Select(s => s.Cards).ToList();
    static readonly Card[] Pool = CardCatalogue.All.Where(c => !(c is EssenceCard)).ToArray();

    /// <summary>Decks that stall under Leaves From the Vine: long games, which the bot used to lose. Played more often.</summary>
    static readonly List<List<int>> Stall = Known.Where(d => d.Contains(EffectCatalogue.LeavesFromTheVineId)).ToList();
    public static double StallShare = 0; // set by gen only: the "unseen" test decks must stay the same

    public static List<int> Pick(Random rng)
    {
        double roll = rng.NextDouble();
        if (roll < StallShare && Stall.Count > 0) return rng.Next(3) == 0 ? Mutate(Stall[rng.Next(Stall.Count)], rng) : Stall[rng.Next(Stall.Count)];
        roll = rng.NextDouble();
        if (roll < 0.5) return Known[rng.Next(Known.Count)];
        if (roll < 0.85) return Mutate(Known[rng.Next(Known.Count)], rng);
        return Build(rng);
    }

    /// <summary>1 to 5 of the deck's cards (all copies) are replaced by others; sometimes the Essence count moves too.</summary>
    static List<int> Mutate(List<int> deck, Random rng)
    {
        var groups = deck.GroupBy(id => id).ToDictionary(g => g.Key, g => g.Count());
        int swaps = 1 + rng.Next(5);
        for (int i = 0; i < swaps; i++)
        {
            int[] cards = groups.Keys.Where(id => id != 0).ToArray();
            int gone = cards[rng.Next(cards.Length)];
            int n = groups[gone];
            groups.Remove(gone);
            Card old = CardCatalogue.Get(gone);
            // Half the time a similar card, else anything the deck's legends can use.
            Card[] pool = rng.Next(2) == 0 ? Pool.Where(c => c.Type == old.Type && c.Element == old.Element).ToArray() : Pool;
            for (int tries = 0; tries < 30; tries++)
            {
                Card c = pool[rng.Next(pool.Length)];
                if (groups.ContainsKey(c.Id) || (c is WeaponCard w && tries < 25 && !Usable(groups.Keys, w.Weapon))) continue;
                groups[c.Id] = n;
                break;
            }
        }
        if (rng.Next(3) == 0) groups[0] = Math.Max(10, groups[0] + rng.Next(-2, 3));
        var result = groups.SelectMany(g => Enumerable.Repeat(g.Key, g.Value)).ToList();
        while (result.Count < DeckRules.MinimumCardsToPlay) result.Add(0);
        return result;
    }

    static bool Usable(IEnumerable<int> ids, Weapon weapon) => ids.Any(id => CardCatalogue.Get(id) is LegendCard l && l.HasWeapon(weapon));

    /// <summary>One or two elements, legends that share weapons, weapons for them, a few battle cards and maybe a stage.</summary>
    static List<int> Build(Random rng)
    {
        var elements = (Element[])Enum.GetValues(typeof(Element));
        Element a = elements[rng.Next(elements.Length)], b = rng.Next(2) == 0 ? a : elements[rng.Next(elements.Length)];
        bool Fits(Card c) => c.Element == a || c.Element == b;
        var deck = new Dictionary<int, int> { [0] = 12 + rng.Next(5) };
        int size = 40 + (rng.Next(4) == 0 ? rng.Next(11) : 0);
        void Fill(Card[] pool, int cards)
        {
            for (int tries = 0; cards > 0 && tries < 60 && pool.Length > 0; tries++)
            {
                Card c = pool[rng.Next(pool.Length)];
                int n = Math.Min(cards, Math.Min(4 - deck.GetValueOrDefault(c.Id), 1 + rng.Next(4)));
                if (n <= 0) continue;
                deck[c.Id] = deck.GetValueOrDefault(c.Id) + n;
                cards -= n;
            }
        }
        Fill(Pool.Where(c => c is LegendCard && Fits(c)).ToArray(), 10 + rng.Next(5));
        Fill(Pool.Where(c => c is WeaponCard w && Fits(c) && Usable(deck.Keys, w.Weapon)).ToArray(), 6 + rng.Next(5));
        if (rng.Next(3) > 0) Fill(Pool.Where(c => c is StageCard && (Fits(c) || rng.Next(4) == 0)).ToArray(), 1 + rng.Next(4));
        Fill(Pool.Where(c => c is BattleCard).ToArray(), Math.Max(0, size - deck.Values.Sum()));
        var result = deck.SelectMany(g => Enumerable.Repeat(g.Key, g.Value)).ToList();
        while (result.Count < 40) result.Add(0);
        return result;
    }
}
