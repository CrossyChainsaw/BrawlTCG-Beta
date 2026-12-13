using System;
using System.Collections.Generic;
using System.Linq;

namespace BrawlTCG.Core
{
    /// <summary>
    /// The complete rules engine. Pure C#, deterministic for a given seed, decks and command sequence.
    /// All randomness must go through <see cref="Rng"/>.
    /// </summary>
    public sealed partial class Game
    {
        public const int StartingEssence = 1;
        public const int StartingHandCards = 7;
        public const int MaxCardsInHand = 15;
        /// <summary>
        /// Damage at the start of the first turn in a row with no card (full hand or empty deck): to each of the player's
        /// legends, or to the player if they have none. Every further turn in a row without a card deals 1 more.
        /// </summary>
        public const int NoDrawDamage = 1;
        public const int MaxLegendsOnField = 5;
        const int EssenceCardId = 0;

        readonly Player[] _players;

        public IReadOnlyList<Player> Players => _players;
        public int ActiveIndex { get; private set; }
        public Player ActivePlayer => _players[ActiveIndex];
        public Player InactivePlayer => _players[1 - ActiveIndex];
        public Random Rng { get; }
        /// <summary>The seed the match was made with (0 for search copies): with both decks and the moves, it replays the match (<see cref="MatchRecord"/>).</summary>
        public int Seed { get; }
        /// <summary>Every move the match accepted, in order. Search copies don't carry it over.</summary>
        public event Action<GameCommand> Applied;

        public StageCard ActiveStage { get; private set; }
        /// <summary>Leaves From the Vine is in play: no damage between the players. No attacks, hexes or battle cards on
        /// enemy legends, and legends' start-of-turn and while-in-play abilities are off ("when played" and "when eliminated" still work).</summary>
        public bool LeavesInPlay => ActiveStage?.Id == EffectCatalogue.LeavesFromTheVineId;
        /// <summary>A legend's start-of-turn and while-in-play abilities are off: frozen, a decoy, or under Leaves From the Vine.</summary>
        public bool AbilitiesOff(LegendCard legend) => legend.IsFrozen || legend.IsImposter || LeavesInPlay;
        public const string LeavesReason = "Leaves From the Vine: nothing can be done to enemy legends";
        public Player ActiveStageOwner { get; private set; }
        /// <summary>The Workshop stage turns this off ("instead of drawing a card, craft a random card").</summary>
        public bool DrawCardStartTurn { get; set; } = true;

        public bool IsStarted { get; private set; }
        public bool IsOver { get; private set; }
        public Player Winner { get; private set; }
        public int TurnNumber { get; private set; }

        /// <summary>
        /// Set before <see cref="Start"/>: after drawing their starting hands both players may shuffle any of those cards
        /// back and redraw that many (one <see cref="CommandType.RedrawStartingHand"/> each) before the first turn.
        /// Both clients of a network game must use the same setting.
        /// </summary>
        public bool StartingHandRedraw { get; set; }
        /// <summary>True between <see cref="Start"/> and both players choosing their starting hand.</summary>
        public bool ChoosingStartingHands { get; private set; }
        readonly bool[] _chosenStartingHand = new bool[2];
        // One shuffle generator per player, so the two choices give the same result in either order (they are made at
        // the same time in a network game, so each client may receive them in a different order).
        Random[] _redrawRng;

        public bool HasChosenStartingHand(int player) => _chosenStartingHand[player];

        /// <summary>Messages for the players ("X starts", "X just took damage", ...).</summary>
        public event Action<string> Notification;

        /// <param name="deck0">Card ids of the first player's deck in draw order (last id is drawn first).</param>
        public Game(string name0, IList<int> deck0, string name1, IList<int> deck1, int seed)
        {
            Rng = new Random(seed);
            Seed = seed;
            _players = new[] { new Player(0, name0), new Player(1, name1) };
            FillDeck(_players[0], deck0);
            FillDeck(_players[1], deck1);
        }

        static void FillDeck(Player player, IList<int> deck)
        {
            foreach (int id in deck)
            {
                Card card = CardCatalogue.Create(id);
                card.Owner = player;
                player.Deck.Add(card);
            }
        }

        public Player GetOpponent(Player p) => p == _players[0] ? _players[1] : _players[0];

        /// <summary>All legends on the field, active player's first.</summary>
        public List<LegendCard> GetAllLegendsOnPlayingField()
        {
            return ActivePlayer.PlayingField.Concat(InactivePlayer.PlayingField).ToList();
        }

        public void Notify(string message) => Notification?.Invoke(message);

        // ───────────────────────────── Setup & turns ─────────────────────────────

        public void Start()
        {
            if (IsStarted) throw new InvalidOperationException("Game already started.");
            IsStarted = true;
            ActiveIndex = 0;

            foreach (Player p in new[] { ActivePlayer, InactivePlayer })
            {
                for (int i = 0; i < StartingHandCards; i++)
                    p.DrawCardFromDeck();
            }
            foreach (Player p in new[] { ActivePlayer, InactivePlayer })
            {
                for (int i = 0; i < StartingEssence; i++)
                {
                    Card essence = CardCatalogue.Create(EssenceCardId);
                    essence.Owner = p;
                    p.EssenceField.Add(essence);
                }
            }

            Notify($"{ActivePlayer.Name} Starts");
            if (StartingHandRedraw)
            {
                ChoosingStartingHands = true;
                _redrawRng = new[] { new Random(Rng.Next()), new Random(Rng.Next()) };
                return; // the first turn starts once both players have chosen
            }
            StartTurn();
        }

        /// <summary>
        /// Each chosen slot gets a newly drawn card in the same position, so the rest of the hand doesn't move. Only then
        /// do the replaced cards go back into the deck and the deck is shuffled, so a replaced card can't be drawn
        /// straight back. If the deck runs out, the remaining chosen cards stay in the hand.
        /// </summary>
        void RedrawStartingHand(Player player, int mask)
        {
            var replaced = new List<Card>();
            for (int i = 0; i < player.Hand.Count; i++)
            {
                if ((mask & (1 << i)) == 0 || player.Deck.Count == 0) continue;
                Card drawn = player.Deck[player.Deck.Count - 1]; // top of the deck is the last element
                player.Deck.RemoveAt(player.Deck.Count - 1);
                if (player.TakesCopies) drawn = drawn.CopyForTake(player);
                replaced.Add(player.Hand[i]);
                player.Hand[i] = drawn;
            }
            if (replaced.Count > 0)
            {
                player.Deck.AddRange(replaced);
                Random rng = _redrawRng[player.Index];
                for (int i = player.Deck.Count - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (player.Deck[i], player.Deck[j]) = (player.Deck[j], player.Deck[i]);
                }
            }
            _chosenStartingHand[player.Index] = true;
            if (_chosenStartingHand[0] && _chosenStartingHand[1])
            {
                ChoosingStartingHands = false;
                StartTurn();
            }
        }

        void StartTurn()
        {
            TurnNumber++;
            Player p = ActivePlayer;
            int handBefore = p.Hand.Count;

            if (p.Hand.Count < MaxCardsInHand && DrawCardStartTurn)
                DrawCardFromDeck(p);
            bool drew = p.Hand.Count > handBefore;
            if (drew) p.NoDrawStreak = 0; // before the stage, so a missed Space Time draw still counts in the streak

            // The stage before the legends: a legend the stage cures (Leaves From the Vine melts a freeze) uses its ability
            // this turn, and one the stage kills (Atlantis, Mustafar) doesn't. Frozen or a decoy: abilities off.
            if (ActiveStage?.StartTurnEffect != null)
                ActiveStage.StartTurnEffect.Invoke(p.PlayingField.ToList(), ActiveStage, this, ActiveStage);

            foreach (LegendCard legend in p.PlayingField.ToList())
                if (legend.StartTurnEffect != null && !AbilitiesOff(legend) && legend.CurrentHP > 0)
                    legend.StartTurnEffect.Invoke(null, legend, this, legend);

            // No card this turn (full hand or empty deck): lose HP. The Workshop's craft counts as getting a card.
            // Space Time's extra draw handles its own miss (see DrawOrLoseHealth).
            if (p.Hand.Count <= handBefore)
                MissDraw(p);
            else if (!drew)
                p.NoDrawStreak = 0;

            foreach (LegendCard legend in p.PlayingField.ToList())
                legend.TakeBurnDamage();

            ResolveDeaths();
            p.Essence = Math.Max(p.EssenceField.Count, p.DebugTurnEssence); // debug decks: 50 every turn
            p.BluffEssence = 0;
            CheckGameOver();
        }

