using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace BrawlTCG.Core
{
    /// <summary>
    /// A whole match, enough to play it again exactly: both decks in draw order, the seed, and every move. The game
    /// saves one for each match against the Extreme bot (BotSession), so the bot can learn from the player's own games
    /// (Tools/RL: rlsim gen --human). A text file:
    /// <code>
    /// brawl-match 1
    /// seed 12345
    /// bot 1
    /// deck0 3,3,0,...
    /// deck1 ...
    /// winner 0          (-1: not finished)
    /// 1,0,-1,-1,-1,-1,0,0   (one move per line, GameCommand.Serialize)
    /// </code>
    /// </summary>
    public sealed class MatchRecord
    {
        public const string Header = "brawl-match 1";

        public int Seed, BotIndex = -1, Winner = -1;
        public List<int>[] Decks = { new List<int>(), new List<int>() };
        public List<GameCommand> Moves = new List<GameCommand>();

        /// <summary>Call before the match starts: the decks as they are now (shuffled, in draw order).</summary>
        public static MatchRecord Begin(Game game, int botIndex) => new MatchRecord
        {
            Seed = game.Seed,
            BotIndex = botIndex,
            Decks = game.Players.Select(p => p.Deck.Select(c => c.Id).ToList()).ToArray(),
        };

        /// <summary>A new match set up the way the match screen does it, before any move.</summary>
        public Game NewGame()
        {
            var g = new Game("A", Decks[0], "B", Decks[1], Seed) { StartingHandRedraw = true };
            g.Start();
            return g;
        }

        /// <summary>The match after its first <paramref name="moves"/> moves, or null if a move no longer fits (the
        /// rules changed since it was played).</summary>
        public Game ReplayTo(int moves)
        {
            Game g = NewGame();
            for (int i = 0; i < moves && i < Moves.Count; i++)
                if (g.TryApply(Moves[i]) != null) return null;
            return g;
        }

        public void Save(string path)
        {
            using var w = new StreamWriter(path);
            w.WriteLine(Header);
            w.WriteLine("seed " + Seed.ToString(CultureInfo.InvariantCulture));
            w.WriteLine("bot " + BotIndex.ToString(CultureInfo.InvariantCulture));
            for (int i = 0; i < 2; i++) w.WriteLine($"deck{i} " + string.Join(",", Decks[i].Select(id => id.ToString(CultureInfo.InvariantCulture))));
            w.WriteLine("winner " + Winner.ToString(CultureInfo.InvariantCulture));
            foreach (GameCommand m in Moves) w.WriteLine(m.Serialize());
        }

        public static MatchRecord Load(string path)
        {
            string[] lines = File.ReadAllLines(path);
            if (lines.Length < 6 || lines[0].Trim() != Header) return null;
            var r = new MatchRecord();
            int Value(string line) => int.Parse(line.Substring(line.IndexOf(' ') + 1), CultureInfo.InvariantCulture);
            List<int> Ids(string line)
            {
                string rest = line.Substring(line.IndexOf(' ') + 1).Trim();
                return rest.Length == 0 ? new List<int>() : rest.Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToList();
            }
            r.Seed = Value(lines[1]); r.BotIndex = Value(lines[2]);
            r.Decks = new[] { Ids(lines[3]), Ids(lines[4]) };
            r.Winner = Value(lines[5]);
            for (int i = 6; i < lines.Length; i++)
                if (lines[i].Length > 0 && GameCommand.TryParse(lines[i], out GameCommand c)) r.Moves.Add(c);
            return r;
        }
    }
}
