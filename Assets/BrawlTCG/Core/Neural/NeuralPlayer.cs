using System;
using System.Collections.Generic;

namespace BrawlTCG.Core
{
    /// <summary>
    /// Plays with a <see cref="NeuralNet"/>: tries every move on a copy of what it can see and judges the positions.
    /// Everything it does starts from a <see cref="Game.FairView"/>, so it knows what a person in its seat would know.
    /// Not thread-safe; make one per match and player.
    /// </summary>
    public sealed partial class NeuralPlayer
    {
        public int Me { get; }
        /// <summary>Tries of a move with a random result (a craft, a draw). It is worth the average.</summary>
        public int RandomTries { get; set; } = 8;
        /// <summary>Tries per starting hand choice.</summary>
        public int RedrawTries { get; set; } = 12;
        /// <summary>A turn never has more moves than this (safety net).</summary>
        public int MaxMovesPerTurn { get; set; } = 60;

        readonly NeuralNet _net;
        readonly NeuralNet.Scratch _scratch;
        readonly SearchRandom _rng;
        int _turnSeen = -1, _movesThisTurn;

        public NeuralPlayer(NeuralNet net, int me, int seed)
        {
            _net = net;
            Me = me;
            _scratch = new NeuralNet.Scratch(net);
            _rng = new SearchRandom(seed);
        }

        /// <summary>The player's chance to win (0 to 1) in this position, as far as it can see.</summary>
        public double WinChance(Game game) => WinChance(game, Me);

        double WinChance(Game game, int player)
        {
            if (game.IsOver) return game.Winner.Index == player ? 1 : 0;
            _scratch.Seen.Read(game, player);
            return 1 / (1 + Math.Exp(-_net.Judge(_scratch.Seen, _scratch)));
        }

        /// <summary>Like <see cref="WinChance(Game)"/>, for either player (training).</summary>
        internal double Judge(Game game, int player) => WinChance(game, player);

        /// <summary>Think in whole turns and consider the opponent's reply (stronger, slower) instead of one move at a time.</summary>
        public bool Search { get; set; }

        /// <summary>The next move, or null when there is nothing to do. <paramref name="view"/> must be a <see cref="Game.FairView"/> for this player.</summary>
        public GameCommand Decide(Game view)
        {
            if (view.IsOver) return null;
            if (view.ChoosingStartingHands)
                return view.HasChosenStartingHand(Me) ? null : GameCommand.RedrawStartingHand(Me, ChooseRedraw(view));
            if (view.ActiveIndex != Me) return null;
            if (TooManyMoves(view)) return GameCommand.EndTurn(Me);
            if (Search) return Think(view);
            Scored best = default;
            best.Value = -1;
            foreach (Scored s in ScoreMoves(view, Me, RandomTries))
                if (s.Value > best.Value) best = s;
            return best.Move ?? GameCommand.EndTurn(Me);
        }

        bool TooManyMoves(Game view)
        {
            if (view.TurnNumber != _turnSeen) { _turnSeen = view.TurnNumber; _movesThisTurn = 0; }
            return ++_movesThisTurn > MaxMovesPerTurn;
        }

        /// <summary>
        /// For training games: usually a move close to the best one (the lower the temperature, the closer), now and then
        /// (<paramref name="epsilon"/>) any move, so the network also learns about positions it wouldn't choose.
        /// </summary>
        public GameCommand Sample(Game view, Random rng, double temperature, double epsilon)
        {
            if (TooManyMoves(view)) return GameCommand.EndTurn(Me);
            if (rng.NextDouble() < epsilon)
            {
                List<GameCommand> moves = Moves(view);
                return moves[rng.Next(moves.Count)];
            }
            List<Scored> scored = ScoreMoves(view, Me, RandomTries);
            double top = double.MinValue;
            var logits = new double[scored.Count];
            for (int i = 0; i < logits.Length; i++)
            {
                double p = Math.Min(0.9999, Math.Max(0.0001, scored[i].Value));
                logits[i] = Math.Log(p / (1 - p));
                top = Math.Max(top, logits[i]);
            }
            double sum = 0;
            for (int i = 0; i < logits.Length; i++) sum += logits[i] = Math.Exp((logits[i] - top) / temperature);
            double roll = rng.NextDouble() * sum;
            for (int i = 0; i < logits.Length; i++)
                if ((roll -= logits[i]) <= 0) return scored[i].Move;
            return GameCommand.EndTurn(Me);
        }

        public struct Scored
        {
            public GameCommand Move;
            public double Value;
            /// <summary>A position after the move (one of its possible results when it is random).</summary>
            public Game After;
            public bool Random;
        }