        /// <summary>
        /// A player misses a draw: each of their legends loses HP, or, with no legends, the player does: 1 for the first
        /// miss in a row, then 1 more for every miss after.
        /// </summary>
        void MissDraw(Player p)
        {
            p.NoDrawStreak++;
            int damage = NoDrawDamage + p.NoDrawStreak - 1;
            string reason = p.Deck.Count == 0 ? $"{p.Name} has no cards left to draw" : $"{p.Name}'s hand is full, so no card is drawn";
            if (p.PlayingField.Count > 0)
            {
                foreach (LegendCard legend in p.PlayingField.ToList())
                    legend.LoseHealth(damage);
                Notify($"{reason}: their legends lose {damage} health.");
            }
            else
            {
                p.LoseHealth(damage);
                Notify($"{reason} and takes {damage} damage.");
            }
        }

        /// <summary>Space Time: a forced draw. With a full hand or an empty deck it costs HP, like the normal draw.</summary>
        public void DrawOrLoseHealth(Player player)
        {
            if (player.Deck.Count == 0 || player.Hand.Count >= MaxCardsInHand)
            {
                MissDraw(player);
                return;
            }
            DrawCardFromDeck(player);
            player.NoDrawStreak = 0;
        }

        void EndTurn()
        {
            Player ending = ActivePlayer;
            foreach (LegendCard legend in ending.PlayingField)
            {
                legend.IsStunned = false;
                legend.ResetAttacks();
                legend.CanAttack = true;
            }

            ActiveIndex = 1 - ActiveIndex;
            ActivePlayer.PlayedEssenceCardThisTurn = false;
            foreach (LegendCard legend in ActivePlayer.PlayingField)
                legend.IsProtected = false; // Serene Night lasts until its player's next turn
            StartTurn();
        }

        // ───────────────────────────── Commands ─────────────────────────────

        /// <summary>Returns null when the command is legal, otherwise the reason it is not.</summary>
        public string Validate(GameCommand cmd)
        {
            if (cmd == null) return "No command.";
            if (!IsStarted) return "The game has not started.";
            if (IsOver) return "The game is over.";

            // Starting hands: both players choose at the same time, before anyone has a turn.
            if (ChoosingStartingHands)
            {
                if (cmd.Type != CommandType.RedrawStartingHand) return "Choose your starting hand first.";
                if (cmd.PlayerIndex < 0 || cmd.PlayerIndex > 1) return "Invalid player.";
                if (_chosenStartingHand[cmd.PlayerIndex]) return "You already chose your starting hand.";
                int cards = _players[cmd.PlayerIndex].Hand.Count;
                return cmd.TargetIndex >= 0 && cmd.TargetIndex < 1 << cards ? null : "Invalid starting hand choice.";
            }
            if (cmd.Type == CommandType.RedrawStartingHand) return "The starting hands were already chosen.";

            if (cmd.PlayerIndex != ActiveIndex) return "It is not your turn!";

            Player me = ActivePlayer;
            Player enemy = InactivePlayer;

            switch (cmd.Type)
            {
                case CommandType.EndTurn:
                    return null;

                case CommandType.Attack:
                {
                    if (!InRange(cmd.LegendIndex, me.PlayingField.Count)) return "Invalid legend.";
                    LegendCard legend = me.PlayingField[cmd.LegendIndex];
                    if (!InRange(cmd.AttackIndex, legend.AttackCount)) return "Invalid attack.";
                    Attack attack = AttackFor(legend, cmd.AttackIndex, cmd.Freeze);
                    if (attack == null) return "This attack can't freeze.";
                    string error = CanUseAttack(legend, attack);
                    if (error != null) return error;
                    if (!IsValidBurnMask(legend, attack, cmd.BurnMask)) return "Choose which weapons to burn.";
                    switch (GetAttackMode(legend, attack))
                    {
                        case AttackMode.OwnLegend:
                            return IsTargetableLegend(me, cmd.TargetIndex) ? null : "Choose one of your legends.";
                        case AttackMode.EnemyLegend:
                            if (!IsTargetableLegend(enemy, cmd.TargetIndex)) return "Choose an enemy legend.";
                            if (enemy.PlayingField[cmd.TargetIndex].IsProtected) return ImmuneReason;
                            if (!WantedAllows(enemy.PlayingField[cmd.TargetIndex])) return "Attack a Wanted legend first.";
                            // A chosen freeze costs a weapon: not on a legend it can't freeze.
                            return cmd.Freeze && enemy.PlayingField[cmd.TargetIndex].IsFrozen ? "That legend is already frozen." : null;
                        case AttackMode.AnyLegend:
                        {
                            LegendCard aimed = AnyLegendTarget(me, cmd.TargetIndex);
                            if (aimed == null) return "Choose a legend.";
                            if (IsImmuneTo(me, aimed)) return ImmuneReason;
                            if (LeavesInPlay && aimed.Owner != me) return LeavesReason;
                            return IsWanted(aimed) ? "That legend is already Wanted." : null;
                        }
                        case AttackMode.Player when cmd.Freeze:
                            return "There is no legend to freeze.";
                        default:
                            return null;
                    }
                }

                case CommandType.BurnWeapon:
                {
                    if (!InRange(cmd.LegendIndex, me.PlayingField.Count)) return "Invalid legend.";
                    LegendCard legend = me.PlayingField[cmd.LegendIndex];
                    if (!InRange(cmd.TargetIndex, legend.StackedCards.Count) || !(legend.StackedCards[cmd.TargetIndex] is WeaponCard))
                        return "Choose a weapon on this legend.";
                    return legend.AttackedThisTurn ? "This legend already attacked: it can't burn weapons this turn." : null;
                }
            }

            // Card plays
            if (!InRange(cmd.HandIndex, me.Hand.Count)) return "Invalid card.";
            Card card = me.Hand[cmd.HandIndex];

            switch (cmd.Type)
            {
                case CommandType.PlayEssence:
                    if (!(card is EssenceCard)) return "That is not an Essence card.";
                    if (me.PlayedEssenceCardThisTurn) return "You already played Essence this turn";
                    return null;

                case CommandType.PlayStage:
                    if (!(card is StageCard)) return "That is not a Stage card.";
                    if (StageLocked) return StageLockedReason;
                    return me.Essence >= card.Cost ? null : "Not enough Essence";

                case CommandType.PlayLegend:
                    if (!(card is LegendCard played)) return "That is not a legend card.";
                    if (me.Essence < card.Cost) return "Not enough Essence";
                    if (me.PlayingField.Count >= MaxLegendsOnField) return $"Already {MaxLegendsOnField} legends";
                    if (cmd.LegendIndex != -1 && !IsTileFree(me, cmd.LegendIndex)) return TileTaken;
                    // Headmaster: a card from the deck comes with it (none when the deck is empty).
                    if (played.PicksFromDeck && me.Deck.Count > 0 && me.Deck.All(c => c.Id != cmd.TargetIndex)) return DeckCardPrompt;
                    return null;

                case CommandType.PlayWeapon:
                {
                    if (!(card is WeaponCard weapon)) return "That is not a Weapon card.";
                    if (me.Essence < card.Cost) return "Not enough Essence";
                    if (!InRange(cmd.LegendIndex, me.PlayingField.Count)) return "Play the weapon on one of your legends.";
                    LegendCard legend = me.PlayingField[cmd.LegendIndex];
                    if (legend.IsFrozen) return "This legend is frozen: nothing can be played on it.";
                    return legend.HasWeapon(weapon.Weapon) ? null : $"You cannot play a {weapon.Weapon} on this legend";
                }

                case CommandType.PlayBattle:
                {
                    if (!(card is BattleCard battle)) return "That is not a Battle card.";
                    if (me.Essence < card.Cost) return "Not enough Essence";
                    if (battle.Id == EffectCatalogue.ImposterId && me.PlayingField.Count >= MaxLegendsOnField)
                        return $"Already {MaxLegendsOnField} legends";
                    if (battle.Id == EffectCatalogue.ImposterId && cmd.LegendIndex != -1 && !IsTileFree(me, cmd.LegendIndex))
                        return TileTaken;
                    if (battle.PicksFromDiscard)
                    {
                        if (!me.DiscardPile.Any(c => c is LegendCard)) return "No legend in your discard pile";
                        return InRange(cmd.TargetIndex, me.DiscardPile.Count) && me.DiscardPile[cmd.TargetIndex] is LegendCard
                            ? null : "Pick a legend from your discard pile.";
                    }
                    if (battle.PicksFromDeck)
                    {
                        if (!me.Deck.Any(c => c is LegendCard)) return "No legend in your deck";
                        return me.Deck.Any(c => c is LegendCard && c.Id == cmd.TargetIndex)
                            ? null : "Pick a legend from your deck.";
                    }
                    // Fireballs and Ymir's Breath only touch enemy legends: with none on the field they would do nothing.
                    if ((battle.WhenPlayedEffect == EffectCatalogue.Fireballs || battle.WhenPlayedEffect == EffectCatalogue.YmirsBreath)
                        && enemy.PlayingField.Count == 0)
                        return "No enemy legends";
                    if (!battle.TargetRequired) return null;
                    Player side = battle.FriendlyFire ? me : enemy;
                    if (!InRange(cmd.TargetIndex, side.PlayingField.Count))
                        return battle.FriendlyFire ? "Play this on one of your legends." : "Play this on an enemy legend.";
                    // Frozen: its owner can't play cards on it, except the cure (Beta Cupcake), which thaws it.
                    if (battle.FriendlyFire && side.PlayingField[cmd.TargetIndex].IsFrozen && battle.WhenPlayedEffect != EffectCatalogue.BetaCupcake)
                        return "This legend is frozen: nothing can be played on it.";
                    LegendCard aimed = side.PlayingField[cmd.TargetIndex];
                    if (IsImmuneTo(me, aimed)) return ImmuneReason;
                    if (IgnoresBattleCard(aimed, battle)) return LeavesInPlay ? LeavesReason : $"{aimed.Name} isn't affected by enemy battle cards.";
                    if (battle.WhenPlayedEffect == EffectCatalogue.BetaCupcake
                            && !(aimed.IsStunned || aimed.IsFrozen || aimed.IsBurned || aimed.IsBleeding))
                        return "This legend has no status effect to cure.";
                    if (battle.WhenPlayedEffect == EffectCatalogue.Adrenaline && aimed.AttacksThisTurn == 0)
                        return "This legend hasn't attacked yet this turn.";
                    return null;
                }

                case CommandType.DiscardCard:
                    return me.Essence >= card.Cost ? null : $"Discarding costs {card.Cost} Essence";
            }
            return "Unknown command.";
        }

