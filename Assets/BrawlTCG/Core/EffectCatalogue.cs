using System;
using System.Collections.Generic;
using System.Linq;

namespace BrawlTCG.Core
{
    public static class EffectCatalogue
    {
        // ───────────── Start turn (stages) ─────────────
        // Mustafar, Fangwild and Atlantis hit every legend on the board (both players) at the start of every turn,
        // so each legend is affected twice per round. Stage start-turn effects are handed only the active player's
        // legends as target, so these ignore it and take all legends from the game.

        const int MustafarDamage = 1;
        public static readonly Effect Mustafar = new Effect(
            $"All non-Fire legends lose {MustafarDamage} health",
            (target, card, game, played) => StartTurnDamage(game, MustafarDamage, Element.Fire));

        /// <summary>Mustafar's heat: no legend can be frozen. Game.ApplyStageRules melts every freeze while it is in play.</summary>
        public static readonly Effect Mustafar_WhileInPlay = new Effect(
            "Legends can't be frozen",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) legend.Shatter();
            });

        // #43: grows Magic and Nature legends instead of healing them.
        const int FangwildMaxHealth = 2;
        public static readonly Effect Fangwild = new Effect(
            $"All Magic and Nature legends get +{FangwildMaxHealth} max health",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    if (legend.Element == Element.Magic || legend.Element == Element.Nature)
                        legend.ModifyStat(Stat.Health, FangwildMaxHealth); // raises max and current HP
            });

        public static readonly Effect Workshop_StartTurn = new Effect(
            "Instead of drawing a card, craft a random card",
            (target, card, game, played) =>
            {
                // A full hand gets nothing, like a normal draw: StartTurn then counts it as a missed draw (damage).
                if (game.ActivePlayer.Hand.Count < Game.MaxCardsInHand) game.GenerateRandomCards(1);
                game.DrawCardStartTurn = false;
            });

        // Turns drawing off as soon as the Workshop enters play, so the very next turn already gets
        // only the random card (instead of the normal draw plus the random card).
        public static readonly Effect Workshop_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) => game.DrawCardStartTurn = false);

        public static readonly Effect Workshop_Discarded = new Effect(
            "N/A",
            (target, card, game, played) => game.DrawCardStartTurn = true);

        const int SpaceTimeExtraDrawnCards = 1;
        public static readonly Effect SpaceTime = new Effect(
            $"Both players draw {SpaceTimeExtraDrawnCards} additional card",
            (target, card, game, played) =>
            {
                for (int i = 0; i < SpaceTimeExtraDrawnCards; i++)
                {
                    game.DrawOrLoseHealth(game.ActivePlayer);
                    game.DrawOrLoseHealth(game.InactivePlayer);
                }
            });

        /// <summary>Flavour only: essence is recalculated from the number of Essence cards each turn.</summary>
        public static readonly Effect Essence = new Effect(
            "Gain 1 Essence",
            (target, card, game, played) => { if (target is Player p) p.GainEssence(1); });

        // ───────────── Player ─────────────

        public static readonly Effect PromotionI = new Effect(
            "Give yourself +15 max health",
            (target, card, game, played) => game.ActivePlayer.BoostMaxHealth(15));

        public static readonly Effect PromotionII = new Effect(
            "Give yourself +30 max health",
            (target, card, game, played) => game.ActivePlayer.BoostMaxHealth(30));

        // ───────────── Legend while-in-play triggers ─────────────

        public static readonly Effect BoostFireLegendStats_WhileInPlay = new Effect(
            "When you play a Fire legend, that Fire legend gets +2/+2",
            (target, card, game, played) =>
            {
                if (played is LegendCard legend && played != card && card.Owner == played.Owner && legend.Element == Element.Fire)
                {
                    legend.ModifyStat(Stat.Power, 2);
                    legend.ModifyStat(Stat.Health, 2);
                }
            });

        public static readonly Effect BoostAllNatureLegendsStats_WhileInPlay = new Effect(
            "When you play a Nature card, all your Nature legends get +1/+1",
            (target, card, game, played) =>
            {
                if (played.Element != Element.Nature || played == card || card.Owner != played.Owner) return;
                foreach (LegendCard legend in game.ActivePlayer.PlayingField.ToList())
                {
                    if (legend.Element == Element.Nature)
                    {
                        legend.ModifyStat(Stat.Power, 1);
                        legend.ModifyStat(Stat.Health, 1);
                    }
                }
            });

        // ───────────── Evil Hideout ─────────────

        // #49: Fire legends no longer benefit (Fire already has Mustafar and The Workshop).
        static readonly Element[] EvilHideoutElements = { Element.Wild, Element.Shadow };

        public static readonly Effect EvilHideout_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) => ModifyStatOfAllLegends(game, EvilHideoutElements, Stat.Power, 3));

        public static readonly Effect EvilHideout_WhileInPlay = new Effect(
            "Shadow and Wild legends get +3 power",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend && EvilHideoutElements.Contains(legend.Element))
                    legend.ModifyStat(Stat.Power, 3);
            });

        public static readonly Effect EvilHideout_WhenDiscarded = new Effect(
            "N/A",
            (target, card, game, played) => ModifyStatOfAllLegends(game, EvilHideoutElements, Stat.Power, -3));

        // ───────────── Silent Galaxy ─────────────

        public static readonly Effect SilentGalaxy_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) => DisableNonCosmicAttacks(game));

        public static readonly Effect SilentGalaxy_WhilePlay = new Effect(
            "Only Cosmic legends can deal damage",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend && legend.Element != Element.Cosmic)
                    legend.CanAttack = false;
            });

        public static readonly Effect SilentGalaxy_WhenDiscarded = new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    legend.CanAttack = true;
            });

        public static readonly Effect SilentGalaxy_StartTurn = new Effect(
            "N/A",
            (target, card, game, played) => DisableNonCosmicAttacks(game));

        static void DisableNonCosmicAttacks(Game game)
        {
            foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
            {
                if (legend.Element != Element.Cosmic)
                    legend.CanAttack = false;
            }
        }

        // ───────────── Leaves From the Vine ─────────────
        // No damage between the players: no legend can deal damage with attacks, no hexes, attacks or battle cards can be
        // used on enemy legends (Game.LeavesInPlay), and legends' start-of-turn and while-in-play abilities are off (Game.AbilitiesOff: Bats don't
        // grow). Every legend heals at the start of each turn, after being cured of stun, freeze, burn and bleeding.
        // Leaving uses Silent Galaxy's "everyone can attack again".

        public const int LeavesFromTheVineId = 111;
        const int LeavesHeal = 1;

        public static readonly Effect LeavesFromTheVine_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) => DisableAllAttacks(game));

        public static readonly Effect LeavesFromTheVine_WhilePlay = new Effect(
            "No legend can deal damage. Nothing can be done to enemy legends, and legends' start-of-turn and while-in-play abilities are off",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) legend.CanAttack = false;
            });

        public static readonly Effect LeavesFromTheVine_StartTurn = new Effect(
            $"All legends are cured of every status effect and heal {LeavesHeal} health",
            (target, card, game, played) =>
            {
                DisableAllAttacks(game);
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                {
                    legend.CureStatuses(); // nothing can be hit here, so a freeze would otherwise last as long as the stage
                    legend.GainHealth(LeavesHeal);
                }
            });

        static void DisableAllAttacks(Game game)
        {
            foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                legend.CanAttack = false;
        }

        // ───────────── Atlantis ─────────────

        static readonly Element[] NonArctic = ((Element[])Enum.GetValues(typeof(Element))).Where(e => e != Element.Arctic).ToArray();
        const int AtlantisDamage = 1;

        public static readonly Effect Atlantis_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) => ModifyStatOfAllLegends(game, NonArctic, Stat.Power, -2));

        public static readonly Effect Atlantis_WhileInPlay = new Effect(
            "Non-Arctic legends do 2 damage less",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend && legend.Element != Element.Arctic)
                    legend.ModifyStat(Stat.Power, -2);
            });

        public static readonly Effect Atlantis_WhenDiscarded = new Effect(
            "N/A",
            (target, card, game, played) => ModifyStatOfAllLegends(game, NonArctic, Stat.Power, 2));

        public static readonly Effect Atlantis_StartTurn = new Effect(
            $"All non-Arctic legends lose {AtlantisDamage} health",
            (target, card, game, played) => StartTurnDamage(game, AtlantisDamage, Element.Arctic));

        // ───────────── Sozin's Comet (#50) and Full Eclipse (#51) ─────────────
        // While in play, every legend of the stage's element (both players') gets +5/+5. When the stage leaves, the
        // bonus is taken back, damage stays: a legend with 5 HP or less left dies when the stage leaves.

        const int ElementStageBonus = 5;

        static Effect ElementStageWhenPlayed(Element element) => new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                ModifyStatOfAllLegends(game, new[] { element }, Stat.Power, ElementStageBonus);
                ModifyStatOfAllLegends(game, new[] { element }, Stat.Health, ElementStageBonus);
            });

        static Effect ElementStageWhileInPlay(Element element) => new Effect(
            $"{element} legends get +{ElementStageBonus}/+{ElementStageBonus}",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend && legend.Element == element)
                {
                    legend.ModifyStat(Stat.Power, ElementStageBonus);
                    legend.ModifyStat(Stat.Health, ElementStageBonus);
                }
            });

        static Effect ElementStageWhenDiscarded(Element element) => new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                foreach (Player p in game.Players)
                    foreach (LegendCard legend in p.PlayingField)
                    {
                        if (legend.Element != element) continue;
                        legend.ModifyStat(Stat.Power, -ElementStageBonus);
                        legend.ModifyStat(Stat.Health, -ElementStageBonus);
                    }
            });

        // ───────────── Mako's Reef ─────────────
        // While in play, every legend (both players') has 1 max HP. When the reef leaves, each legend gets its old max HP back, at full HP.

        public static readonly Effect MakosReef_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    legend.EnterReef();
            });

        public static readonly Effect MakosReef_WhileInPlay = new Effect(
            "Every legend has 1 max health. When this stage leaves, they get their max health back",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) legend.EnterReef();
            });

        public static readonly Effect MakosReef_WhenDiscarded = new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    legend.LeaveReef();
            });

        public static readonly Effect SozinsComet_WhenPlayed = ElementStageWhenPlayed(Element.Fire);
        public static readonly Effect SozinsComet_WhileInPlay = ElementStageWhileInPlay(Element.Fire);
        public static readonly Effect SozinsComet_WhenDiscarded = ElementStageWhenDiscarded(Element.Fire);

        public static readonly Effect FullEclipse_WhenPlayed = ElementStageWhenPlayed(Element.Arctic);
        public static readonly Effect FullEclipse_WhileInPlay = ElementStageWhileInPlay(Element.Arctic);
        public static readonly Effect FullEclipse_WhenDiscarded = ElementStageWhenDiscarded(Element.Arctic);

        // ───────────── Legend when-played ─────────────

        public const int MustafarId = 100;
        public const int MatrixId = 102;
        public const int WorkshopId = 103;
        public const int AtlantisId = 106;
        public const int SilentGalaxyId = 107;
        public const int SnowballId = 502;

        public static readonly Effect GenerateAndPlayMustafar = new Effect(
            "Set stage to Mustafar",
            (target, card, game, played) => game.GenerateAndPlayStage(MustafarId));

        public static readonly Effect GenerateAndPlayMatrix = new Effect(
            "Set stage to Matrix",
            (target, card, game, played) => game.GenerateAndPlayStage(MatrixId));

        public static readonly Effect GenerateAndPlayWorkshop = new Effect(
            "Set stage to The Workshop",
            (target, card, game, played) => game.GenerateAndPlayStage(WorkshopId));

        // ───────────── Battle cards ─────────────

        public static readonly Effect BattleCardDirectDamageWhenPlayed = new Effect(
            "Deal damage to an enemy legend",
            (target, card, game, played) =>
            {
                if (card is BattleCard battle && target is LegendCard legend)
                    legend.TakeHit(battle.Damage); // armor blocks it like a hit from an attack
            });

        public static readonly Effect BattleCardHealWhenPlayed = new Effect(
            "Heal one of your legends",
            (target, card, game, played) =>
            {
                if (card is BattleCard battle && target is LegendCard legend)
                    legend.GainHealth(battle.HealthModifier);
            });

        public static readonly Effect BoostHealthAndPower = new Effect(
            "Change one of your legends' power and max health",
            (target, card, game, played) =>
            {
                if (card is BattleCard battle && target is LegendCard legend)
                {
                    legend.ModifyStat(Stat.Health, battle.HealthModifier);
                    legend.ModifyStat(Stat.Power, battle.PowerModifier);
                }
            });

        public static readonly Effect BoostHealthAndPowerAllYourLegends = new Effect(
            "Change your legends' power and max health",
            (target, card, game, played) =>
            {
                if (!(card is BattleCard battle)) return;
                foreach (LegendCard legend in game.ActivePlayer.PlayingField.ToList())
                {
                    if (battle.TargetElements.Contains(legend.Element))
                    {
                        legend.ModifyStat(Stat.Health, battle.HealthModifier);
                        legend.ModifyStat(Stat.Power, battle.PowerModifier);
                    }
                }
            });

        const int ChestCards = 2;

        public static readonly Effect CardChest = new Effect(
            $"Craft {ChestCards} random cards",
            (target, card, game, played) => game.GenerateRandomCards(ChestCards, noChests: true));

        public static readonly Effect Bubble = new Effect(
            "Stun an enemy legend",
            (target, card, game, played) => StunLegendCard(target));

        public const int ImposterId = 538;

        /// <summary>Blood Shard: stacks on a legend, which gets +2/+2 every time a legend dies (see Game.GrowBloodShards).</summary>
        public const int BloodShardId = 539;
        public const int BloodShardGain = 2;

        /// <summary>Fireballs: a hit of 5 damage on every opposing legend. Armor blocks it like a hit from an attack.</summary>
        public const int FireballsId = 541;
        public const int FireballsDamage = 5;

        public static readonly Effect Fireballs = new Effect(
            $"Deal {FireballsDamage} damage to every enemy legend",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetOpponent(card.Owner).PlayingField.ToList())
                    if (!game.IgnoresBattleCard(legend, card)) legend.TakeHit(FireballsDamage);
            });

        /// <summary>Abracadabra: one of your legends goes back to your hand with every card on it.</summary>
        public const int AbracadabraId = 542;

        public static readonly Effect Abracadabra = new Effect(
            "Return one of your legends and every card on it to your hand",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) game.ReturnLegendToHand(legend);
            });

        /// <summary>Enchantress: when played, puts an Abracadabra in your hand.</summary>
        public static readonly Effect CraftAbracadabra = new Effect(
            "Craft Abracadabra",
            (target, card, game, played) => game.GenerateCardFor(card.Owner, AbracadabraId));

        /// <summary>Shooting Star (the battle card; a Cosmic weapon shares the name): pick a legend from your deck.</summary>
        public const int ShootingStarCardId = 543;

        public static readonly Effect ShootingStar = new Effect(
            "Choose a legend from your deck and put it in your hand, then shuffle your deck",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) game.TakeFromDeck(card.Owner, legend);
            });

        public const int StarSpeakerId = 4006;

        /// <summary>Headmaster: pick any card from your deck (chosen as it is played, see LegendCard.PicksFromDeck).</summary>
        public const int HeadmasterId = 4007;

        public static readonly Effect Headmaster_WhenPlayed = new Effect(
            "Choose a card from your deck and put it in your hand, then shuffle your deck",
            (target, card, game, played) =>
            {
                if (target is Card chosen) game.TakeFromDeck(card.Owner, chosen);
            });

        /// <summary>Mastermind: when played, sets Matrix (its own lock doesn't stop that); while in play the stage is
        /// locked (the lock itself is <see cref="Game.StageLocked"/>; the while-in-play effect only gives the card its text).</summary>
        public const int MastermindId = 5002;

        public static readonly Effect Mastermind_WhenPlayed = new Effect(
            "Set stage to Matrix",
            (target, card, game, played) => game.GenerateAndPlayStage(MatrixId, card as LegendCard));

        public static readonly Effect StageLock_WhileInPlay = new Effect(
            "The stage can't be changed",
            (target, card, game, played) => { });

        // ───────────── Bounty Hunter ─────────────
        /// <summary>
        /// Bounty Hunter: crafts an Essence card and a random battle card for every Wanted legend its attacks kill
        /// (see Game.PerformAttack). The effect only gives the card its text.
        /// </summary>
        public const int BountyHunterId = 6004;

        public static readonly Effect BountyHunter_WhileInPlay = new Effect(
            "When this legend eliminates a Wanted legend, craft an Essence card and a random battle card",
            (target, card, game, played) => { });

        // ───────────── Bats ─────────────
        /// <summary>
        /// Bats: on its owner's turns (a start-turn effect only runs then) its power and its current health double.
        /// Health doubled past its max health raises the max to match, so a hurt Bat grows from what it has left. Power,
        /// health and max health stop at <see cref="BatsMax"/>. Held by Mako's Reef (max health 1): only the max it gets
        /// back afterwards doubles.
        /// </summary>
        public const int BatsMax = 999;

        public static readonly Effect Bats_StartTurn = new Effect(
            "On your turn, this legend's power and health double",
            (target, card, game, played) =>
            {
                if (!(card is LegendCard legend)) return;
                legend.ModifyStat(Stat.Power, Math.Max(0, Math.Min(legend.Power, BatsMax - legend.Power)));
                if (legend.HeldByReef)
                {
                    int saved = legend.ReefSavedMaxHP.Value;
                    legend.ModifyStat(Stat.Health, Math.Max(0, Math.Min(saved, BatsMax - saved)));
                    return;
                }
                if (legend.CurrentHP <= 0) return;
                int now = legend.CurrentHP, doubled = Math.Min(BatsMax, 2 * now);
                if (doubled <= now) return;
                int raise = Math.Max(0, doubled - legend.BaseHealth);
                if (raise > 0) legend.ModifyStat(Stat.Health, raise); // max and current both go up
                legend.GainHealth(doubled - legend.CurrentHP);
            });

        // ───────────── Stalker ─────────────
        /// <summary>
        /// Stalker: its player sees the opponent's hand when it is played (only shown on screen, see MatchScreen.Peek),
        /// and it gains ATK for attacking the same legend two turns in a row (see Game.Stalk). The effects only give the
        /// card its text.
        /// </summary>
        public const int StalkerId = 5009;
        public const int StalkerGain = 4;

        public static readonly Effect Stalker_WhenPlayed = new Effect(
            "Look at your opponent's hand",
            (target, card, game, played) => { });

        /// <summary>Stalker: the stalk bonus (see Game.Stalk), and enemy battle cards don't affect it (Game.IgnoresBattleCard).</summary>
        public static readonly Effect Stalker_WhileInPlay = new Effect(
            $"When this legend attacks the same legend as last turn, it first gets +{StalkerGain} power. Enemy battle cards don't affect it",
            (target, card, game, played) => { });

        // ───────────── Fired-Up Lin Fei ─────────────
        /// <summary>Fired-Up Lin Fei: gets an additional attack every turn (see LegendCard.AttacksPerTurn). The effect only gives the card its text.</summary>
        public const int LinFeiId = 2008;

        public static readonly Effect LinFei_WhileInPlay = new Effect(
            "This legend gets an additional attack every turn",
            (target, card, game, played) => { });

        // ───────────── Brawlfest ─────────────
        /// <summary>Brawlfest: whenever a legend dies, its owner's opponent draws a card (see Game.ResolveDeaths).</summary>
        public const int BrawlfestId = 112;

        public static readonly Effect Brawlfest_WhileInPlay = new Effect(
            "Whenever a legend is eliminated, the player who eliminated it draws a card",
            (target, card, game, played) => { });

        // ───────────── Western Air Temple ─────────────
        public const int WesternAirTempleId = 113;

        /// <summary>Swaps the legend's current HP and attack. Max HP moves by the same amount, so damage taken is kept,
        /// and swapping twice gives the same numbers back.</summary>
        static void TempleSwap(LegendCard legend)
        {
            int hp = legend.CurrentHP, power = legend.Power;
            legend.ModifyStat(Stat.Health, power - hp);
            legend.ModifyStat(Stat.Power, hp - power);
            legend.SwappedByTemple = !legend.SwappedByTemple;
        }

        public static readonly Effect WesternAirTemple_WhenPlayed = new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    if (!legend.SwappedByTemple) TempleSwap(legend);
            });

        public static readonly Effect WesternAirTemple_WhileInPlay = new Effect(
            "Every legend's health and power are swapped. They swap back when the stage leaves",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend && !legend.SwappedByTemple) TempleSwap(legend);
            });

        public static readonly Effect WesternAirTemple_WhenDiscarded = new Effect(
            "N/A",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    if (legend.SwappedByTemple) TempleSwap(legend);
            });

        /// <summary>Psycho Power: stacks on a legend, which gets an additional attack every turn (see LegendCard.AttacksPerTurn).</summary>
        public const int PsychoPowerId = 540;

        public static readonly Effect PsychoPower = new Effect(
            "The legend gets an additional attack every turn",
            (target, card, game, played) =>
            {
                // Played after the legend's first attack this turn: it has attacks left again. (The card is stacked
                // after this runs, so AttacksPerTurn doesn't count it yet.)
                if (target is LegendCard legend)
                    legend.AttackedThisTurn = legend.AttacksThisTurn >= legend.AttacksPerTurn + 1;
            });

        /// <summary>The Test Lab: stacks on a legend and gives it the while-in-play effect of a random legend, one it doesn't have yet.</summary>
        public static readonly Effect TestLab = new Effect(
            "The legend gets a random While In Play effect",
            (target, card, game, played) =>
            {
                if (!(target is LegendCard legend) || !(card is BattleCard lab)) return;
                lab.GrantedEffect = null; // played before and taken back (Abracadabra): a new roll
                List<Effect> pool = CardCatalogue.All.OfType<LegendCard>()
                    .Select(l => l.WhileInPlayEffect).Where(e => e != null && !legend.HasAbility(e)).Distinct().ToList();
                if (pool.Count == 0) return;
                lab.GrantedEffect = pool[game.Rng.Next(pool.Count)];
                // Like Psycho Power: the card is stacked after this runs, so AttacksPerTurn doesn't count it yet.
                if (lab.GrantedEffect == LinFei_WhileInPlay)
                    legend.AttackedThisTurn = legend.AttacksThisTurn >= legend.AttacksPerTurn + 1;
                game.Notify($"{legend.Name} gets: {lab.GrantedEffect.Description}");
            });

        /// <summary>
        /// Imposter (#48). The game plays it itself (<see cref="Game"/>.PlayImposter), so this only gives the description.
        /// </summary>
        public static readonly Effect Imposter = new Effect(
            "Summon a decoy disguised as a random legend",
            (target, card, game, played) => { });

        /// <summary>Snow Globe: freezes the targeted opposing legend until a hit shatters it.</summary>
        public static readonly Effect SnowGlobe = new Effect(
            "Freeze an enemy legend",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend)
                    legend.Freeze();
            });

        public static readonly Effect DragonChest = ElementChest(Element.Fire);
        public static readonly Effect WildChest = ElementChest(Element.Wild);
        public static readonly Effect SunkenChest = ElementChest(Element.Arctic);
        public static readonly Effect ShadowChest = ElementChest(Element.Shadow);
        public static readonly Effect CosmicChest = ElementChest(Element.Cosmic);

        static Effect ElementChest(Element element) => new Effect(
            $"Craft {ChestCards} random {element} cards",
            (target, card, game, played) => game.GenerateRandomCards(ChestCards, element, noChests: true));

        public static readonly Effect DarkDuo = new Effect(
            "Craft 2 random Shadow legends",
            (target, card, game, played) => game.GenerateRandomCards(2, Element.Shadow, CardType.Legend));

        public static readonly Effect WitchParty = new Effect(
            "Craft Fait, Witch Scarlet, Amethyst Scythe and Galaxy Lance",
            (target, card, game, played) =>
            {
                game.GenerateCard(4004);  // Fait
                game.GenerateCard(23004); // Amethyst Scythe
                game.GenerateCard(3006);  // Witch Scarlet
                game.GenerateCard(21000); // Galaxy Lance
            });

        public static readonly Effect Adrenaline = new Effect(
            "One of your legends can attack again",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend)
                    legend.RefundAttack();
            });

        public static readonly Effect DeathsHour = new Effect(
            "Every legend's health becomes 1",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    if (!game.IgnoresBattleCard(legend, card)) legend.SetHealth(1);
            });

        public static readonly Effect CursedKunai = new Effect(
            "Craft a random Katars legend and a random Katars weapon",
            (target, card, game, played) =>
            {
                game.GenerateRandomLegendsWithWeapon(1, Weapon.Katars);
                game.GenerateRandomWeaponCards(1, Weapon.Katars);
            });

        public static readonly Effect YmirsBreath = new Effect(
            "Freeze all enemy legends",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.InactivePlayer.PlayingField)
                    if (!game.IgnoresBattleCard(legend, card)) legend.Freeze();
            });

        /// <summary>Tombstone (#46): the targeted opposing legend is eliminated, whatever its HP.</summary>
        public static readonly Effect Tombstone = new Effect(
            "Eliminate an enemy legend",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend)
                    legend.LoseHealth(Math.Max(1, legend.CurrentHP));
            });

        public const int FalloutDamage = 999;

        /// <summary>Fallout (the battle card, and Final Form Petra when eliminated): a hit of 999 damage on every legend on
        /// the board, both sides. Armor blocks it like a hit from an attack (and loses 1).</summary>
        public static readonly Effect Fallout = new Effect(
            $"Deal {FalloutDamage} damage to every legend",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
                    if (!game.IgnoresBattleCard(legend, card)) legend.TakeHit(FalloutDamage);
            });

        /// <summary>Superfan Brynn: your legends that use a Spear or an Axe get the card's boost, then craft a random Spear and a random Axe.</summary>
        public static readonly Effect SuperfanBrynn = new Effect(
            "Give all your Spear and Axe legends +2/+2. Craft a random Spear and a random Axe",
            (target, card, game, played) =>
            {
                if (!(card is BattleCard battle)) return;
                foreach (LegendCard legend in game.ActivePlayer.PlayingField.ToList())
                {
                    if (UsesWeapon(legend, Weapon.Spear) || UsesWeapon(legend, Weapon.Axe))
                    {
                        legend.ModifyStat(Stat.Health, battle.HealthModifier);
                        legend.ModifyStat(Stat.Power, battle.PowerModifier);
                    }
                }
                game.GenerateRandomWeaponCards(1, Weapon.Spear);
                game.GenerateRandomWeaponCards(1, Weapon.Axe);
            });

        static bool UsesWeapon(LegendCard legend, Weapon weapon) =>
            legend.HasWeapon(weapon);

        /// <summary>Art Class: craft 2 random legends that cost 2 or less.</summary>
        public static readonly Effect ArtClass = new Effect(
            "Craft 2 random legends that cost 2 or less",
            (target, card, game, played) => game.GenerateRandomLegends(2, maxCost: 2));

        /// <summary>Afterlife: the legend picked from your discard pile returns to your hand, fresh (crafted ones stay crafted).</summary>
        public static readonly Effect Afterlife = new Effect(
            "Revive a legend of your choice: put it from your discard pile into your hand",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) game.ReturnFromDiscard(card.Owner, legend);
            });

        /// <summary>Wanted (#47): stays stacked on the legend; see <see cref="Game.WantedAllows"/>.</summary>
        public const int WantedId = 535;

        /// <summary>Beta Cupcake: one of your legends is no longer stunned, frozen, burned or bleeding.</summary>
        public static readonly Effect BetaCupcake = new Effect(
            "Cure one of your legends of every status effect (stun, freeze, burn and bleeding)",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) legend.CureStatuses();
            });

        /// <summary>Serene Night: your legends in play are cured of every status effect, heal to full HP and are immune (see <see cref="LegendCard.IsProtected"/>) until your next turn.</summary>
        public static readonly Effect SereneNight = new Effect(
            "Your legends are cured and heal to full health. Until your next turn, they can't lose health and are immune to enemy attacks, hexes and battle cards",
            (target, card, game, played) =>
            {
                foreach (LegendCard legend in card.Owner.PlayingField)
                {
                    legend.CureStatuses();
                    legend.GainHealth(Math.Max(0, legend.BaseHealth - legend.CurrentHP));
                    legend.IsProtected = true;
                }
            });

        /// <summary>Full Armor: the legend gets 3 armor (blocks its next 3 hits from attacks, whatever the damage).</summary>
        public static readonly Effect FullArmor = new Effect(
            "Give one of your legends 3 armor",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend) legend.GainArmor(3);
            });

        public static readonly Effect The_Finger = new Effect(
            "An enemy legend's power becomes 0",
            (target, card, game, played) =>
            {
                if (target is LegendCard legend)
                    legend.SetPower(0);
            });

        public static readonly Effect ScytheForever = new Effect(
            "Craft 3 random Scythe weapons",
            (target, card, game, played) => game.GenerateRandomWeaponCards(3, Weapon.Scythe));

        public static readonly Effect DidShawWinYet = new Effect(
            "Craft 2 copies of The Rock",
            (target, card, game, played) =>
            {
                for (int i = 0; i < 2; i++)
                    game.GenerateCard(6003); // The Rock
            });

        /// <summary>Snowman Kor, when eliminated: its owner gets a Snowball, whoever's turn it is.</summary>
        public static readonly Effect SnowmanKor_Snowball = new Effect(
            "Craft a Snowball",
            (target, card, game, played) =>
            {
                if (card?.Owner != null) game.GenerateCardFor(card.Owner, SnowballId);
            });

        // ───────────── Shared helpers ─────────────

        public static void StunLegendCard(object target)
        {
            if (target is LegendCard legend)
                legend.Stun();
        }

        /// <summary>Damages every legend on the board (both players) except those of the immune elements.</summary>
        static void StartTurnDamage(Game game, int damage, params Element[] immuneElements)
        {
            foreach (LegendCard legend in game.GetAllLegendsOnPlayingField())
            {
                // Health loss, not a hit: it doesn't break the ice (nor does armor block it).
                if (!immuneElements.Contains(legend.Element) && damage > 0)
                    legend.LoseHealth(damage);
            }
        }

        static void ModifyStatOfAllLegends(Game game, IList<Element> elements, Stat stat, int amount)
        {
            foreach (Player p in game.Players)
            {
                foreach (LegendCard legend in p.PlayingField)
                {
                    if (elements.Contains(legend.Element))
                        legend.ModifyStat(stat, amount);
                }
            }
        }
    }
}
