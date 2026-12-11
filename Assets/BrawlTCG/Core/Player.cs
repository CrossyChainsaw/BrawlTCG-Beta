using System;
using System.Collections.Generic;

namespace BrawlTCG.Core
{
    public sealed class Player
    {
        public const int StartingHealth = 50; // was 30 in the WinForms version

        /// <summary>0 = the player who takes the first turn.</summary>
        public int Index { get; }
        public string Name { get; }
        public int Health { get; private set; } = StartingHealth;
        public int MaxHealth { get; private set; } = StartingHealth;
        public int Essence { get; internal set; }
        public bool PlayedEssenceCardThisTurn { get; internal set; }
        /// <summary>
        /// Imposter (#48): Essence the opponent thinks this player spent but didn't. The opponent's screen shows
        /// <see cref="Essence"/> minus this. Back to 0 when the player's Essence refills at the start of their turn.
        /// </summary>
        public int BluffEssence { get; internal set; }
        /// <summary>The Essence the opponent sees (never below 0).</summary>
        public int ShownEssence => Math.Max(0, Essence - BluffEssence);
        /// <summary>
        /// Draws in a row this player missed (empty deck or full hand), Space Time's extra draw included. The no-draw damage
        /// equals this count: 1, then 2, then 3... Back to 0 when the player gets a card.
        /// </summary>
        public int NoDrawStreak { get; internal set; }

        /// <summary>
        /// Debug decks (offline only): the player starts every turn with at least this much Essence, whatever their
        /// Essence field holds. 0 = off. Set before the match starts.
        /// </summary>
        public int DebugTurnEssence { get; set; }

        /// <summary>Top of the deck is the last element.</summary>
        public List<Card> Deck { get; } = new List<Card>();
        public List<Card> Hand { get; } = new List<Card>();
        public List<LegendCard> PlayingField { get; } = new List<LegendCard>();
        public List<Card> DiscardPile { get; } = new List<Card>();
        public List<Card> EssenceField { get; } = new List<Card>();

        public Player(int index, string name)
        {
            Index = index;
            Name = name;
        }

        /// <summary>
        /// Fast search copies only (<see cref="Game.FastClone"/>): the cards in this player's deck and discard pile are
        /// shared with the match the copy was made from, so a card leaving them is copied first.
        /// </summary>
        internal bool TakesCopies { get; set; }

        internal Card DrawCardFromDeck()
        {
            if (Deck.Count == 0) return null;
            Card card = Deck[Deck.Count - 1];
            Deck.RemoveAt(Deck.Count - 1);
            if (TakesCopies) card = card.CopyForTake(this);
            Hand.Add(card);
            return card;
        }

        public void GainEssence(int gain) => Essence += gain;

        /// <summary>Staging only (<see cref="Game.StageHealth"/>).</summary>
        internal void SetHealth(int health, int maxHealth)
        {
            MaxHealth = maxHealth;
            Health = health;
        }

        public void BoostMaxHealth(int amount)
        {
            MaxHealth += amount;
            Health += amount;
        }

        public void GainHealth(int heal)
        {
            if (heal <= 0) return;
            Health = Math.Min(MaxHealth, Health + heal);
        }

        public void LoseHealth(int damage)
        {
            if (damage <= 0) return;
            Health = (int)Math.Max(int.MinValue / 2, (long)Health - damage);
        }

        public override string ToString() => Name;
    }
}