        /// <summary>Validates and applies the command. Returns null on success, otherwise the error.</summary>
        public string TryApply(GameCommand cmd)
        {
            string error = Validate(cmd);
            if (error != null) return error;
            Execute(cmd);
            ApplyStageRules();
            Applied?.Invoke(cmd);
            return null;
        }

        /// <summary>
        /// Rules a stage keeps in force all the time (not just when a legend arrives), checked after every command.
        /// Mustafar: no legend can be frozen, so a freeze melts straight away.
        /// </summary>
        void ApplyStageRules()
        {
            if (ActiveStage?.Id != EffectCatalogue.MustafarId) return;
            foreach (LegendCard legend in GetAllLegendsOnPlayingField())
                legend.Shatter();
        }

        void Execute(GameCommand cmd)
        {
            if (cmd.Type == CommandType.RedrawStartingHand)
            {
                RedrawStartingHand(_players[cmd.PlayerIndex], cmd.TargetIndex);
                return;
            }
            Player me = ActivePlayer;
            Player enemy = InactivePlayer;
            switch (cmd.Type)
            {
                case CommandType.EndTurn:
                    EndTurn();
                    return;
                case CommandType.Attack:
                {
                    LegendCard legend = me.PlayingField[cmd.LegendIndex];
                    PerformAttack(legend, AttackFor(legend, cmd.AttackIndex, cmd.Freeze), cmd.TargetIndex, cmd.BurnMask);
                    return;
                }
                case CommandType.BurnWeapon:
                    BurnWeaponForEssence(me, me.PlayingField[cmd.LegendIndex], cmd.TargetIndex);
                    return;
            }

            Card card = me.Hand[cmd.HandIndex];
            switch (cmd.Type)
            {
                case CommandType.PlayEssence:
                    PlayEssenceCard(me, (EssenceCard)card);
                    break;
                case CommandType.PlayStage:
                    PlayStageCard(me, (StageCard)card);
                    break;
                case CommandType.PlayLegend:
                    PlayLegendCard(me, (LegendCard)card,
                        ((LegendCard)card).PicksFromDeck ? me.Deck.FirstOrDefault(c => c.Id == cmd.TargetIndex) : null, cmd.LegendIndex);
                    break;
                case CommandType.PlayWeapon:
                    PlayWeaponCard(me, me.PlayingField[cmd.LegendIndex], (WeaponCard)card);
                    break;
                case CommandType.PlayBattle:
                {
                    var battle = (BattleCard)card;
                    LegendCard target = null;
                    if (battle.PicksFromDiscard)
                        target = (LegendCard)me.DiscardPile[cmd.TargetIndex];
                    else if (battle.PicksFromDeck)
                        target = (LegendCard)me.Deck.First(c => c.Id == cmd.TargetIndex);
                    else if (battle.TargetRequired)
                        target = (battle.FriendlyFire ? me : enemy).PlayingField[cmd.TargetIndex];
                    PlayBattleCard(me, battle, target, cmd.LegendIndex);
                    break;
                }
                case CommandType.DiscardCard:
                    // Pay the cost, straight to the discard pile; no card effects trigger.
                    PayAndRemoveFromHand(me, card);
                    Discard(me, card);
                    break;
            }
        }

        static bool InRange(int index, int count) => index >= 0 && index < count;

        /// <summary>Any legend on that side, stunned or frozen or not: those only switch off its own attacks (and, frozen, abilities).</summary>
        static bool IsTargetableLegend(Player side, int index) => InRange(index, side.PlayingField.Count);

        // ───────────────────────────── Playing cards ─────────────────────────────

        void PayAndRemoveFromHand(Player player, Card card)
        {
            player.Hand.Remove(card);
            player.Essence -= card.Cost;
        }

        void PlayEssenceCard(Player player, EssenceCard card)
        {
            player.EssenceField.Add(card);
            player.PlayedEssenceCardThisTurn = true;
            PayAndRemoveFromHand(player, card);
            PostPlayEffects(player, card);
        }

        void PlayStageCard(Player player, StageCard stage)
        {
            if (ActiveStage != null)
            {
                StageCard old = ActiveStage;
                Discard(ActiveStageOwner, old);
                old.WhenDiscardedEffect?.Invoke(GetAllCardsInPlayingFields(), old, this, old);
                // Legends killed by the old stage leaving (Sozin's Comet / Full Eclipse taking back +5 HP) die now,
                // before the new stage's "when played" could heal or buff them back.
                ResolveDeaths();
            }

            PayAndRemoveFromHand(player, stage);
            ActiveStage = stage;
            ActiveStageOwner = player;
            stage.WhenPlayedEffect?.Invoke(GetAllCardsInPlayingFields(), stage, this, stage);
            PostPlayEffects(player, stage);
        }

