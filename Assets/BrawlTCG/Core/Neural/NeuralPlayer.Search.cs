using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace BrawlTCG.Core
{
    /// <summary>
    /// Thinking ahead. First the whole turn: a beam search over lines of moves, judged by the network. A line stops at a
    /// move with a random result, worth its average, since the plan is made again once the result is known. Then the
    /// opponent: the best lines are played on against hands the opponent could hold (<see cref="DeckGuess"/>), with the
    /// network choosing their moves, and the line that holds up best is played.
    /// </summary>
    public sealed partial class NeuralPlayer
    {
        /// <summary>Positions kept at every depth of the turn.</summary>
        public int Beam { get; set; } = 8;
        public int MaxDepth { get; set; } = 16;
        /// <summary>Lines played on through the opponent's reply; 1 or fewer = no replies.</summary>
        public int Lines { get; set; } = 8;
        /// <summary>Different hidden hands every surviving line is played against.</summary>
        public int Worlds { get; set; } = 24;
        /// <summary>Turns played on after this one: 1 = the opponent's reply, 2 = and my next turn, ...</summary>
        public int TurnsAhead { get; set; } = 1;
        /// <summary>How much the network's direct judgement counts next to the played-out replies, as a number of worlds.</summary>
        public double JudgeWeight { get; set; } = 4;
        /// <summary>No new replies are started after this many milliseconds for one decision (0 = no limit).</summary>
        public int MaxMilliseconds { get; set; }

        sealed class Node
        {
            public Game State;      // after Move
            public Node Parent;
            public GameCommand Move;
            public double Value;
            public bool Random;
        }

        /// <summary>Training: how many turn plans were made so far, and what the last one thought of its chances (the
        /// played-out replies mixed with the network's own judgement), a better estimate than the network alone.</summary>
        public int Plans { get; private set; }
        public double PlanValue { get; private set; }

        readonly List<(GameCommand move, long before)> _plan = new List<(GameCommand, long)>();
        int _planTurn = -1;

        GameCommand Think(Game view)
        {
            if (_planTurn == view.TurnNumber && _plan.Count > 0)
            {
                (GameCommand move, long before) = _plan[0];
                if (before == KeyOf(view) && view.Validate(move) == null)
                {
                    _plan.RemoveAt(0);
                    return move;
                }
            }
            _plan.Clear();
            _planTurn = view.TurnNumber;
            var clock = Stopwatch.StartNew();
            List<Node> lines = TurnLines(view);
            if (lines.Count == 0) return GameCommand.EndTurn(Me);
            Node best = lines[0];
            PlanValue = best.Value;
            if (lines.Count > 1 && best.Value < 1) best = BestAgainstReplies(view, lines, clock);
            Plans++;

            var path = new List<Node>();
            for (Node n = best; n.Parent != null; n = n.Parent) path.Add(n);
            path.Reverse();
            foreach (Node n in path) _plan.Add((n.Move, KeyOf(n.Parent.State)));
            GameCommand first = _plan[0].move;
            _plan.RemoveAt(0);
            return first;
        }

        /// <summary>The best ways to play this turn, best first: each ends the turn, wins, or stops at a random result.</summary>
        List<Node> TurnLines(Game view)
        {
            var beam = new List<Node> { new Node { State = view } };
            var seen = new HashSet<long> { KeyOf(view) };
            var lines = new List<Node>();
            for (int depth = 0; depth < MaxDepth && beam.Count > 0; depth++)
            {
                var next = new List<Node>();
                foreach (Node node in beam)
                    foreach (Scored s in ScoreMoves(node.State, Me, RandomTries))
                    {
                        var child = new Node { State = s.After, Parent = node, Move = s.Move, Value = s.Value, Random = s.Random };
                        if (s.After.IsOver || s.Random || s.Move.Type == CommandType.EndTurn) lines.Add(child);
                        else if (seen.Add(KeyOf(s.After))) next.Add(child);
                    }
                if (lines.Any(l => l.State.IsOver && !l.Random && l.Value >= 1)) break; // a sure win: look no further
                next.Sort((a, b) => b.Value.CompareTo(a.Value));
                if (next.Count > Beam) next.RemoveRange(Beam, next.Count - Beam);
                beam = next;
            }
            lines.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (lines.Count > Math.Max(1, Lines)) lines.RemoveRange(Math.Max(1, Lines), lines.Count - Math.Max(1, Lines));
            return lines;
        }

        Node BestAgainstReplies(Game view, List<Node> lines, Stopwatch clock)
        {
            var guess = new DeckGuess(view, 1 - Me);
            var sum = new double[lines.Count];
            var alive = Enumerable.Range(0, lines.Count).ToList();
            int worlds = 0;
            while (worlds < Worlds && alive.Count > 1)
            {
                if (worlds > 0 && MaxMilliseconds > 0 && clock.ElapsedMilliseconds > MaxMilliseconds) break;
                int seed = _rng.Next(); // every line meets the same hands, so they differ only by the line
                foreach (int i in alive) sum[i] += PlayOn(lines[i], guess, seed);
                worlds++;
                // Halve the field as the results firm up.
                if (worlds == Worlds / 4 || worlds == Worlds / 2)
                    alive = alive.OrderByDescending(i => sum[i] + JudgeWeight * lines[i].Value).Take((alive.Count + 1) / 2).ToList();
            }
            int top = alive.OrderByDescending(i => sum[i] + JudgeWeight * lines[i].Value).First();
            PlanValue = (sum[top] + JudgeWeight * lines[top].Value) / (worlds + JudgeWeight);
            return lines[top];
        }

        /// <summary>Plays a line's last move and the turns after it in one possible world; the chance to win at the end.</summary>
        double PlayOn(Node line, DeckGuess guess, int seed)
        {
            Game g = line.Parent.State.FastClone(seed);
            guess.Deal(g, 1 - Me, new SearchRandom(seed ^ 0x5bd1e995));
            g.ShuffleForSearch(Me);
            g.TryApply(line.Move);
            FinishTurn(g, Me);
            for (int t = 0; t < TurnsAhead && !g.IsOver; t++) FinishTurn(g, g.ActiveIndex);
            return WinChance(g, Me);
        }

        /// <summary>The active player, if it is <paramref name="player"/>, plays their turn out one best move at a time, seeing only their own side.</summary>
        void FinishTurn(Game g, int player)
        {
            for (int guard = 0; !g.IsOver && g.ActiveIndex == player; guard++)
            {
                GameCommand best = GameCommand.EndTurn(player);
                double value = -1;
                if (guard < 25)
                    foreach (Scored s in ScoreMoves(g.FairView(player, _rng.Next()), player, 2))
                        if (s.Value > value) { value = s.Value; best = s.Move; }
                if (g.TryApply(best) != null) g.TryApply(GameCommand.EndTurn(player));
            }
        }

        /// <summary>Names a position by what the player sees, whatever order the moves came in.</summary>
        long KeyOf(Game game)
        {
            Observation o = _scratch.Seen;
            o.Read(game, Me);
            unchecked
            {
                long key = 17;
                for (int i = 0; i < o.SparseCount; i++) key += (o.SparseIndex[i] + 1) * -7046029254386353131L ^ (long)(o.SparseValue[i] * 7919) * 0x2545F4914F6CDD1DL;
                for (int l = 0; l < o.LegendCount; l++)
                {
                    long h = o.LegendSlot[l] * 31 + (o.LegendMine[l] ? 1 : 0) + 7;
                    for (int i = l * Observation.LegendSize, end = i + Observation.LegendSize; i < end; i++) h = h * 1000003 + BitConverter.SingleToInt32Bits(o.Legends[i]);
                    key = key * 31 + h;
                }
                for (int i = 0; i < o.Globals.Length; i++) key = key * 1000003 + BitConverter.SingleToInt32Bits(o.Globals[i]);
                return key;
            }
        }
    }
}
