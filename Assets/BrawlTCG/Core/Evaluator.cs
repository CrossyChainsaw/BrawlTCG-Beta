using System;
using System.Linq;

namespace BrawlTCG.Core
{
    /// <summary>
    /// The Expert bot's position score: the same kinds of things <see cref="Bot.Evaluate"/> looks at, plus a few more,
    /// each with a weight. The weights are not guessed: they are tuned by self-play in the simulator (games against the
    /// other bots), so after card changes they can be tuned again instead of rewritten. Nothing here names a card.
    /// </summary>
    public sealed class Evaluator
    {
        public enum W
        {
            HealthScale, LowHealth20, LowHealth10,
            Essence, EssenceOver9, Hand, HandOver10, HandAffordable,
            LegendBase, LegendHealth, LegendMissingHealth, LegendPower, Armor, Potential, Weapons,
            Protected, Burn, Bleed, Stun, Frozen, Ability, Engine,
            EmptyField, Stage, DeckLow,
            Count,
        }

        /// <summary>The starting weights: <see cref="Bot.Evaluate"/>'s numbers, the new features at 0.</summary>
        public static readonly double[] Baseline =
        {
            1.2, 0.5, 1.0,
            2.2, 0.3, 1.3, 0.3, 0,
            4, 0.55, 0.05, 0, 2.5, 1.1, 0.4,
            1, 1.5, 2, 1.5, 3, 2, 0.6,
            0.8, 2, 0,
        };

        /// <summary>The weights found by tuning (see the simulator's "tune" command). Used by the Expert level.</summary>
        public static readonly double[] Tuned = (double[])Baseline.Clone();

        public readonly double[] Weights;

        public Evaluator(double[] weights)
        {
            if (weights.Length != (int)W.Count) throw new ArgumentException($"Expected {(int)W.Count} weights.");
            Weights = weights;
        }

        double this[W w] => Weights[(int)w];

        public double Evaluate(Game game, int me)
        {
            Player mine = game.Players[me], theirs = game.Players[1 - me];
            if (game.IsOver) return game.Winner == mine ? 1e6 - game.TurnNumber : -1e6 + game.TurnNumber;

            double score = PlayerHealth(mine.Health) - PlayerHealth(theirs.Health);
            score += Side(game, mine) - Side(game, theirs);

            // An empty field lets the other side hit the player directly.
            if (theirs.PlayingField.Count == 0) score += this[W.EmptyField] * mine.PlayingField.Sum(l => Bot.StrikeDamage(game, l, ignoreUsed: true));
            if (mine.PlayingField.Count == 0) score -= this[W.EmptyField] * theirs.PlayingField.Sum(l => Bot.StrikeDamage(game, l, ignoreUsed: true));

            if (game.ActiveStage != null) score += game.ActiveStageOwner == mine ? this[W.Stage] : -this[W.Stage];
            return score;
        }

        double PlayerHealth(int hp)
        {
            double v = hp;
            if (hp < 20) v -= (20 - hp) * this[W.LowHealth20];
            if (hp < 10) v -= (10 - hp) * this[W.LowHealth10];
            return v * this[W.HealthScale];
        }

        double Side(Game game, Player p)
        {
            int essence = p.EssenceField.Count;
            double v = Math.Min(essence, 9) * this[W.Essence] + Math.Max(0, essence - 9) * this[W.EssenceOver9];
            int hand = p.Hand.Count;
            v += Math.Min(hand, 10) * this[W.Hand] + Math.Max(0, hand - 10) * this[W.HandOver10];
            // Cards it can pay for next turn: a hand it can use, not just a big one.
            v += p.Hand.Count(c => c is EssenceCard || c.Cost <= essence + 1) * this[W.HandAffordable];
            // The deck-out clock: each card short of 10 left in the deck.
            v -= Math.Max(0, 10 - p.Deck.Count) * this[W.DeckLow];
            foreach (LegendCard l in p.PlayingField) v += Legend(game, l);
            return v;
        }

        double Legend(Game game, LegendCard l)
        {
            double v = this[W.LegendBase];
            if (l.IsImposter) return v + 0.55 + l.Armor * this[W.Armor];
            v += Math.Max(0, l.CurrentHP) * this[W.LegendHealth] + Math.Max(0, l.BaseHealth - l.CurrentHP) * this[W.LegendMissingHealth];
            v += Math.Max(0, l.Power) * this[W.LegendPower];
            v += l.Armor * this[W.Armor];
            v += Bot.Potential(game, l) * this[W.Potential];
            v += l.StackedWeapons.Count() * this[W.Weapons];
            if (l.IsProtected) v += this[W.Protected];
            if (l.IsBurned) v -= this[W.Burn];
            if (l.IsBleeding) v -= this[W.Bleed];
            if (l.IsStunned && l.Owner != game.ActivePlayer) v -= this[W.Stun];
            if (l.IsFrozen) v -= this[W.Frozen];
            if (l.WhileInPlayEffect != null) v += this[W.Ability];
            v += l.GrantedEffects.Count() * this[W.Ability];
            v += l.Attacks.Count(a => a.Kind == AttackKind.Craft || a.Kind == AttackKind.Draw || a.Kind == AttackKind.Summon) * this[W.Engine];
            return v;
        }
    }
}