        public const string DeckCardPrompt = "Pick a card from your deck.";

        // ───────────── Tiles ─────────────

        const string TileTaken = "That tile is taken.";

        /// <summary>Whether <paramref name="tile"/> is a field tile of <paramref name="player"/> with no legend on it.</summary>
        public static bool IsTileFree(Player player, int tile) =>
            InRange(tile, MaxLegendsOnField) && player.PlayingField.All(l => l.Slot != tile);

        /// <summary>The leftmost free tile, or -1 when the field is full.</summary>
        public static int FirstFreeTile(Player player)
        {
            for (int t = 0; t < MaxLegendsOnField; t++)
                if (IsTileFree(player, t)) return t;
            return -1;
        }

        /// <summary>
        /// Puts a legend on <paramref name="tile"/> (the first free tile when it is -1 or taken), keeping the field
        /// sorted by tile so field indices still run left to right.
        /// </summary>
        internal static void PutOnField(Player player, LegendCard legend, int tile = -1)
        {
            if (!IsTileFree(player, tile)) tile = FirstFreeTile(player);
            legend.Slot = tile;
            int at = player.PlayingField.FindIndex(l => l.Slot > tile);
            if (at < 0) player.PlayingField.Add(legend);
            else player.PlayingField.Insert(at, legend);
            legend.OnPlayingField = true;
        }

        /// <param name="chosen">Headmaster: the card picked from the deck.</param>
        /// <param name="tile">The field tile, -1 for the first free one.</param>
        void PlayLegendCard(Player player, LegendCard legend, Card chosen = null, int tile = -1)
        {
            PutOnField(player, legend, tile);
            PayAndRemoveFromHand(player, legend);

            // The active stage's while-in-play effect applies to the newcomer.
            ActiveStage?.WhileInPlayEffect?.Invoke(legend, ActiveStage, this, ActiveStage);
            // Its own when-played effect. If that changes the stage, the new stage's when-played effect already
            // covered this legend (it is on the field), so the stage is not applied a second time.
            legend.WhenPlayedEffect?.Invoke(chosen, legend, this, legend);

            PostPlayEffects(player, legend);
        }

        void PlayWeaponCard(Player player, LegendCard legend, WeaponCard weapon)
        {
            legend.StackedCards.Add(weapon);
            PayAndRemoveFromHand(player, weapon);
            PostPlayEffects(player, weapon);
        }

        /// <summary>
        /// Imposter (#48): a copy of a random legend the player could have paid for goes onto their field as a decoy.
        /// They really pay the Imposter's cost; the rest of the legend's cost is bluffed (see <see cref="Player.BluffEssence"/>).
        /// The Imposter card stays with the decoy and goes to the discard pile when the decoy is eliminated.
        /// </summary>
        void PlayImposter(Player player, BattleCard imposter, int tile)
        {
            var decoy = (LegendCard)CardCatalogue.CreateRandomLegend(Rng, player.Essence);
            decoy.ImposterSource = imposter;
            decoy.Owner = player;
            PayAndRemoveFromHand(player, imposter);
            player.BluffEssence += Math.Max(0, decoy.Cost - imposter.Cost);
            PutOnField(player, decoy, tile);
            ActiveStage?.WhileInPlayEffect?.Invoke(decoy, ActiveStage, this, ActiveStage);
            PostPlayEffects(player, decoy);
        }

        void PlayBattleCard(Player player, BattleCard battle, LegendCard target, int tile = -1)
        {
            if (battle.Id == EffectCatalogue.ImposterId)
            {
                PlayImposter(player, battle, tile);
                return;
            }
            if (battle.TargetRequired)
            {
                battle.WhenPlayedEffect?.Invoke(target, battle, this, battle);
                PayAndRemoveFromHand(player, battle);
                if (battle.OneTimeUse)
                    Discard(player, battle);
                else
                    target.StackedCards.Add(battle);
            }
            else
            {
                // A pile pick (Afterlife, Shooting Star) gets its legend; it is taken out before this card lands on the pile.
                battle.WhenPlayedEffect?.Invoke(battle.PicksFromPile ? target : null, battle, this, battle);
                PayAndRemoveFromHand(player, battle);
                Discard(player, battle);
            }
            PostPlayEffects(player, battle);
        }

        /// <summary>
        /// Triggers every legend's while-in-play effect for the card just played, then resolves deaths.
        /// Stunned legends' abilities are turned off.
        /// </summary>
        void PostPlayEffects(Player player, Card playedCard)
        {
            ResolveDeaths();
            foreach (LegendCard legend in GetAllLegendsOnPlayingField())
            {
                if (!legend.OnPlayingField || AbilitiesOff(legend)) continue; // frozen, decoy, Leaves: abilities off
                legend.WhileInPlayEffect?.Invoke(null, legend, this, playedCard);
                foreach (Effect granted in legend.GrantedEffects.ToList())
                    granted.Invoke(null, legend, this, playedCard);
            }
            ResolveDeaths();
            CheckGameOver();
        }

        List<Card> GetAllCardsInPlayingFields()
        {
            return _players[0].PlayingField.Cast<Card>().Concat(_players[1].PlayingField).ToList();
        }

        // ───────────────────────────── Attacks ─────────────────────────────

        /// <summary>Returns null when the legend can use the attack now (ignoring targets), else why not.</summary>
        public string CanUseAttack(LegendCard legend, Attack attack)
        {
            if (IsOver) return "The game is over.";
            if (legend.Owner != ActivePlayer) return "It is not your turn!";
            if (!legend.OnPlayingField) return "This legend is not on the playing field.";
            if (legend.IsFrozen) return "This legend is frozen.";
            if (legend.IsStunned) return "This legend is stunned.";
            if (legend.IsImposter) return "An Imposter can't attack.";
            if (legend.AttackedThisTurn) return "This legend already attacked this turn";
            // Silent Galaxy turns CanAttack off for non-Cosmic legends: they can't deal damage, but can still craft, set, summon...
            if (!legend.CanAttack && attack.Kind == AttackKind.Strike)
                return ActiveStage?.Id == EffectCatalogue.LeavesFromTheVineId
                    ? "Leaves From the Vine: no legend can deal damage"
                    : "Silent Galaxy: only Cosmic legends can deal damage";
            if (!attack.MeetsWeaponRequirements(legend)) return "This legend does not have the required weapons.";
            // A plain hit for 0 damage would do nothing (Kick and Retreat still retreats, so it stays allowed).
            if (attack.IsPlainHit && !attack.Retreats && CalculateDamageSafe(legend, attack) <= 0)
                return "This attack would deal no damage.";
            if (attack.Kind == AttackKind.Set && StageLocked) return StageLockedReason;
            string pre = attack.Precondition?.Invoke(this, legend);
            if (pre != null) return pre;
            if (GetAttackMode(legend, attack) == AttackMode.None)
            {
                return attack.OneHitKO || CalculateDamageSafe(legend, attack) <= 0
                    ? "You cannot attack the player with this attack"
                    : "There is nothing to attack.";
            }
            AttackMode mode = GetAttackMode(legend, attack);
            if ((mode == AttackMode.EnemyLegend || mode == AttackMode.AllEnemies) && LeavesInPlay) return LeavesReason;
            if ((mode == AttackMode.EnemyLegend || mode == AttackMode.AllEnemies) && InactivePlayer.PlayingField.All(l => l.IsProtected))
                return "Serene Night: the enemy legends are immune.";
            return null;
        }

        static int CalculateDamageSafe(LegendCard legend, Attack attack) => Attack.CalculateDamage(legend, attack);