        /// <summary>Every move (ending the turn included) with the chance to win after it. The game must be a view (or a copy of one) on the player's turn.</summary>
        public List<Scored> ScoreMoves(Game view, int player, int randomTries)
        {
            var scored = new List<Scored>();
            foreach (GameCommand move in Moves(view))
                if (TryMove(view, move, player, randomTries, out Scored s)) scored.Add(s);
            return scored;
        }

        bool TryMove(Game view, GameCommand move, int player, int randomTries, out Scored result)
        {
            result = default;
            int deck = view.Players[player].Deck.Count;
            Game after = view.FastClone(_rng.Next());
            if (after.TryApply(move) != null) return false;
            // Cards the opponent crafts at the start of their turn (The Workshop) are not seen, so they don't count.
            bool random = (move.Type != CommandType.EndTurn && after.RandomUses > 0) || after.Players[player].Deck.Count < deck;
            double value = WinChance(after, player);
            if (random && randomTries > 1)
            {
                for (int i = 1; i < randomTries; i++)
                {
                    Game other = view.FastClone(_rng.Next());
                    other.ShuffleForSearch(player); // another order of the deck: the real one is unknown
                    other.TryApply(move);
                    value += WinChance(other, player);
                }
                value /= randomTries;
            }
            result = new Scored { Move = move, Value = value, After = after, Random = random };
            return true;
        }

        // ───────────── Starting hand ─────────────

        /// <summary>Which starting cards to shuffle back: single changes to the choice are kept while they raise the chance to win.</summary>
        public int ChooseRedraw(Game view)
        {
            List<Card> hand = view.Players[Me].Hand;
            int[] seeds = new int[RedrawTries];
            for (int i = 0; i < seeds.Length; i++) seeds[i] = _rng.Next();
            var known = new Dictionary<int, double>();
            int best = 0;
            double bestValue = Value(0);
            for (bool better = true; better;)
            {
                better = false;
                int from = best;
                for (int i = 0; i < hand.Count; i++)
                {
                    double v = Value(from ^ (1 << i));
                    if (v <= bestValue + 0.001) continue;
                    bestValue = v;
                    best = from ^ (1 << i);
                    better = true;
                }
            }
            return best;

            double Value(int mask)
            {
                if (known.TryGetValue(mask, out double v)) return v;
                foreach (int seed in seeds)
                {
                    Game g = view.FastClone(seed);
                    g.ShuffleForSearch(Me);
                    if (!g.HasChosenStartingHand(1 - Me)) g.TryApply(GameCommand.RedrawStartingHand(1 - Me, 0));
                    g.TryApply(GameCommand.RedrawStartingHand(Me, mask));
                    v += WinChance(g);
                }
                return known[mask] = v / seeds.Length;
            }
        }

        // ───────────── Moves ─────────────

        /// <summary>Playing again the stage you already have in play only throws a card away: every stage's "when played"
        /// and "when discarded" undo each other (or worse, Sozin's Comet leaving kills legends before it comes back).</summary>
        public static bool SameStageAgain(Game game, Player me, StageCard st) =>
            game.ActiveStage != null && game.ActiveStage.Id == st.Id && game.ActiveStageOwner == me;

