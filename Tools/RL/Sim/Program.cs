using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using BrawlTCG.Core;

static partial class Program
{
    static readonly ParallelOptions Cores = new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount };
    static Dictionary<string, string> _args;
    static string Arg(string name, string fallback = null) => _args.TryGetValue(name, out string v) ? v : fallback;
    static int Int(string name, int fallback) => Arg(name) is string s ? int.Parse(s) : fallback;
    static double Num(string name, double fallback) => Arg(name) is string s ? double.Parse(s) : fallback;

    static int Main(string[] a)
    {
        _args = new Dictionary<string, string>();
        for (int i = 1; i + 1 < a.Length; i += 2) _args[a[i].TrimStart('-')] = a[i + 1];
        switch (a.Length > 0 ? a[0] : "")
        {
            case "check": return Check();
            case "speed": return Speed();
            case "judge": // prints the network's answer for the first positions of a data file (compared with train.py)
            {
                NeuralNet net = LoadNet(Arg("net")); var sc = new NeuralNet.Scratch(net); var rng = new Random(3);
                using var w = new StreamWriter(Arg("out") + ".txt"); var all = new Samples();
                for (int i = 0; i < 20; i++)
                {
                    Game g = NewGame(TrainDecks.Pick(rng), TrainDecks.Pick(rng), rng);
                    var bots = new[] { Bot.Create(Bot.Level.Easy, 0, i), Bot.Create(Bot.Level.Easy, 1, i) };
                    while (!g.IsOver && g.TurnNumber < 30)
                    {
                        int who = Mover(g);
                        if (g.TryApply(bots[who].Decide(g)) != null) g.TryApply(GameCommand.EndTurn(who));
                        if (g.ChoosingStartingHands) continue;
                        sc.Seen.Read(g, who); all.Add(Samples.Keep(sc.Seen)); w.WriteLine(net.Judge(sc.Seen, sc));
                    }
                }
                all.Save(Arg("out"));
                return 0;
            }
            case "decks": // the bots' deck pools, and whether premade decks match deck files (--compare file)
            {
                foreach (Bot.Level l in Enum.GetValues(typeof(Bot.Level)))
                    Console.WriteLine($"{l}: {string.Join(", ", StarterDecks.ForLevel(l).Select(d => $"{d.Name} {d.Stars}*"))}");
                foreach (var d in StarterDecks.Premade) { string bad = DeckRules.ValidateForPlay(d.Cards); if (bad != null) Console.WriteLine($"INVALID {d.Name}: {bad}"); }
                if (Arg("compare") != null)
                    foreach (var (name, cards) in DeckSet(Arg("compare")))
                    {
                        var d = StarterDecks.Find(name);
                        if (d != null) Console.WriteLine($"{name}: {(d.Cards.OrderBy(x => x).SequenceEqual(cards.OrderBy(x => x)) ? "same cards as the file" : "DIFFERENT")} ({d.Cards.Count})");
                    }
                return 0;
            }
            case "cards": // id, type, element, cost, name, art key, short text (for pictures of decks)
                foreach (var c in CardCatalogue.All)
                    Console.WriteLine($"{c.Id}\t{c.Type}\t{c.Element}\t{c.Cost}\t{c.Name}\t{c.Art}\t{(c is LegendCard l ? $"{l.Power}/{l.BaseHealth} {l.WeaponText()}" : c is WeaponCard w ? w.Weapon.ToString() : "")}");
                return 0;
            case "info":
                Console.WriteLine($"{Observation.CardSlots} {Observation.LegendSize} {Observation.GlobalSize} {Observation.Groups}");
                // The card in every slot of the network, so a network can be carried over to a new card list.
                Console.WriteLine(string.Join(",", CardCatalogue.All.Select(c => c.Id).OrderBy(id => id).Where(id => Observation.SlotOf(id) < Observation.CardSlots - 1)));
                return 0;
            case "boot": return Generate(bots: true);
            case "gen": return Generate(bots: false);
            case "duel": return Duel();
            default: Console.WriteLine("check | speed | info | boot | gen | duel"); return 1;
        }
    }

    static NeuralNet LoadNet(string path) { using var f = File.OpenRead(path); return NeuralNet.Load(f); }

    static Game NewGame(List<int> d0, List<int> d1, Random rng)
    {
        var g = new Game("A", DeckRules.Shuffle(d0, rng), "B", DeckRules.Shuffle(d1, rng), rng.Next()) { StartingHandRedraw = true };
        g.Start();
        return g;
    }

    static int Mover(Game g) => g.ChoosingStartingHands ? (g.HasChosenStartingHand(0) ? 1 : 0) : g.ActiveIndex;

    static string Strip(string fingerprint) => System.Text.RegularExpressions.Regex.Replace(fingerprint, @" d[0-9.]* ", " d ");

    // ───────────── check: fast copies behave like full copies, and nothing leaks ─────────────

    static int Check()
    {
        int positions = 0, moves = 0, bad = 0, leaks = 0, missing = 0, engine = 0, decoys = 0;
        int games = Int("games", 300);
        Parallel.For(0, games, Cores, gi =>
        {
            var rng = new Random(gi);
            Game g = NewGame(TrainDecks.Pick(rng), TrainDecks.Pick(rng), rng);
            var seen = new Observation(); var seen2 = new Observation();
            for (int st = 0; st < 600 && !g.IsOver; st++)
            {
                int who = Mover(g);
                if (g.ChoosingStartingHands) { g.TryApply(GameCommand.RedrawStartingHand(who, rng.Next(128))); continue; }
                string before = g.StateFingerprint();
                List<GameCommand> all = NeuralPlayer.Moves(g);
                foreach (GameCommand old in Bot.LegalMoves(g)) if (!(old.Type == CommandType.PlayStage && g.ActivePlayer.Hand[old.HandIndex] is StageCard same && NeuralPlayer.SameStageAgain(g, g.ActivePlayer, same)) && !all.Any(m => m.Serialize() == old.Serialize())) if (Interlocked.Increment(ref missing) < 6) Console.WriteLine($"missing {old} ({(old.HandIndex >= 0 ? g.ActivePlayer.Hand[old.HandIndex].Name : "")})");
                // Against the normal engine: a full copy and a fast copy of it, as long as nothing random happens.
                {
                    Game full = g.CloneForSearch(rng.Next()), fast = full.FastClone(rng.Next());
                    for (int k = 0; k < 12 && !full.IsOver; k++)
                    {
                        List<GameCommand> next = NeuralPlayer.Moves(full);
                        GameCommand n = next[rng.Next(next.Count)];
                        Game probe = fast.FastClone(1);
                        probe.TryApply(n);
                        if (probe.RandomUses > 0) continue;
                        full.TryApply(n); fast.TryApply(n);
                        Interlocked.Increment(ref engine);
                        if (full.StateFingerprint() != fast.StateFingerprint()) { if (Interlocked.Increment(ref bad) < 4) Console.WriteLine($"NOT LIKE THE ENGINE after {n}\n{full.StateFingerprint()}\n{fast.StateFingerprint()}"); break; }
                    }
                }
                Interlocked.Increment(ref positions);
                foreach (GameCommand m in all)
                {
                    // The same seed and a long line of the same moves on two kinds of copies must give the same match.
                    int seed = rng.Next();
                    Game quick = g.FastClone(seed), twice = g.FastClone(seed + 1).FastClone(seed);
                    string e1 = quick.TryApply(m), e2 = twice.TryApply(m);
                    for (int k = 0; k < 6 && !quick.IsOver; k++)
                    {
                        List<GameCommand> next = NeuralPlayer.Moves(quick);
                        GameCommand n = next[rng.Next(next.Count)];
                        quick.TryApply(n); twice.TryApply(n);
                    }
                    Interlocked.Increment(ref moves);
                    if (e1 != null || e2 != null || quick.StateFingerprint() != twice.StateFingerprint())
                        if (Interlocked.Increment(ref bad) < 4) Console.WriteLine($"DIFFERENT after {m} {e1} {e2}\n{quick.StateFingerprint()}\n{twice.StateFingerprint()}");
                }
                if (g.StateFingerprint() != before) { if (Interlocked.Increment(ref bad) < 4) Console.WriteLine($"THE MATCH CHANGED\n{before}\n{g.StateFingerprint()}"); }
                if (Strip(g.FastClone(1).StateFingerprint()) != Strip(g.CloneForSearch(1).StateFingerprint())) Interlocked.Increment(ref bad);

                // What each player sees must not depend on the other's hidden cards.
                for (int v = 0; v < 2; v++)
                {
                    Game view = g.FairView(v, rng.Next());
                    seen.Read(view, v);
                    seen2.Read(g.CloneForSearch(rng.Next(), hideHandOf: 1 - v).FairView(v, rng.Next()), v);
                    if (!Same(seen, seen2)) Interlocked.Increment(ref leaks);
                    seen2.Read(g, v);
                    if (!Same(seen, seen2))
                    {
                        // The raw match may only differ by what a decoy gives away (a fake Mastermind locks nothing).
                        if (g.Players[1 - v].PlayingField.Any(l => l.IsImposter)) Interlocked.Increment(ref decoys); else Interlocked.Increment(ref leaks);
                    }
                    Player them = view.Players[1 - v];
                    if (them.Hand.Concat(them.Deck).Any(c => c.Id != 0) || them.PlayingField.Any(l => l.IsImposter)) Interlocked.Increment(ref leaks);
                }
                // Mostly sensible random play, so games reach every kind of position.
                var useful = all.Where(m => m.Type != CommandType.EndTurn && m.Type != CommandType.DiscardCard && m.Type != CommandType.BurnWeapon).ToList();
                GameCommand pick = useful.Count > 0 && rng.Next(8) > 0 ? useful[rng.Next(useful.Count)] : all[rng.Next(all.Count)];
                g.TryApply(pick);
            }
        });
        Console.WriteLine($"{positions} positions, {moves} moves, {engine} against the engine: {bad} differences, {leaks} leaks ({decoys} decoys the raw match would give away), {missing} bot moves missing");
        // Match records (the player's games against the bot) replay to the very same match.
        int records = 0, wrong = 0;
        string tmp = Path.Combine(Path.GetTempPath(), "rlsim-record.txt");
        for (int gi = 0; gi < 40; gi++)
        {
            var rng = new Random(9000 + gi);
            var start = new Game("A", DeckRules.Shuffle(TrainDecks.Pick(rng), rng), "B", DeckRules.Shuffle(TrainDecks.Pick(rng), rng), rng.Next()) { StartingHandRedraw = true };
            MatchRecord rec = MatchRecord.Begin(start, 1);
            start.Applied += rec.Moves.Add;
            start.Start();
            var bots = new[] { Bot.Create(Bot.Level.Normal, 0, gi), Bot.Create(Bot.Level.Normal, 1, gi) };
            for (int st = 0; st < 3000 && !start.IsOver; st++)
            {
                int who = Mover(start);
                GameCommand c = start.ChoosingStartingHands ? GameCommand.RedrawStartingHand(who, rng.Next(128)) : bots[who].Decide(start.CloneForSearch(rng.Next(), 1 - who));
                if (c == null || start.TryApply(c) != null) start.TryApply(start.ChoosingStartingHands ? GameCommand.RedrawStartingHand(who, 0) : GameCommand.EndTurn(who));
            }
            rec.Winner = start.Winner?.Index ?? -1;
            rec.Save(tmp);
            if (Arg("records") is string keep) { Directory.CreateDirectory(keep); rec.Save(Path.Combine(keep, $"test{gi}.txt")); }
            Game again = MatchRecord.Load(tmp).ReplayTo(int.MaxValue);
            records++;
            if (again == null || again.StateFingerprint() != start.StateFingerprint()) wrong++;
        }
        File.Delete(tmp);
        Console.WriteLine($"{records} recorded matches replayed: {wrong} different");
        return bad + leaks > 0 ? 1 : 0;
    }

    static bool Same(Observation a, Observation b)
    {
        if (a.SparseCount != b.SparseCount || a.LegendCount != b.LegendCount || !a.Globals.SequenceEqual(b.Globals)) return false;
        var x = Enumerable.Range(0, a.SparseCount).Select(i => (a.SparseIndex[i], a.SparseValue[i])).OrderBy(t => t.Item1);
        var y = Enumerable.Range(0, b.SparseCount).Select(i => (b.SparseIndex[i], b.SparseValue[i])).OrderBy(t => t.Item1);
        if (!x.SequenceEqual(y)) return false;
        for (int i = 0; i < a.LegendCount; i++) if (a.LegendSlot[i] != b.LegendSlot[i] || a.LegendMine[i] != b.LegendMine[i]) return false;
        return a.Legends.AsSpan(0, a.LegendCount * Observation.LegendSize).SequenceEqual(b.Legends.AsSpan(0, b.LegendCount * Observation.LegendSize));
    }

    static int Speed()
    {
        var rng = new Random(5);
        Game g = NewGame(StarterDecks.Premade[0].Cards, StarterDecks.Premade[4].Cards, rng);
        var bots = new[] { Bot.Create(Bot.Level.Easy, 0, 1), Bot.Create(Bot.Level.Easy, 1, 2) };
        while (!g.IsOver && g.TurnNumber < 10) { int w = Mover(g); GameCommand c = bots[w].Decide(g); if (g.TryApply(c) != null) g.TryApply(GameCommand.EndTurn(w)); }
        void Time(string what, int n, Action body) { for (int i = 0; i < n / 5; i++) body(); var sw = Stopwatch.StartNew(); for (int i = 0; i < n; i++) body(); Console.WriteLine($"{what}: {sw.Elapsed.TotalMilliseconds * 1000 / n:F2} us"); }
        var seen = new Observation();
        Time("CloneForSearch", 20000, () => g.CloneForSearch(1));
        Time("FastClone", 100000, () => g.FastClone(1));
        Time("Observation", 100000, () => seen.Read(g, 0));
        Time("Moves", 20000, () => NeuralPlayer.Moves(g));
        if (Arg("net") != null) { NeuralNet net = LoadNet(Arg("net")); var s = new NeuralNet.Scratch(net); Time("Judge", 100000, () => net.Judge(seen, s)); }
        return 0;
    }

    // ───────────── boot / gen: games for training ─────────────

    sealed class Step { public Samples.Position Position; public double Value; public bool NewTurn; public double Planned = -1; }

    /// <summary>
    /// Plays games and writes positions with their targets. Every position a player sees after one of its own moves (and
    /// at the start of its turns) gets the TD(lambda) return: the outcome, mixed with what the network thought of the
    /// positions that came next.
    /// </summary>
    static int Generate(bool bots)
    {
        int games = Int("games", 1000), seed0 = Int("seed", 1);
        double temperature = Num("temp", 0.15), epsilon = Num("eps", 0.02), keep = Num("keep", 0.35), lambda = Num("lambda", 0.85);
        NeuralNet net = bots ? null : LoadNet(Arg("net"));
        NeuralNet[] past = (Arg("past") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries).Select(LoadNet).ToArray();
        double pastShare = Num("pastshare", 0.2), botShare = Num("botshare", 0.05), shortShare = Num("short", 0);
        TrainDecks.StallShare = Num("stall", 0.12);
        // The player's own matches against the bot (saved by the game in BotGames): some games start partway through one.
        List<MatchRecord> human = HumanGames(Arg("human"));
        double humanShare = human.Count > 0 ? Num("humanshare", 0.15) : 0;
        // Games with lookahead: both sides plan their turns the way the real bot does (cheaper settings), and what the
        // plan expects becomes the target the network learns, so it learns to see what the lookahead sees.
        double searchShare = net == null ? 0 : Num("searchshare", 0);
        string[] searchOptions = (Arg("search") ?? "TurnsAhead=1,Worlds=4,Lines=4,Beam=4,JudgeWeight=4,MaxMilliseconds=300").Split(',', StringSplitOptions.RemoveEmptyEntries);
        double searchExplore = Num("searchexplore", 0.08), planWeight = Num("planweight", 0.5);
        long searchGames = 0;
        int tries = Int("tries", 4);
        var all = new Samples();
        long turns = 0, capped = 0, firstWins = 0, steps = 0;
        var sw = Stopwatch.StartNew();
        Parallel.For(0, games, Cores, gi =>
        {
            var rng = new Random(HashCode.Combine(seed0, gi));
            List<GameCommand> script = null;
            Game g;
            if (rng.NextDouble() < humanShare)
            {
                MatchRecord rec = human[rng.Next(human.Count)];
                g = rec.NewGame();
                script = rec.Moves.Take(rng.Next(rec.Moves.Count + 1)).ToList();
            }
            else g = NewGame(TrainDecks.Pick(rng), TrainDecks.Pick(rng), rng);
            int scripted = 0;
            GameCommand Scripted() => script != null && scripted < script.Count ? script[scripted++] : null;
            // Some games start with thin decks, so that running out of cards (how stall decks win) is often close.
            if (script == null && rng.NextDouble() < shortShare)
            {
                int cut = 10 + rng.Next(26);
                foreach (Player pl in g.Players) for (int k = 0; k < cut && pl.Deck.Count > 3; k++) pl.Deck.RemoveAt(rng.Next(pl.Deck.Count));
            }
            var ai = new NeuralPlayer[2];
            var bot = new Bot[2];
            var learns = new[] { true, true };
            bool searching = !bots && rng.NextDouble() < searchShare;
            if (bots) for (int i = 0; i < 2; i++) bot[i] = Bot.Create(rng.Next(4) == 0 ? Bot.Level.Normal : Bot.Level.Easy, i, rng.Next());
            else if (searching)
            {
                Interlocked.Increment(ref searchGames);
                for (int i = 0; i < 2; i++) { ai[i] = new NeuralPlayer(net, i, rng.Next()) { RandomTries = tries, RedrawTries = 4 }; ConfigureSearch(ai[i], searchOptions); }
            }
            else
            {
                for (int i = 0; i < 2; i++) ai[i] = new NeuralPlayer(net, i, rng.Next()) { RandomTries = tries, RedrawTries = 4 };
                int other = rng.Next(2);
                double roll = rng.NextDouble();
                if (roll < pastShare && past.Length > 0) ai[other] = new NeuralPlayer(past[rng.Next(past.Length)], other, rng.Next()) { RandomTries = tries, RedrawTries = 4 };
                else if (roll < pastShare + botShare) { ai[other] = null; bot[other] = Bot.Create(Bot.Level.Normal, other, rng.Next()); learns[other] = true; }
            }
            var chain = new[] { new List<Step>(), new List<Step>() };
            var seen = new Observation();
            void Record(int p, bool newTurn)
            {
                if (g.IsOver) return;
                double value = 0.5;
                if (net != null) value = JudgeFor(p);
                var step = new Step { Value = value, NewTurn = newTurn };
                if (rng.NextDouble() < keep) { seen.Read(g.FairView(p, 1), p); step.Position = Samples.Keep(seen); }
                chain[p].Add(step);
            }
            NeuralPlayer judge = net == null ? null : new NeuralPlayer(net, 0, 1);
            double JudgeFor(int p) => judge.Judge(g.FairView(p, 1), p);

            int lastTurn = -1, guard = 0;
            while (!g.IsOver && g.TurnNumber < 200 && guard++ < 6000)
            {
                int who = Mover(g);
                GameCommand cmd;
                if (g.ChoosingStartingHands)
                {
                    cmd = Scripted() ?? (rng.Next(8) == 0 ? GameCommand.RedrawStartingHand(who, rng.Next(128))
                        : ai[who] != null ? GameCommand.RedrawStartingHand(who, ai[who].ChooseRedraw(g.FairView(who, rng.Next())))
                        : bot[who].Decide(g.CloneForSearch(rng.Next(), 1 - who)));
                    if (g.TryApply(cmd) != null) { script = null; g.TryApply(GameCommand.RedrawStartingHand(who, 0)); }
                    if (!g.ChoosingStartingHands) Record(1, true);
                    continue;
                }
                if (g.TurnNumber != lastTurn) { lastTurn = g.TurnNumber; Record(who, true); }
                if (Scripted() is GameCommand played)
                {
                    // The player's match, as it was played. A move that no longer fits (rules changed) ends the script.
                    if (g.TryApply(played) == null) { Record(who, g.ActiveIndex != who); continue; }
                    script = null;
                }
                if (searching)
                {
                    // Mostly the planned move; now and then a sampled one, so games don't all go the same way.
                    int plans = ai[who].Plans;
                    cmd = rng.NextDouble() < searchExplore ? ai[who].Sample(g.FairView(who, rng.Next()), rng, temperature, epsilon) : ai[who].Decide(g.FairView(who, rng.Next()));
                    if (ai[who].Plans != plans && chain[who].Count > 0) { Step at = chain[who][chain[who].Count - 1]; at.Value = at.Planned = ai[who].PlanValue; }
                }
                else if (ai[who] != null) cmd = ai[who].Sample(g.FairView(who, rng.Next()), rng, temperature, epsilon);
                else if (rng.NextDouble() < (bots ? 0.08 : 0.02)) { List<GameCommand> m = NeuralPlayer.Moves(g); cmd = m[rng.Next(m.Count)]; }
                else cmd = bot[who].Decide(g.CloneForSearch(rng.Next(), 1 - who));
                if (cmd == null || g.TryApply(cmd) != null) g.TryApply(GameCommand.EndTurn(who));
                Interlocked.Increment(ref steps);
                Record(who, g.ActiveIndex != who);
            }
            double win0 = g.IsOver ? (g.Winner.Index == 0 ? 1 : 0) : 0.5;
            if (!g.IsOver) Interlocked.Increment(ref capped);
            if (win0 == 1) Interlocked.Increment(ref firstWins);
            Interlocked.Add(ref turns, g.TurnNumber);
            var done = new List<Samples.Position>();
            for (int p = 0; p < 2; p++)
            {
                if (!learns[p]) continue;
                double outcome = p == 0 ? win0 : 1 - win0, ret = outcome;
                for (int i = chain[p].Count - 1; i >= 0; i--)
                {
                    Step s = chain[p][i];
                    // A position the lookahead planned from learns half from what the plan expected.
                    double target = s.Planned >= 0 ? (1 - planWeight) * ret + planWeight * s.Planned : ret;
                    if (s.Position != null) { s.Position.Target = (float)target; s.Position.Outcome = (float)outcome; done.Add(s.Position); }
                    // Crossing a turn mixes in the network's own opinion; inside a turn little has happened, so less.
                    double l = bots ? 1 : s.NewTurn ? lambda : 0.97;
                    ret = (1 - l) * s.Value + l * ret;
                }
            }
            lock (all) foreach (Samples.Position p in done) all.Add(p);
        });
        all.Save(Arg("out"));
        Console.WriteLine($"{games} games in {sw.Elapsed.TotalSeconds:F0}s ({games / sw.Elapsed.TotalSeconds:F0}/s), {all.Count} positions, {turns / (double)games:F1} turns, {steps / (double)games:F0} moves, first player wins {100.0 * firstWins / games:F1}%, {capped} capped" + (searchGames > 0 ? $", {searchGames} with lookahead" : ""));
        return 0;
    }

    /// <summary>The recorded matches in a folder that still replay under today's rules.</summary>
    static List<MatchRecord> HumanGames(string dir)
    {
        var list = new List<MatchRecord>();
        if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return list;
        int broken = 0;
        foreach (string f in Directory.GetFiles(dir, "*.txt"))
        {
            MatchRecord r = MatchRecord.Load(f);
            if (r != null && r.ReplayTo(r.Moves.Count) != null) list.Add(r); else broken++;
        }
        Console.Error.WriteLine($"player games: {list.Count}" + (broken > 0 ? $" ({broken} no longer replay)" : ""));
        return list;
    }

    // ───────────── duel: who is stronger ─────────────

    delegate GameCommand Decider(Game g, Random rng);

    /// <summary>"net:path" (one move at a time), "search:path[,options]" (the full agent) or a bot level.</summary>
    static Func<int, int, Decider> Player(string spec)
    {
        if (spec.StartsWith("net:") || spec.StartsWith("search:"))
        {
            string[] parts = spec.Substring(spec.IndexOf(':') + 1).Split(',');
            NeuralNet net = LoadNet(parts[0]);
            bool search = spec.StartsWith("search:");
            return (index, seed) =>
            {
                var ai = new NeuralPlayer(net, index, seed);
                if (search) ConfigureSearch(ai, parts.Skip(1));
                return (g, rng) => ai.Decide(g.FairView(index, rng.Next()));
            };
        }
        var level = Enum.Parse<Bot.Level>(spec);
        return (index, seed) =>
        {
            Bot bot = Bot.Create(level, index, seed);
            return (g, rng) => bot.Decide(g.CloneForSearch(rng.Next(), hideHandOf: 1 - index));
        };
    }

    static void ConfigureSearch(NeuralPlayer ai, IEnumerable<string> options)
    {
        ai.Search = true;
        foreach (string o in options)
        {
            string[] kv = o.Split('=');
            var prop = typeof(NeuralPlayer).GetProperty(kv[0]) ?? throw new ArgumentException("No option " + kv[0]);
            prop.SetValue(ai, Convert.ChangeType(kv[1], prop.PropertyType));
        }
    }

    static List<(string name, List<int> cards)> DuelDecks() => Arg("decks", "premade").Split('+').SelectMany(DeckSet).ToList();

    static List<(string name, List<int> cards)> DeckSet(string set)
    {
        if (File.Exists(set))
            return File.ReadAllLines(set).Where(l => l.Contains('|') && !l.StartsWith("#")).Select(l =>
            {
                string[] p = l.Split('|');
                var cards = new List<int>();
                foreach (string e in p[1].Split(',', StringSplitOptions.RemoveEmptyEntries)) { string[] q = e.Trim().Split(':'); cards.AddRange(Enumerable.Repeat(int.Parse(q[0]), q.Length > 1 ? int.Parse(q[1]) : 1)); }
                return (p[0].Trim(), cards);
            }).ToList();
        if (set == "unseen") { var r = new Random(424242); return Enumerable.Range(0, 32).Select(i => ("random " + i, TrainDecks.Pick(r))).ToList(); }
        if (set == "ranked") return StarterDecks.Premade.Where(s => s.Rank >= 1).Select(s => (s.Name, s.Cards)).ToList();
        if (StarterDecks.Find(set) is StarterDecks.Starter one) return new List<(string, List<int>)> { (one.Name, one.Cards) };
        int top = set == "premade" ? 99 : int.Parse(set);
        return StarterDecks.Premade.Where(s => s.Rank <= top).Select(s => (s.Name, s.Cards)).ToList();
    }

    /// <summary>Every game is played twice with the same decks and shuffles, sides swapped, so deck luck cancels out.</summary>
    static int Duel()
    {
        var a = Player(Arg("a")); var b = Player(Arg("b"));
        int pairs = Int("pairs", 200), seed0 = Int("seed", 9);
        var decks = DuelDecks();
        var focus = Arg("focus") is string f ? f.Split('+').SelectMany(DeckSet).ToList() : null;
        double wins = 0, sq = 0; int capped = 0; long turns = 0, aMoves = 0; double aMs = 0, worst = 0;
        var perDeck = new ConcurrentDictionary<string, (double w, int n)>();
        var sw = Stopwatch.StartNew();
        Parallel.For(0, pairs, new ParallelOptions { MaxDegreeOfParallelism = Int("threads", Environment.ProcessorCount) }, i =>
        {
            double pairScore = 0;
            for (int side = 0; side < 2; side++)
            {
                var rng = new Random(HashCode.Combine(seed0, i));
                var d0 = focus != null ? focus[i % focus.Count] : decks[rng.Next(decks.Count)];
                var d1 = decks[rng.Next(decks.Count)];
                while (focus != null && focus.Any(x => x.name == d1.name)) d1 = decks[rng.Next(decks.Count)];
                Game g = NewGame(d0.cards, d1.cards, rng);
                var players = side == 0 ? new[] { a(0, rng.Next()), b(1, rng.Next()) } : new[] { b(0, rng.Next()), a(1, rng.Next()) };
                int guard = 0;
                while (!g.IsOver && g.TurnNumber < 300 && guard++ < 8000)
                {
                    int who = Mover(g);
                    long t0 = Stopwatch.GetTimestamp();
                    GameCommand c = players[who](g, rng);
                    if (who == side)
                    {
                        double ms = (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency;
                        lock (perDeck) { aMs += ms; aMoves++; worst = Math.Max(worst, ms); }
                    }
                    if (c == null || g.TryApply(c) != null) g.TryApply(g.ChoosingStartingHands ? GameCommand.RedrawStartingHand(who, 0) : GameCommand.EndTurn(who));
                }
                double score = g.IsOver ? (g.Winner.Index == side ? 1 : 0) : 0.5;
                if (!g.IsOver) Interlocked.Increment(ref capped);
                Interlocked.Add(ref turns, g.TurnNumber);
                pairScore += score / 2;
                if (focus == null || side == 0) perDeck.AddOrUpdate((side == 0 ? d0 : d1).name, (score, 1), (_, v) => (v.w + score, v.n + 1));
            }
            lock (perDeck) { wins += pairScore; sq += pairScore * pairScore; }
        });
        double mean = wins / pairs, err = Math.Sqrt(Math.Max(0, sq / pairs - mean * mean) / pairs);
        Console.WriteLine($"{Arg("a")} vs {Arg("b")}: {100 * mean:F1}% +-{196 * err:F1} over {2 * pairs} games, {turns / (2.0 * pairs):F1} turns, {capped} capped, {aMs / aMoves:F1} ms/move (worst {worst:F0}), {sw.Elapsed.TotalSeconds:F0}s");
        if (Arg("detail") == "1") foreach (var kv in perDeck.OrderByDescending(k => k.Value.w / k.Value.n)) Console.WriteLine($"   {kv.Key,-24} {100 * kv.Value.w / kv.Value.n,4:F0}% of {kv.Value.n}");
        return 0;
    }
}