        /// <summary>
        /// Freeze weapons (Chopsicle, Permafrost, Glacier's Grace, Frozen Edge) don't freeze by themselves: they let the
        /// legend choose to freeze with an attack that hits and uses the weapon's type, for 1 more burned weapon of that
        /// type (any weapon for attacks that take any). Returns that version of the attack, or null when it can't be
        /// chosen: the attack already freezes, doesn't hit, no freeze weapon fits it, or there is no weapon left to burn.
        /// </summary>
        public static Attack FreezeVariant(LegendCard legend, Attack attack)
        {
            if (attack.Freezes || attack.FreezeChosen) return null;
            // Weapon Throw has no switch: it freezes when the weapon thrown is a freeze weapon (see ThrownWeapons).
            if (attack == AttackCatalogue.WeaponThrow) return null;
            if (attack.Kind != AttackKind.Strike || attack.InstaEffect || attack.FriendlyFire || attack.OneHitKO || attack.HealBonus != null)
                return null;
            if (Attack.CalculateDamage(legend, attack) <= 0) return null;
            WeaponCard freezer = legend.StackedWeapons.FirstOrDefault(w => w.HasPerk(WeaponPerk.Freeze) && attack.UsesWeapon(w.Weapon));
            if (freezer == null) return null;
            bool fitsOne = attack.WeaponOne == freezer.Weapon || (attack.WeaponOne == Weapon.Any && attack.WeaponOneAmount > 0);
            Attack variant = attack.WithFreeze(slotTwo: !fitsOne);
            // Every burn must be payable: a requirement can't burn more weapons than the legend holds for it.
            List<BurnSlot> slots = BurnSlots(legend, variant);
            int wantOne = variant.WeaponOneBurnAmount, wantTwo = variant.WeaponTwoBurnAmount;
            int k = 0;
            if (wantOne > 0 && slots[k++].Candidates.Count < wantOne) return null;
            if (variant.WeaponTwo != null && wantTwo > 0 && slots[k].Candidates.Count < wantTwo) return null;
            return variant;
        }

        /// <summary>Whether the legend can choose to freeze with this attack (see <see cref="FreezeVariant"/>).</summary>
        public static bool CanChooseFreeze(LegendCard legend, Attack attack) => FreezeVariant(legend, attack) != null;

        /// <summary>The attack at <paramref name="index"/>, with the freeze chosen when <paramref name="freeze"/> (null if it can't be).</summary>
        public static Attack AttackFor(LegendCard legend, int index, bool freeze)
        {
            Attack attack = legend.AttackAt(index);
            return freeze ? FreezeVariant(legend, attack) : attack;
        }

        /// <summary>
        /// The legend an <see cref="AttackMode.AnyLegend"/> target index names for <paramref name="me"/>: an enemy field
        /// index, or <see cref="MaxLegendsOnField"/> + the index of one of your own. Null when it names no legend.
        /// </summary>
        public LegendCard AnyLegendTarget(Player me, int targetIndex)
        {
            if (targetIndex >= MaxLegendsOnField)
                return InRange(targetIndex - MaxLegendsOnField, me.PlayingField.Count) ? me.PlayingField[targetIndex - MaxLegendsOnField] : null;
            Player enemy = GetOpponent(me);
            return InRange(targetIndex, enemy.PlayingField.Count) ? enemy.PlayingField[targetIndex] : null;
        }

        /// <summary>The <see cref="AttackMode.AnyLegend"/> target index of <paramref name="target"/> for an attack by <paramref name="me"/>.</summary>
        public static int AnyLegendTargetIndex(Player me, LegendCard target) =>
            target.Owner == me ? MaxLegendsOnField + me.PlayingField.IndexOf(target) : target.Owner.PlayingField.IndexOf(target);

        /// <summary>Set Bounty: a crafted Wanted card from <paramref name="crafter"/> goes onto <paramref name="target"/>.</summary>
        public void SetBounty(Player crafter, LegendCard target)
        {
            if (IsWanted(target)) return;
            Card wanted = Crafted(CardCatalogue.Create(EffectCatalogue.WantedId));
            wanted.Owner = crafter;
            target.StackedCards.Add(wanted);
            Notify($"{target.Name} is now Wanted.");
        }

        /// <summary>A legend carrying a Wanted card (#47).</summary>
        public static bool IsWanted(LegendCard legend) => legend.StackedCards.Any(c => c.Id == EffectCatalogue.WantedId);

        /// <summary>
        /// Wanted: while one or more of a player's legends are Wanted, single-target attacks on that player's legends
        /// must pick a Wanted one. Battle cards and attacks that hit everyone are not affected.
        /// </summary>
        public bool WantedAllows(LegendCard target)
        {
            Player side = target.Owner;
            return side == null || IsWanted(target) || !side.PlayingField.Any(l => IsWanted(l) && !l.IsProtected); // immune ones can't be attacked
        }

        const string ImmuneReason = "Serene Night: this legend is immune.";

        /// <summary>Serene Night: whether <paramref name="player"/> can't target this legend (an opposing, protected one).</summary>
        public static bool IsImmuneTo(Player player, LegendCard target) => target.IsProtected && target.Owner != player;

        /// <summary>
        /// Stalker: enemy battle cards don't affect it, targeted (Snowball, Tombstone...) or not (Fireballs, Ymir's
        /// Breath, Death's Hour, Fallout). Its own player's cards still do. Frozen or a decoy: abilities off.
        /// </summary>
        public bool IgnoresBattleCard(LegendCard legend, Card card) =>
            card is BattleCard && card.Owner != null && legend.Owner != card.Owner
            && (LeavesInPlay || legend.HasAbility(EffectCatalogue.Stalker_WhileInPlay) && !AbilitiesOff(legend));

        public AttackMode GetAttackMode(LegendCard legend, Attack attack)
        {
            Player enemy = GetOpponent(legend.Owner);
            if (attack.InstaEffect) return AttackMode.Insta;
            if (attack.AnySide) return AttackMode.AnyLegend; // your own legends are always there to pick
            if (enemy.PlayingField.Count == 0 && !attack.FriendlyFire)
                return attack.CanHitPlayer(legend) ? AttackMode.Player : AttackMode.None;
            if (attack.FriendlyFire) return AttackMode.OwnLegend;
            if (attack.MultiHit) return AttackMode.AllEnemies;
            return AttackMode.EnemyLegend;
        }

        /// <summary>
        /// During a Weapon Throw: the weapons being thrown. Only their perks apply to the hit (throw the stun weapon to
        /// stun, the freeze weapon to freeze...). Null at any other time.
        /// </summary>
        internal IReadOnlyList<WeaponCard> ThrownWeapons { get; private set; }

        void ExecuteAttack(LegendCard legend, Attack attack, int targetIndex, Player me, Player enemy)
        {
            switch (GetAttackMode(legend, attack))
            {
                case AttackMode.Insta:
                    attack.Execute(legend, null, this);
                    break;
                case AttackMode.Player:
                    attack.Execute(legend, enemy, this);
                    Notify($"{enemy.Name} just took damage");
                    break;
                case AttackMode.OwnLegend:
                    attack.Execute(legend, me.PlayingField[targetIndex], this);
                    break;
                case AttackMode.EnemyLegend:
                {
                    // Picked before the hit: deaths resolve later, so the field doesn't move in between.
                    List<LegendCard> neighbours = NeighboursOf(enemy, targetIndex, attack);
                    attack.Execute(legend, enemy.PlayingField[targetIndex], this);
                    foreach (LegendCard neighbour in neighbours) attack.Execute(legend, neighbour, this);
                    break;
                }
                case AttackMode.AnyLegend:
                    attack.Execute(legend, AnyLegendTarget(me, targetIndex), this);
                    break;
                case AttackMode.AllEnemies:
                    foreach (LegendCard target in enemy.PlayingField.Where(l => !l.IsProtected).ToList())
                        attack.Execute(legend, target, this);
                    break;
            }
        }

