using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace BrawlTCG.Core
{
    /// <summary>
    /// Plans a whole turn instead of one move at a time (used by <see cref="Bot"/> when <see cref="Bot.PlanTurns"/> is on).
    /// <list type="number">
    /// <item><b>Beam search over the turn:</b> from the current position, every legal move is tried; the best
    /// <see cref="BeamWidth"/> positions are kept and expanded again, up to <see cref="MaxDepth"/> moves. Every position
    /// reached is a way to end the turn. Positions reached twice (the same moves in another order) are kept once.</item>
    /// <item><b>The opponent's reply:</b> the best <see cref="Candidates"/> end-of-turn positions are played on through the
    /// opponent's whole next turn, <see cref="Samples"/> times, each time with their hidden hand redealt from the cards
    /// the bot hasn't seen, and played by a decent bot (one-move lookahead). Every candidate gets the same deals, so
    /// they differ only by the plan. The plan whose positions hold up best (mostly the average, a little the worst
    /// case) is chosen.</item>
    /// </list>
    /// The plan is then followed move by move. When the real game drifts from it (a random craft or draw came out
    /// differently), the rest of the turn is planned again from the real position.
    /// </summary>
    public sealed class TurnPlanner
    {
        public int BeamWidth { get; set; } = 10;
        public int MaxDepth { get; set; } = 14;
        public int Candidates { get; set; } = 6;
        public int Samples { get; set; } = 0;
        /// <summary>Tries of a move whose result is random (see <see cref="Outcome"/>).</summary>
        public int RandomSamples { get; set; } = 5;
        /// <summary>How much the worst sample counts against the average (0 = average only).</summary>
        public double WorstCaseWeight { get; set; } = 0.3;
        /// <summary>The opponent in the reply looks one move ahead (Normal) instead of playing the best single move.</summary>
        public bool StrongReply { get; set; } = true;
        /// <summary>Position score, from the point of view of the given player.</summary>
        public Func<Game, int, double> Evaluate { get; set; } = Bot.Evaluate;

        /// <summary>Debug output (the simulator's tracing): candidates and what their replies scored.</summary>
        public Action<string> Log { get; set; }

        readonly int _me;
        readonly Random _rng;

        // The plan being followed: the moves left, the card each one plays (to check it is still the same card),
        // and the position each move is expected to start from.
        readonly List<(GameCommand cmd, int cardId, string before)> _plan = new List<(GameCommand, int, string)>();
        int _planTurn = -1;

        public TurnPlanner(int me, int seed)
        {
            _me = me;
            _rng = new Random(seed);
        }

        /// <summary>The next move of the turn, or <see cref="GameCommand.EndTurn"/> when the plan is done.</summary>
        public GameCommand Next(Game game)
        {
            if (_planTurn == game.TurnNumber && _plan.Count > 0)
            {
                var (cmd, cardId, before) = _plan[0];
                if (before == Key(game, _me) && game.Validate(cmd) == null && CardOf(game, cmd) == cardId)
                {
                    _plan.RemoveAt(0);
                    return cmd;
                }
            }
            MakePlan(game);
            if (_plan.Count == 0) return GameCommand.EndTurn(_me);
            var first = _plan[0];
            _plan.RemoveAt(0);
            return first.cmd;
        }

        sealed class Node
        {
            public Game State;
            public Node Parent;
            public GameCommand Move;
            public int CardId;
            public string BeforeKey;
            public double Score;
            public int Depth;
        }

        void MakePlan(Game game)
        {
            _plan.Clear();
            _planTurn = game.TurnNumber;

            Game root = game.CloneForSearch(_rng.Next(), hideHandOf: 1 - _me);
            var start = new Node { State = root, Score = Evaluate(root, _me) };
            var all = new List<Node> { start };
            var seen = new HashSet<string> { Key(root, _me) };
            var beam = new List<Node> { start };

            for (int depth = 0; depth < MaxDepth && beam.Count > 0; depth++)
            {
                var next = new List<Node>();
                foreach (Node node in beam)
                {
                    Game s = node.State;
                    if (s.IsOver || s.ActiveIndex != _me) continue;
                    string beforeKey = Key(s, _me);
                    foreach (GameCommand move in Bot.LegalMoves(s))
                    {
                        int cardId = CardOf(s, move);
                        var (copy, score) = Outcome(s, move);
                        if (copy == null) continue;
                        if (!seen.Add(Key(copy, _me))) continue;
                        next.Add(new Node
                        {
                            State = copy, Parent = node, Move = move, CardId = cardId, BeforeKey = beforeKey,
                            Score = score, Depth = node.Depth + 1,
                        });
                    }
                }
                beam = next.OrderByDescending(n => n.Score).Take(BeamWidth).ToList();
                all.AddRange(beam);
            }

            // A won game ends the search: take the shortest winning line.
            Node win = all.Where(n => n.State.IsOver && n.State.Winner?.Index == _me).OrderBy(n => n.Depth).FirstOrDefault();
            Node best = win ?? ChooseByReply(all);
            var line = new List<Node>();
            for (Node n = best; n?.Parent != null; n = n.Parent) line.Add(n);
            line.Reverse();
            foreach (Node n in line) _plan.Add((n.Move, n.CardId, n.BeforeKey));
        }

        /// <summary>
        /// The position after a move and its score. A move with a random result (a craft, a chest, a draw) is tried
        /// <see cref="RandomSamples"/> times: it scores the average, so a lucky try doesn't make it look better than it
        /// is, and the try closest to that average is the position searched on.
        /// </summary>
        (Game state, double score) Outcome(Game s, GameCommand move)
        {
            Game first = s.CloneForSearch(_rng.Next());
            if (first.TryApply(move) != null) return (null, 0);
            Game second = s.CloneForSearch(_rng.Next());
            second.TryApply(move);
            double firstScore = Evaluate(first, _me);
            if (Key(first, _me) == Key(second, _me)) return (first, firstScore);

            var tries = new List<(Game g, double v)> { (first, firstScore), (second, Evaluate(second, _me)) };
            for (int i = 2; i < RandomSamples; i++)
            {
                Game g = s.CloneForSearch(_rng.Next());
                g.TryApply(move);
                tries.Add((g, Evaluate(g, _me)));
            }
            double mean = tries.Average(t => t.v);
            var typical = tries.OrderBy(t => Math.Abs(t.v - mean)).First();
            return (typical.g, mean);
        }

        Node ChooseByReply(List<Node> all)
        {
            // Ending the turn now competes only if it is among the best positions: the reply samples are too noisy
            // to let it win against clearly better ones (it would pass on free Essence).
            var candidates = all.OrderByDescending(n => n.Score).Take(Math.Max(1, Candidates)).ToList();
            if (candidates.Count == 1 || Samples <= 0) return candidates[0];

            int[] seeds = Enumerable.Range(0, Samples).Select(_ => _rng.Next()).ToArray();
            Node best = candidates[0];
            double bestValue = double.MinValue;
            foreach (Node c in candidates)
            {
                double sum = 0, worst = double.MaxValue;
                foreach (int seed in seeds)
                {
                    double v = Reply(c.State, seed);
                    sum += v;
                    worst = Math.Min(worst, v);
                }
                double value = (1 - WorstCaseWeight) * sum / seeds.Length + WorstCaseWeight * worst;
                Log?.Invoke($"  cand depth {c.Depth} static {c.Score:F1} reply {value:F1}: {Line(c)}");
                if (value > bestValue)
                {
                    bestValue = value;
                    best = c;
                }
            }
            return best;
        }

        /// <summary>Ends the bot's turn in a copy, lets the opponent play their whole turn, and scores the result.</summary>
        double Reply(Game position, int seed)
        {
            Game g = position.CloneForSearch(seed, hideHandOf: 1 - _me);
            if (!g.IsOver && g.ActiveIndex == _me) g.TryApply(GameCommand.EndTurn(_me));
            int them = 1 - _me;
            var opponent = new Bot(them, seed + 1) { Lookahead = StrongReply, LookaheadWidth = 4, DiscardWhenStuck = true };
            for (int guard = 0; !g.IsOver && g.ActiveIndex == them && guard < 30; guard++)
            {
                GameCommand c = opponent.Decide(g) ?? GameCommand.EndTurn(them);
                if (g.TryApply(c) != null) g.TryApply(GameCommand.EndTurn(them));
            }
            return Evaluate(g, _me);
        }

        static string Line(Node n)
        {
            var moves = new List<string>();
            for (; n?.Parent != null; n = n.Parent) moves.Add($"{n.Move.Type}#{n.CardId}");
            moves.Reverse();
            return moves.Count == 0 ? "(end turn now)" : string.Join(" > ", moves);
        }

        /// <summary>The id of the hand card a move plays (-1 for attacks and other moves).</summary>
        static int CardOf(Game game, GameCommand cmd)
        {
            if (cmd.HandIndex < 0) return -1;
            var hand = game.Players[cmd.PlayerIndex].Hand;
            return cmd.HandIndex < hand.Count ? hand[cmd.HandIndex].Id : -1;
        }

        /// <summary>
        /// The position as text, without what search copies shuffle (deck order), what doesn't matter (hand order) or
        /// what <paramref name="me"/> can't see (the opponent's hand, redealt in every copy: only its size counts):
        /// two move orders that end in the same position get the same key.
        /// </summary>
        internal static string Key(Game g, int me)
        {
            var sb = new StringBuilder(256);
            sb.Append(g.TurnNumber).Append('|').Append(g.ActiveIndex).Append('|').Append(g.ActiveStage?.Id ?? -1)
              .Append('/').Append(g.ActiveStageOwner?.Index ?? -1).Append('|').Append(g.IsOver);
            foreach (Player p in g.Players)
            {
                sb.Append("|P").Append(p.Health).Append('/').Append(p.MaxHealth).Append(" e").Append(p.Essence)
                  .Append(p.PlayedEssenceCardThisTurn ? "!" : "").Append(" es").Append(p.EssenceField.Count)
                  .Append(" d").Append(p.Deck.Count).Append(" nd").Append(p.NoDrawStreak).Append(" h");
                if (p.Index != me) sb.Append(p.Hand.Count);
                else foreach (int id in p.Hand.Select(c => c.Id).OrderBy(i => i)) sb.Append(id).Append('.');
                sb.Append(" x");
                foreach (int id in p.DiscardPile.Select(c => c.Id).OrderBy(i => i)) sb.Append(id).Append('.');
                sb.Append(" f");
                foreach (LegendCard l in p.PlayingField)
                {
                    sb.Append('@').Append(l.Slot).Append(':').Append(l.Id).Append('~').Append((int)l.Element)
                      .Append(':').Append(l.CurrentHP).Append('/').Append(l.BaseHealth).Append(':').Append(l.Power)
                      .Append(l.IsStunned ? "s" : "").Append(l.IsFrozen ? "f" : "").Append(l.IsBurned ? "b" : "")
                      .Append(l.IsBleeding ? "l" : "").Append(l.IsProtected ? "p" : "").Append(l.CanAttack ? "" : "n")
                      .Append('a').Append(l.AttacksThisTurn).Append('r').Append(l.Armor).Append('[');
                    foreach (Card c in l.StackedCards) sb.Append(c.Id).Append('.');
                    sb.Append(']');
                }
            }
            return sb.ToString();
        }
    }
}