        /// <summary>
        /// Every sensible legal move of the active player, ending the turn included, without duplicates. More than
        /// <see cref="Bot.LegalMoves"/>: every pick for Headmaster, Shooting Star and Afterlife, more weapon burns, two
        /// kinds of tiles (next to the others or apart), and paid discards when the hand is nearly full. Never the stage already in play (<see cref="SameStageAgain"/>).
        /// </summary>
        public static List<GameCommand> Moves(Game game)
        {
            var moves = new List<GameCommand>();
            int p = game.ActiveIndex;
            Player me = game.ActivePlayer, enemy = game.InactivePlayer;
            List<LegendCard> field = me.PlayingField;
            bool full = me.Hand.Count >= Game.MaxCardsInHand - 1;
            int apart = ApartTile(me);

            for (int h = 0; h < me.Hand.Count; h++)
            {
                Card card = me.Hand[h];
                if (SeenBefore(me.Hand, h)) continue;
                if (card.Cost > me.Essence) continue;
                if (full) Add(GameCommand.DiscardCard(p, h));
                switch (card)
                {
                    case EssenceCard _: Add(GameCommand.PlayEssence(p, h)); break;
                    case StageCard st when !SameStageAgain(game, me, st): Add(GameCommand.PlayStage(p, h)); break;
                    case StageCard _: break;
                    case LegendCard picker when picker.PicksFromDeck && me.Deck.Count > 0:
                        for (int d = 0; d < me.Deck.Count; d++)
                            if (!SeenBefore(me.Deck, d)) Add(GameCommand.PlayLegend(p, h, me.Deck[d].Id));
                        break;
                    case LegendCard _:
                        Add(GameCommand.PlayLegend(p, h));
                        if (apart >= 0) Add(GameCommand.PlayLegend(p, h, tile: apart));
                        break;
                    case WeaponCard _:
                        for (int l = 0; l < field.Count; l++) Add(GameCommand.PlayWeapon(p, h, l));
                        break;
                    case BattleCard b when b.PicksFromDiscard:
                        for (int d = 0; d < me.DiscardPile.Count; d++)
                            if (me.DiscardPile[d] is LegendCard && !SeenBefore(me.DiscardPile, d)) Add(GameCommand.PlayBattle(p, h, d));
                        break;
                    case BattleCard b when b.PicksFromDeck:
                        for (int d = 0; d < me.Deck.Count; d++)
                            if (me.Deck[d] is LegendCard && !SeenBefore(me.Deck, d)) Add(GameCommand.PlayBattle(p, h, me.Deck[d].Id));
                        break;
                    case BattleCard b when !b.TargetRequired: Add(GameCommand.PlayBattle(p, h, -1)); break;
                    case BattleCard b:
                        int targets = (b.FriendlyFire ? me : enemy).PlayingField.Count;
                        for (int t = 0; t < targets; t++) Add(GameCommand.PlayBattle(p, h, t));
                        break;
                }
            }

            for (int l = 0; l < field.Count; l++)
            {
                LegendCard legend = field[l];
                for (int a = 0; a < legend.AttackCount; a++)
                    for (int f = 0; f < 2; f++)
                    {
                        bool freeze = f == 1;
                        Attack attack = Game.AttackFor(legend, a, freeze);
                        if (attack == null || game.CanUseAttack(legend, attack) != null) continue;
                        foreach (int burn in Burns(legend, attack))
                            switch (game.GetAttackMode(legend, attack))
                            {
                                case AttackMode.EnemyLegend:
                                    for (int t = 0; t < enemy.PlayingField.Count; t++) Add(GameCommand.Attack(p, l, a, t, burn, freeze));
                                    break;
                                case AttackMode.OwnLegend:
                                    for (int t = 0; t < field.Count; t++) Add(GameCommand.Attack(p, l, a, t, burn, freeze));
                                    break;
                                case AttackMode.AnyLegend:
                                    for (int t = 0; t < enemy.PlayingField.Count; t++) Add(GameCommand.Attack(p, l, a, t, burn, freeze));
                                    for (int t = 0; t < field.Count; t++) Add(GameCommand.Attack(p, l, a, Game.MaxLegendsOnField + t, burn, freeze));
                                    break;
                                default: Add(GameCommand.Attack(p, l, a, -1, burn, freeze)); break;
                            }
                    }
                for (int k = 0; k < legend.StackedCards.Count; k++)
                    if (legend.StackedCards[k] is WeaponCard && !SeenBefore(legend.StackedCards, k)) Add(GameCommand.BurnWeapon(p, l, k));
            }
            moves.Add(GameCommand.EndTurn(p));
            return moves;

            void Add(GameCommand c)
            {
                if (game.Validate(c) == null) moves.Add(c);
            }
        }

        static bool SeenBefore(List<Card> cards, int index)
        {
            int id = cards[index].Id;
            for (int i = 0; i < index; i++)
                if (cards[i].Id == id) return true;
            return false;
        }

        /// <summary>
        /// A free tile with no legend next to it, safe from attacks that hit neighbours; -1 when there is none or the
        /// first free tile (the default) already is one.
        /// </summary>
        static int ApartTile(Player me)
        {
            int first = Game.FirstFreeTile(me);
            if (first < 0 || IsApart(first)) return -1;
            for (int t = 0; t < Game.MaxLegendsOnField; t++)
                if (Game.IsTileFree(me, t) && IsApart(t)) return t;
            return -1;

            bool IsApart(int tile)
            {
                foreach (LegendCard l in me.PlayingField)
                    if (Math.Abs(l.Slot - tile) == 1) return false;
                return true;
            }
        }

        static readonly int[] NoBurnChoice = { 0 };

        /// <summary>The weapons to burn: the smart default, plus each other kind of weapon when the attack burns just one.</summary>
        static IEnumerable<int> Burns(LegendCard legend, Attack attack)
        {
            if (!Game.BurnChoiceNeeded(legend, attack)) return NoBurnChoice;
            var burns = new List<int> { Game.SmartBurnMask(legend, attack) };
            List<Game.BurnSlot> slots = Game.BurnSlots(legend, attack);
            if (slots.Count == 1 && slots[0].Amount == 1)
                foreach (int k in slots[0].Candidates)
                    if (k < 31 && !SeenBefore(legend.StackedCards, k) && !burns.Contains(1 << k)) burns.Add(1 << k);
            return burns;
        }
    }
}