        /// <summary>
        /// The legends a splash attack (<see cref="Attack.HitsNeighbour"/>) also hits: those on the tiles right next to
        /// the target's (an empty tile in between means no neighbour on that side). One neighbour: the right one, else
        /// the left one. Both neighbours (<see cref="Attack.HitsBothNeighbours"/>): left and right. Immune legends are skipped.
        /// </summary>
        public static List<LegendCard> NeighboursOf(Player side, int targetIndex, Attack attack)
        {
            var result = new List<LegendCard>();
            if (!attack.HitsNeighbour) return result;
            int tile = side.PlayingField[targetIndex].Slot;
            foreach (int t in new[] { tile + 1, tile - 1 })
            {
                LegendCard next = side.PlayingField.FirstOrDefault(l => l.Slot == t);
                if (next == null || next.IsProtected) continue;
                result.Add(next);
                if (!attack.HitsBothNeighbours) break;
            }
            return result;
        }

        void PerformAttack(LegendCard legend, Attack attack, int targetIndex, int burnMask)
        {
            Player me = legend.Owner;
            Player enemy = GetOpponent(me);
            // The chosen weapons, picked out now: the mask refers to the stack as it is before the attack.
            List<WeaponCard> chosenBurns = burnMask == 0 ? null : MaskedStack(legend, burnMask);
            // Weapon Throw: only the weapon thrown gives its perk (fire, bleed, stun, freeze), so it is known before the hit.
            if (attack == AttackCatalogue.WeaponThrow)
            {
                int defaultMask = chosenBurns == null ? DefaultBurnMask(legend, attack) : 0;
                if (defaultMask != 0) chosenBurns = MaskedStack(legend, defaultMask);
                ThrownWeapons = chosenBurns ?? new List<WeaponCard>();
            }
            if (legend.HasAbility(EffectCatalogue.Stalker_WhileInPlay) && !AbilitiesOff(legend) && GetAttackMode(legend, attack) == AttackMode.EnemyLegend)
                Stalk(legend, enemy.PlayingField[targetIndex]);
            try
            {
                ExecuteAttack(legend, attack, targetIndex, me, enemy);
            }
            finally
            {
                ThrownWeapons = null;
            }
            // Bounty Hunter: an Essence card and a random battle card for every Wanted enemy legend this attack killed
            // (a revealed decoy doesn't count). Deaths aren't resolved yet, so the legends still hold their Wanted card.
            if (legend.HasAbility(EffectCatalogue.BountyHunter_WhileInPlay) && !AbilitiesOff(legend))
            {
                int kills = enemy.PlayingField.Count(l => l.CurrentHP <= 0 && l.OnPlayingField && !l.IsImposter && IsWanted(l));
                if (kills > 0)
                {
                    EffectContext.Push($"{legend.Name} · Bounty");
                    try
                    {
                        for (int i = 0; i < kills; i++)
                        {
                            GenerateCardFor(me, 0); // Essence
                            GenerateRandomCards(1, type: CardType.Battle);
                        }
                    }
                    finally { EffectContext.Pop(); }
                    Notify($"{legend.Name} collects the bounty: {kills} Essence and {kills} random battle card{(kills > 1 ? "s" : "")}.");
                }
            }

            // Weapons are burned once per attack, after the damage has been dealt.
            if (chosenBurns != null)
            {
                foreach (WeaponCard burned in chosenBurns)
                    if (legend.StackedCards.Remove(burned))
                        Discard(legend.Owner, burned);
            }
            else
            {
                BurnWeapons(legend, attack.WeaponOne, attack.WeaponOneBurnAmount);
                BurnWeapons(legend, attack.WeaponTwo, attack.WeaponTwoBurnAmount);
            }
            legend.UseAttack();
            // Bleeding: using an attack (any kind) costs the legend HP, after the attack has resolved.
            if (legend.IsBleeding)
            {
                legend.TakeBleedDamage();
                Notify($"{legend.Name} is bleeding and loses {LegendCard.BleedDamage} health.");
            }
            // Before deaths are resolved, so it gets away from what its kick sets off (Fallout). Bleeding out comes first.
            if (attack.Retreats && legend.CurrentHP > 0) RetreatLegend(legend);

            ResolveDeaths();
            CheckGameOver();
        }

        /// <summary>
        /// Stalker attacks <paramref name="target"/>: if it attacked that very legend on its player's last turn too, it
        /// gets +4 ATK for good, before the hit.
        /// </summary>
        void Stalk(LegendCard stalker, LegendCard target)
        {
            int lastTurn = TurnNumber - 2; // turns count both players'
            stalker.Stalked.RemoveAll(s => s.turn < lastTurn);
            if (stalker.Stalked.Any(s => s.target == target && s.turn == lastTurn))
            {
                EffectContext.Push(stalker.Name);
                try { stalker.ModifyStat(Stat.Power, EffectCatalogue.StalkerGain); }
                finally { EffectContext.Pop(); }
            }
            stalker.Stalked.Add((target, TurnNumber));
        }

        /// <summary>
        /// Burning a weapon by choice: it goes to the discard pile, its owner gets 1 Essence for this turn (whatever the
        /// weapon cost) and the legend holding it thaws. Only that legend: one it froze stays frozen.
        /// </summary>
        void BurnWeaponForEssence(Player player, LegendCard legend, int stackIndex)
        {
            Card weapon = legend.StackedCards[stackIndex];
            legend.StackedCards.RemoveAt(stackIndex);
            Discard(player, weapon);
            player.GainEssence(1);
            if (legend.IsFrozen)
            {
                legend.Shatter();
                Notify($"{legend.Name} burned {weapon.Name} and broke free of the ice.");
            }
        }

        void BurnWeapons(LegendCard legend, Weapon? weapon, int amount)
        {
            foreach (WeaponCard burned in legend.BurnWeapon(weapon, amount))
                Discard(legend.Owner, burned);
        }

        // ── Choosing which weapons an attack burns ──

        /// <summary>A burn mask can only name the first 31 stacked cards (bit 31 is the sign bit).</summary>
        const int MaxBurnMaskCards = 31;

        /// <summary>One weapon requirement of an attack that burns: how many weapons it burns and which it can take.</summary>
        public sealed class BurnSlot
        {
            public Weapon Weapon { get; internal set; }
            /// <summary>How many it burns: the printed burn amount, or fewer if the legend has fewer such weapons.</summary>
            public int Amount { get; internal set; }
            /// <summary>Indices into the legend's <see cref="LegendCard.StackedCards"/>, in stack order.</summary>
            public List<int> Candidates { get; } = new List<int>();
        }

        /// <summary>
        /// The attack's burning weapon requirements for this legend, in order. A weapon that fits two requirements
        /// (only possible with "Any") belongs to the first.
        /// </summary>
        public static List<BurnSlot> BurnSlots(LegendCard legend, Attack attack)
        {
            var slots = new List<BurnSlot>();
            var taken = new HashSet<int>();
            Add(attack.WeaponOne, attack.WeaponOneBurnAmount);
            if (attack.WeaponTwo != null) Add(attack.WeaponTwo.Value, attack.WeaponTwoBurnAmount);
            return slots;

            void Add(Weapon weapon, int amount)
            {
                if (amount <= 0) return;
                var slot = new BurnSlot { Weapon = weapon };
                for (int i = 0; i < legend.StackedCards.Count; i++)
                    if (legend.StackedCards[i] is WeaponCard w && (weapon == Weapon.Any || w.Weapon == weapon) && taken.Add(i))
                        slot.Candidates.Add(i);
                slot.Amount = Math.Min(amount, slot.Candidates.Count);
                slots.Add(slot);
            }
        }

        /// <summary>
        /// True when the player gets to pick which weapons the attack burns: some requirement has more weapons than it
        /// burns, and they are not all copies of the same card. (Burning 3 of exactly 3 weapons asks nothing.)
        /// </summary>
        public static bool BurnChoiceNeeded(LegendCard legend, Attack attack)
        {
            if (legend.StackedCards.Count > MaxBurnMaskCards) return false;
            return BurnSlots(legend, attack).Any(s =>
                s.Candidates.Count > s.Amount && s.Candidates.Select(i => legend.StackedCards[i].Id).Distinct().Count() > 1);
        }

        /// <summary>The weapons burned when the player doesn't choose: the first ones of each requirement.</summary>
        public static int DefaultBurnMask(LegendCard legend, Attack attack)
        {
            int mask = 0;
            foreach (BurnSlot slot in BurnSlots(legend, attack))
                foreach (int i in slot.Candidates.Take(slot.Amount))
                    if (i < MaxBurnMaskCards) mask |= 1 << i;
            return mask;
        }

        /// <summary>
        /// The burn that leaves the legend best off for its next attacks. Used by the bot. One weapon at a time, each
        /// requirement burns the weapon whose loss costs least:
        /// 1. first, one that doesn't take away any of the legend's attacks (one it could use before by weapons, but not
        ///    after; this attack included, so it can be used again);
        /// 2. then, one that gives the least elemental bonus (off-element, then +1, then the +2 special weapons);
        /// 3. ties: the first on the stack.
        /// </summary>
        public static int SmartBurnMask(LegendCard legend, Attack attack)
        {
            var burned = new HashSet<int>();
            foreach (BurnSlot slot in BurnSlots(legend, attack))
            {
                for (int n = 0; n < slot.Amount; n++)
                {
                    int usable = UsableAttacks(-1);
                    int best = slot.Candidates.Where(i => !burned.Contains(i))
                        .OrderBy(i => usable - UsableAttacks(i))                 // attacks lost by burning it
                        .ThenBy(i => ((WeaponCard)legend.StackedCards[i]).Perk != WeaponPerk.None ? 1 : 0) // keep 3-cost perk weapons
                        .ThenBy(i => Bonus((WeaponCard)legend.StackedCards[i]))  // bonus lost by burning it
                        .First();                                                // stable: ties keep stack order
                    burned.Add(best);
                }
            }
            int mask = 0;
            foreach (int i in burned)
                if (i < MaxBurnMaskCards) mask |= 1 << i;
            return mask;

            int Bonus(WeaponCard w) => w.Element == legend.Element ? w.ElementalBonus : 0;

            // How many of the legend's attacks meet their weapon requirements once the burned weapons (and `also`) are gone.
            int UsableAttacks(int also)
            {
                var left = new List<WeaponCard>();
                for (int i = 0; i < legend.StackedCards.Count; i++)
                    if (i != also && !burned.Contains(i) && legend.StackedCards[i] is WeaponCard w)
                        left.Add(w);
                return legend.Attacks.Count(a =>
                    Has(a.WeaponOne, a.WeaponOneAmount) && (a.WeaponTwo == null || Has(a.WeaponTwo.Value, a.WeaponTwoAmount)));

                bool Has(Weapon weapon, int amount) => left.Count(w => weapon == Weapon.Any || w.Weapon == weapon) >= amount;
            }
        }

        /// <summary>0 (the default), or exactly <see cref="BurnSlot.Amount"/> candidates of every burning requirement.</summary>
        public static bool IsValidBurnMask(LegendCard legend, Attack attack, int mask)
        {
            if (mask == 0) return true;
            if (mask < 0 || legend.StackedCards.Count > MaxBurnMaskCards || mask >> legend.StackedCards.Count != 0) return false;
            int matched = 0;
            foreach (BurnSlot slot in BurnSlots(legend, attack))
            {
                int picked = slot.Candidates.Count(i => (mask & (1 << i)) != 0);
                if (picked != slot.Amount) return false;
                matched += picked;
            }
            return matched == CountBits(mask); // nothing picked outside the requirements

            static int CountBits(int m) { int n = 0; for (; m != 0; m &= m - 1) n++; return n; }
        }

        static List<WeaponCard> MaskedStack(LegendCard legend, int mask)
        {
            var cards = new List<WeaponCard>();
            for (int i = 0; i < legend.StackedCards.Count && i < MaxBurnMaskCards; i++)
                if ((mask & (1 << i)) != 0 && legend.StackedCards[i] is WeaponCard w)
                    cards.Add(w);
            return cards;
        }

        // ───────────────────────────── Helpers used by effects ─────────────────────────────

        public void Discard(Player player, Card card)
        {
            card.IsDiscarded = true;
            card.Owner = player;
            player.DiscardPile.Add(card);
        }

        /// <summary>
        /// Abracadabra: one of the player's legends leaves the field and goes back to their hand, fresh (base stats, no
        /// statuses, no armor), with every card that was on it. An Imposter decoy gives back its Imposter card instead.
        /// </summary>
        public void ReturnLegendToHand(LegendCard legend)
        {
            Player owner = legend.Owner;
            if (owner == null || !owner.PlayingField.Remove(legend)) return;
            legend.OnPlayingField = false;
            legend.Slot = -1;
            List<Card> attached = legend.StackedCards.ToList();
            if (legend.IsImposter)
            {
                AddCardToHand(owner, legend.ImposterSource);
            }
            else
            {
                legend.ResetForReturn();
                AddCardToHand(owner, legend);
            }
            foreach (Card card in attached)
                AddCardToHand(owner, card);
        }

        /// <summary>
        /// Kick and Retreat: the legend goes back to its owner's hand, fresh, and every card that was on it is shuffled
        /// into its owner's deck.
        /// </summary>
        public void RetreatLegend(LegendCard legend)
        {
            Player owner = legend.Owner;
            List<Card> attached = legend.StackedCards.ToList();
            legend.StackedCards.Clear(); // they go to the deck, not to the hand
            ReturnLegendToHand(legend);
            if (attached.Count == 0) return;
            foreach (Card card in attached)
            {
                card.Owner = owner;
                owner.Deck.Add(card);
            }
            ShuffleDeck(owner);
        }

        void ShuffleDeck(Player player)
        {
            for (int i = player.Deck.Count - 1; i > 0; i--)
            {
                int j = Rng.Next(i + 1);
                (player.Deck[i], player.Deck[j]) = (player.Deck[j], player.Deck[i]);
            }
        }

        /// <summary>
        /// Mastermind: while one is on the field (either side) with its abilities on (not frozen, not an Imposter
        /// decoy), no one can play or set a stage.
        /// </summary>
        public bool StageLocked => StageLockedBesides(null);

        /// <summary>Locked by a Mastermind other than <paramref name="except"/> (whose own "when played" Matrix still goes through).</summary>
        bool StageLockedBesides(LegendCard except) =>
            _players.Any(p => p.PlayingField.Any(l => l != except && l.HasAbility(EffectCatalogue.StageLock_WhileInPlay) && !AbilitiesOff(l)));

        public const string StageLockedReason = "The stage is locked: it can't be changed";

        /// <summary>Shooting Star, Headmaster: the card leaves the player's deck for their hand, then the deck is shuffled.</summary>
        public void TakeFromDeck(Player player, Card card)
        {
            if (!player.Deck.Remove(card)) return;
            if (player.TakesCopies) card = card.CopyForTake(player);
            AddCardToHand(player, card);
            ShuffleDeck(player);
        }

        /// <summary>Afterlife: takes the legend out of its owner's discard pile and puts it in their hand, fresh.</summary>
        public void ReturnFromDiscard(Player player, LegendCard legend)
        {
            if (!player.DiscardPile.Remove(legend)) return;
            if (player.TakesCopies) legend = (LegendCard)legend.CopyForTake(player);
            legend.ResetForReturn();
            legend.RevivedBy = EffectContext.Current ?? "Unknown";
            AddCardToHand(player, legend);
        }

        public void DrawCardFromDeck(Player player) => player.DrawCardFromDeck();

        /// <param name="startTurn">Draws triggered at the start of a turn respect the hand limit.</param>
        public void DrawCards(Player player, int n, bool startTurn = false)
        {
            if (startTurn && player.Hand.Count >= MaxCardsInHand) return;
            for (int i = 0; i < n; i++)
                DrawCardFromDeck(player);
        }

        public void AddCardToHand(Player player, Card card)
        {
            card.Owner = player;
            card.IsDiscarded = false;
            player.Hand.Add(card);
        }

        /// <summary>Marks a card made during the match with what made it (the effect or attack running now).</summary>
        static T Crafted<T>(T card) where T : Card
        {
            card.CraftedBy = EffectContext.Current ?? "Unknown";
            return card;
        }

        /// <summary>Gives the active player a fresh copy of the card.</summary>
        public void GenerateCard(int cardId) => GenerateCardFor(ActivePlayer, cardId);

        /// <summary>Gives a player (not necessarily the active one) a fresh copy of the card.</summary>
        public void GenerateCardFor(Player player, int cardId) => AddCardToHand(player, Crafted(CardCatalogue.Create(cardId)));

        public void GenerateRandomCards(int n, Element? element = null, CardType? type = null, bool noChests = false, int minCost = 0)
        {
            for (int i = 0; i < n; i++)
                AddCardToHand(ActivePlayer, Crafted(CardCatalogue.CreateRandom(Rng, element, type, noChests, minCost)));
        }

        public void GenerateRandomWeaponCards(int n, Weapon? weapon = null)
        {
            for (int i = 0; i < n; i++)
            {
                Card card = weapon == null ? CardCatalogue.CreateRandomWeapon(Rng) : CardCatalogue.CreateRandomWeapon(Rng, weapon.Value);
                AddCardToHand(ActivePlayer, Crafted(card));
            }
        }

        public void GenerateRandomLegends(int n, int maxCost)
        {
            for (int i = 0; i < n; i++)
                AddCardToHand(ActivePlayer, Crafted(CardCatalogue.CreateRandomLegend(Rng, maxCost)));
        }

        public void GenerateRandomLegendsWithWeapon(int n, Weapon weapon)
        {
            for (int i = 0; i < n; i++)
                AddCardToHand(ActivePlayer, Crafted(CardCatalogue.CreateRandomLegendWithWeapon(Rng, weapon)));
        }

        /// <summary>Gives the active player the stage plus the essence it costs, and plays it.</summary>
        /// <param name="lockOwner">The Mastermind setting the stage itself: its own lock doesn't stop it.</param>
        public void GenerateAndPlayStage(int cardId, LegendCard lockOwner = null)
        {
            if (StageLockedBesides(lockOwner))
            {
                Notify(StageLockedReason);
                return;
            }
            var stage = Crafted((StageCard)CardCatalogue.Create(cardId));
            ActivePlayer.GainEssence(stage.Cost);
            AddCardToHand(ActivePlayer, stage);
            PlayStageCard(ActivePlayer, stage);
        }

        /// <summary>Gives the active player the legend plus the essence it costs, and plays it.</summary>
        public void GenerateAndPlayLegend(int cardId)
        {
            var legend = Crafted((LegendCard)CardCatalogue.Create(cardId));
            if (ActivePlayer.PlayingField.Count >= MaxLegendsOnField) return;
            ActivePlayer.GainEssence(legend.Cost);
            AddCardToHand(ActivePlayer, legend);
            PlayLegendCard(ActivePlayer, legend);
        }

        // ───────────────────────────── Death & victory ─────────────────────────────

        /// <summary>
        /// Removes dead legends. A "when eliminated" effect can kill more legends, so this repeats until nobody else
        /// died. It always ends: every pass removes at least one legend from the field.
        /// </summary>
        void ResolveDeaths()
        {
            bool anyDied;
            do
            {
                anyDied = false;
                int realDeaths = 0;
                var killerDraws = new int[2]; // Brawlfest: per player, legends of the other player that died

                foreach (Player p in _players)
                {
                    foreach (LegendCard legend in p.PlayingField.ToList())
                    {
                        if (legend.CurrentHP <= 0 && legend.OnPlayingField)
                        {
                            if (!legend.IsImposter) // a revealed decoy was never a legend
                            {
                                realDeaths++;
                                killerDraws[1 - p.Index]++;
                            }
                            KillLegend(p, legend);
                            anyDied = true;
                        }
                    }
                }
                if (realDeaths > 0) GrowBloodShards(realDeaths);
                if (ActiveStage?.Id == EffectCatalogue.BrawlfestId)
                    foreach (Player killer in _players)
                        for (int i = 0; i < killerDraws[killer.Index]; i++)
                            DrawCards(killer, 1, startTurn: true); // "may draw": not with a full hand
            } while (anyDied);
        }

        /// <summary>
        /// Blood Shard: every legend holding one gets +2/+2 per shard for each legend that died. Only legends still
        /// alive grow, so a holder caught in the same blast (Fallout) isn't brought back by its own bonus.
        /// </summary>
        void GrowBloodShards(int deaths)
        {
            foreach (LegendCard legend in GetAllLegendsOnPlayingField())
            {
                if (legend.CurrentHP <= 0) continue;
                int shards = legend.StackedCards.Count(c => c.Id == EffectCatalogue.BloodShardId);
                if (shards == 0) continue;
                int gain = EffectCatalogue.BloodShardGain * shards * deaths;
                EffectContext.Push("Blood Shard");
                try
                {
                    legend.ModifyStat(Stat.Health, gain);
                    legend.ModifyStat(Stat.Power, gain);
                }
                finally { EffectContext.Pop(); }
            }
        }

        void KillLegend(Player owner, LegendCard legend)
        {
            legend.CurrentHP = 0;
            foreach (Card stacked in legend.StackedCards)
                Discard(owner, stacked);
            legend.StackedCards.Clear();
            legend.OnPlayingField = false;
            legend.ShiftElement(legend.PrintedElement); // a shifted High Priestess is Cosmic again in the discard pile
            owner.PlayingField.Remove(legend);
            legend.Slot = -1;
            if (legend.IsImposter)
            {
                // Revealed: the decoy is gone and the Imposter card takes its place in the discard pile. No abilities.
                Discard(owner, legend.ImposterSource);
                Notify($"{legend.Name} was an Imposter!");
                return;
            }
            Discard(owner, legend);
            // "When Eliminated" (e.g. Final Form Petra). It runs after the legend has left the field, so it can't hit itself.
            legend.WhenDiscardedEffect?.Invoke(null, legend, this, legend);
        }

        void CheckGameOver()
        {
            if (IsOver) return;
            foreach (Player p in _players)
            {
                if (p.Health <= 0)
                {
                    IsOver = true;
                    Winner = GetOpponent(p);
                    Notify($"{p.Name} has been defeated");
                    return;
                }
            }
        }

        /// <summary>Compact text snapshot of the full state, used to verify lockstep clients stay in sync.</summary>
        public string StateFingerprint()
        {
            var sb = new System.Text.StringBuilder();
            sb.Append($"T{TurnNumber} A{ActiveIndex} S{ActiveStage?.Id ?? -1}/{ActiveStageOwner?.Index ?? -1} D{DrawCardStartTurn} O{IsOver}{Winner?.Index} R{ChoosingStartingHands}{_chosenStartingHand[0]}{_chosenStartingHand[1]};");
            foreach (Player p in _players)
            {
                sb.Append($"P{p.Index}:{p.Health}/{p.MaxHealth} e{p.Essence}b{p.BluffEssence} nd{p.NoDrawStreak} pe{p.PlayedEssenceCardThisTurn} d{string.Join(".", p.Deck.Select(c => c.Id))} ");
                sb.Append($"h{string.Join(".", p.Hand.Select(c => c.Id))} x{string.Join(".", p.DiscardPile.Select(c => c.Id))} es{p.EssenceField.Count} f[");
                foreach (LegendCard l in p.PlayingField)
                    sb.Append($"@{l.Slot}{l.Id}{(l.Element != l.PrintedElement ? "~" + l.Element : "")}:{l.CurrentHP}/{l.BaseHealth}:{l.Power}:{l.IsStunned}{l.IsFrozen}{l.IsBurned}{l.IsBleeding}{l.CanAttack}{l.AttackedThisTurn}{l.AttacksThisTurn}{(l.SwappedByTemple ? "t" : "")}{l.ReefSavedMaxHP}a{l.Armor}{(l.IsProtected ? "p" : "")}{(l.IsImposter ? "I" : "")}:{string.Join(".", l.StackedCards.Select(c => c.Id))} ");
                sb.Append("];");
            }
            return sb.ToString();
        }
    }
}
