using System;
using System.Collections.Generic;
using System.Linq;
using AC = BrawlTCG.Core.AttackCatalogue;
using EC = BrawlTCG.Core.EffectCatalogue;

namespace BrawlTCG.Core
{
    public static class CardCatalogue
    {
        static LegendCard Legend(int id, string name, int cost, Element element, string art, int power, int health,
            Weapon primary, Weapon? secondary, Attack[] attacks, Effect whenPlayed = null, Effect whileInPlay = null,
            Effect whenEliminated = null, int armor = 0, Effect startTurn = null)
            => new LegendCard(id, name, cost, element, art, power, health, primary, secondary, attacks, startTurnEffect: startTurn,
                whenPlayedEffect: whenPlayed, whileInPlayEffect: whileInPlay, whenDiscardedEffect: whenEliminated, armor: armor);

        static Attack[] A(params Attack[] attacks) => attacks;

        static WeaponCard W(int id, string name, Element element, string art, Weapon weapon)
            => new WeaponCard(id, name, 1, element, art, weapon);

        /// <summary>A special 2-cost weapon: +2 elemental bonus instead of +1.</summary>
        static WeaponCard W2(int id, string name, Element element, string art, Weapon weapon)
            => new WeaponCard(id, name, 2, element, art, weapon);

        /// <summary>A special 3-cost weapon: +2 elemental bonus, and every attack of its legend gets <paramref name="perk"/>.</summary>
        static WeaponCard W3(int id, string name, Element element, string art, Weapon weapon, WeaponPerk perk)
            => new WeaponCard(id, name, 3, element, art, weapon, perk);

        /// <summary>A special 4-cost weapon: +3 elemental bonus, and every attack of its legend gets <paramref name="perk"/>.</summary>
        static WeaponCard W4(int id, string name, Element element, string art, Weapon weapon, WeaponPerk perk)
            => new WeaponCard(id, name, 4, element, art, weapon, perk, elementalBonus: 3);

        /// <summary>Card prototypes in catalogue order. Never handed out directly; <see cref="Create"/> clones them.</summary>
        static readonly Card[] Prototypes =
        {
            // Essence
            new EssenceCard(0, "Essence", 0, Element.Magic, "Essence", EC.Essence),

            // Stages
            new StageCard(100, "Mustafar", 2, Element.Fire, "Mustafar", startTurnEffect: EC.Mustafar, whileInPlayEffect: EC.Mustafar_WhileInPlay),
            new StageCard(101, "Fangwild", 4, Element.Nature, "Fangwild", startTurnEffect: EC.Fangwild),
            new StageCard(102, "Matrix", 1, Element.Cosmic, "Matrix"),
            new StageCard(103, "The Workshop", 2, Element.Fire, "TheWorkshop", startTurnEffect: EC.Workshop_StartTurn, whenPlayedEffect: EC.Workshop_WhenPlayed, whenDiscardedEffect: EC.Workshop_Discarded),
            new StageCard(104, "Evil Hideout", 3, Element.Wild, "Evil_Hideout", whenPlayedEffect: EC.EvilHideout_WhenPlayed, whileInPlayEffect: EC.EvilHideout_WhileInPlay, whenDiscardedEffect: EC.EvilHideout_WhenDiscarded),
            new StageCard(105, "Space Time", 1, Element.Cosmic, "SpaceTime", startTurnEffect: EC.SpaceTime),
            new StageCard(106, "Atlantis", 3, Element.Arctic, "Atlantis", startTurnEffect: EC.Atlantis_StartTurn, whenPlayedEffect: EC.Atlantis_WhenPlayed, whileInPlayEffect: EC.Atlantis_WhileInPlay, whenDiscardedEffect: EC.Atlantis_WhenDiscarded),
            new StageCard(107, "Silent Galaxy", 5, Element.Cosmic, "SilentGalaxy", startTurnEffect: EC.SilentGalaxy_StartTurn, whenPlayedEffect: EC.SilentGalaxy_WhenPlayed, whileInPlayEffect: EC.SilentGalaxy_WhilePlay, whenDiscardedEffect: EC.SilentGalaxy_WhenDiscarded),
            new StageCard(108, "Sozin's Comet", 5, Element.Fire, "SozinsComet", whenPlayedEffect: EC.SozinsComet_WhenPlayed, whileInPlayEffect: EC.SozinsComet_WhileInPlay, whenDiscardedEffect: EC.SozinsComet_WhenDiscarded),
            new StageCard(109, "Full Eclipse", 5, Element.Arctic, "FullEclipse", whenPlayedEffect: EC.FullEclipse_WhenPlayed, whileInPlayEffect: EC.FullEclipse_WhileInPlay, whenDiscardedEffect: EC.FullEclipse_WhenDiscarded),
            new StageCard(EC.LeavesFromTheVineId, "Leaves From the Vine", 2, Element.Fire, "LeavesFromTheVine", startTurnEffect: EC.LeavesFromTheVine_StartTurn, whenPlayedEffect: EC.LeavesFromTheVine_WhenPlayed, whileInPlayEffect: EC.LeavesFromTheVine_WhilePlay, whenDiscardedEffect: EC.SilentGalaxy_WhenDiscarded),
            new StageCard(EC.BrawlfestId, "Brawlfest", 2, Element.Wild, "Brawlfest", whileInPlayEffect: EC.Brawlfest_WhileInPlay),
            new StageCard(EC.WesternAirTempleId, "Western Air Temple", 3, Element.Wild, "WesternAirTemple", whenPlayedEffect: EC.WesternAirTemple_WhenPlayed, whileInPlayEffect: EC.WesternAirTemple_WhileInPlay, whenDiscardedEffect: EC.WesternAirTemple_WhenDiscarded),
            new StageCard(110, "Mako's Reef", 7, Element.Arctic, "Avatar_Makos_Reef", whenPlayedEffect: EC.MakosReef_WhenPlayed, whileInPlayEffect: EC.MakosReef_WhileInPlay, whenDiscardedEffect: EC.MakosReef_WhenDiscarded),

            // Nature legends                                              power hp
            Legend(1000, "Briar Rose", 3, Element.Nature, "BriarRose", 6, 9, Weapon.Spear, Weapon.Greatsword, A(AC.Spear_Stab, AC.Any_BlowAKiss)),
            Legend(1001, "Forest Guardian", 2, Element.Nature, "ElvenhollowMagyar", 1, 13, Weapon.Hammer, Weapon.Greatsword, A(AC.Greatsword_Swing, AC.Greatsword_String)),
            Legend(1002, "Deathcap", 7, Element.Nature, "DeathCap", 10, 5, Weapon.Spear, Weapon.Orb, A(AC.Spear_Stab, AC.Orb_Swing, AC.DeathCap_Storm)),
            Legend(1003, "Rayman", 3, Element.Nature, "Rayman", 7, 7, Weapon.Gauntlets, Weapon.Axe, A(AC.Axe_Swing, AC.Gauntlets_Punch, AC.Gauntlets_PowerPunch)),
            Legend(1004, "Kor", 2, Element.Nature, "Kor", 0, 16, Weapon.Gauntlets, Weapon.Hammer, A()),
            Legend(1005, "Yumiko", 4, Element.Nature, "Yumiko", 3, 15, Weapon.Bow, Weapon.Hammer, A(AC.Hammer_Swing, AC.Hammer_Gimp, AC.Yumiko_GrabOrbs)),
            Legend(1006, "Forest Spirit", 1, Element.Nature, "Forest_Spirit", 4, 1, Weapon.Bow, null, A(AC.ForestSpirit_Explode, AC.ForestSpirit_Heal, AC.ForestSpirit_HealingArrow)),
            Legend(1007, "Demon Bride", 3, Element.Nature, "Demon_Bride", 4, 9, Weapon.Sword, Weapon.Spear, A(AC.Sword_Slash, AC.Any_BlowAKiss)),
            Legend(1008, "Faerie Queen", 3, Element.Nature, "RealQueen", 1, 7, Weapon.Spear, Weapon.Greatsword, A(AC.Spear_Stab, AC.Greatsword_Swing), whileInPlay: EC.BoostAllNatureLegendsStats_WhileInPlay),
            // Fire legends
            Legend(2000, "Iron Lady", 5, Element.Fire, "IronLady", 7, 15, Weapon.RocketLance, Weapon.Scythe, A(AC.Scythe_Slash, AC.Scythe_Gimp, AC.Lance_Flamethrower, AC.Artemis_IronLady_MeltDown)),
            Legend(2001, "Heatblast", 4, Element.Fire, "Heatblast", 9, 6, Weapon.Blasters, Weapon.Spear, A(AC.Blaster_Shot, AC.Spear_Stab, AC.Heatblast_Incinerate)),
            Legend(2002, "Ulgrim", 5, Element.Fire, "Ulgrim", 5, 16, Weapon.Axe, Weapon.RocketLance, A(AC.Axe_Swing, AC.Lance_Poke, AC.Lance_Flamethrower, AC.Any_CraftFireCard), whenPlayed: EC.GenerateAndPlayWorkshop),
            Legend(2003, "Molten Kor", 3, Element.Fire, "MoltenKor", 0, 16, Weapon.Gauntlets, Weapon.Hammer, A(), whenPlayed: EC.GenerateAndPlayMustafar),
            Legend(2004, "Jhala", 3, Element.Fire, "Jhala", 11, 1, Weapon.Axe, Weapon.Sword, A(AC.Sword_Slash, AC.Axe_Swing)),
            Legend(2005, "Hothead Jiro", 2, Element.Fire, "Hothead_Jiro", 4, 4, Weapon.Sword, Weapon.Scythe, A(AC.Sword_Slash, AC.Scythe_Slash)),
            Legend(2006, "Fury Shang", 3, Element.Fire, "FuryShang", 4, 8, Weapon.Gauntlets, Weapon.Spear, A(AC.Spear_Stab, AC.Gauntlets_Punch), whileInPlay: EC.BoostFireLegendStats_WhileInPlay),
            Legend(2007, "Seven", 2, Element.Fire, "Seven", 4, 4, Weapon.Spear, Weapon.Cannon, A(AC.Cannon_Blast, AC.Seven_CraftWeapons)),
            Legend(EC.LinFeiId, "Fired-Up Lin Fei", 9, Element.Fire, "FiredUpLinFei", 14, 20, Weapon.Cannon, Weapon.Katars, A(AC.Cannon_Blast, AC.Katar_Slash, AC.LinFei_FireDance), whileInPlay: EC.LinFei_WhileInPlay),
            // Cosmic legends
            Legend(3000, "Artemis", 3, Element.Cosmic, "Artemis", 5, 12, Weapon.RocketLance, Weapon.Scythe, A(AC.Scythe_Slash, AC.Scythe_Gimp, AC.Lance_Flamethrower)),
            Legend(3001, "Orion", 3, Element.Cosmic, "Orion", 4, 12, Weapon.RocketLance, Weapon.Spear, A(AC.Spear_Stab, AC.Lance_Flamethrower)),
            Legend(3002, "Wu Shang", 4, Element.Cosmic, "Spyrox_WuShang", 7, 13, Weapon.Gauntlets, Weapon.Spear, A(AC.Spear_Stab, AC.Gauntlets_Punch, AC.WuShang_DownSig)),
            Legend(3003, "Aurora Brynn", 5, Element.Cosmic, "AuroraBrynn", 10, 16, Weapon.Axe, Weapon.Spear, A(AC.Axe_Swing, AC.Spear_Stab)),
            Legend(3004, "Astro Commander", 4, Element.Cosmic, "AstralCoreAda", 14, 3, Weapon.Blasters, Weapon.Spear, A(AC.Blaster_Shot, AC.AstroCommander_Silence)),
            Legend(3005, "Breaker Shang", 2, Element.Cosmic, "Breaker_Shang", 5, 3, Weapon.Gauntlets, Weapon.Spear, A(AC.Spear_Stab, AC.Gauntlets_Punch, AC.Any_CraftCosmicCard)),
            Legend(3007, "High Priestess", 5, Element.Cosmic, "HighPriestess", 8, 18, Weapon.Spear, Weapon.Katars, A(AC.Spear_Stab, AC.Spear_CosmicSlam, AC.Katar_Slash, AC.Priestess_ShiftToMagic)),
            Legend(3008, "Spectral Guardian", 4, Element.Cosmic, "SpectralGuardian", 1, 28, Weapon.Greatsword, Weapon.Hammer, A(AC.Greatsword_String, AC.SpectralGuardian_ArmorUp)),
            Legend(3006, "Witch Scarlet", 2, Element.Cosmic, "WitchScarlet", 1, 6, Weapon.Hammer, Weapon.RocketLance, A(AC.Hammer_Swing, AC.Lance_Poke, AC.Any_GenerateAndPlayMatrix)),
            Legend(3009, "Thea", 7, Element.Cosmic, "Thea", 10, 8, Weapon.BattleBoots, Weapon.RocketLance, A(AC.Thea_SuperSpeed, AC.Thea_KickAndRetreat, AC.Thea_LanceThrow, AC.Thea_Silence)),
            // Magic legends
            Legend(4000, "Arcadia", 3, Element.Magic, "FaerieQueen", 6, 8, Weapon.Spear, Weapon.Greatsword, A(AC.Spear_Stab, AC.Greatsword_Swing, AC.Greatsword_String, AC.Arcadia_PinkRoses)),
            Legend(4001, "Enchantress", 4, Element.Magic, "Enchantress", 0, 15, Weapon.Scythe, Weapon.Orb, A(AC.Enchantress_EnchantHealth, AC.Enchantress_EnchantPower, AC.Enchantress_CurseHealth, AC.Enchantress_CursePower), whenPlayed: EC.CraftAbracadabra),
            Legend(4003, "Plague Knight", 4, Element.Magic, "PlagueKnight", 1, 14, Weapon.Gauntlets, Weapon.Katars, A(AC.PlagueKnight_GrabHealingPotion, AC.Any_CraftBattleCard)),
            Legend(4004, "Fait", 3, Element.Magic, "Fait", 6, 6, Weapon.Scythe, Weapon.Orb, A(AC.Scythe_Slash, AC.Orb_Swing, AC.Any_BurnForThreeCard)),
            Legend(EC.StarSpeakerId, "Star Speaker", 6, Element.Cosmic, "StarSpeaker", 11, 16, Weapon.Scythe, Weapon.Orb, A(AC.Scythe_Slash, AC.Orb_Swing, AC.StarSpeaker_ReadTheStars, AC.StarSpeaker_CraftShootingStar)),
            Legend(4005, "High Priestess", 5, Element.Magic, "HighPriestessMagic", 8, 18, Weapon.Spear, Weapon.Katars, A(AC.Spear_Stab, AC.Spear_CosmicSlam, AC.Katar_Slash, AC.Priestess_ShiftToCosmic)),
            Legend(EC.HeadmasterId, "Headmaster", 7, Element.Magic, "Headmaster", 12, 18, Weapon.Scythe, Weapon.Orb, A(AC.Scythe_Slash, AC.Orb_Swing, AC.StarSpeaker_ReadTheStars, AC.StarSpeaker_CraftShootingStar), whenPlayed: EC.Headmaster_WhenPlayed),
            // Shadow legends
            Legend(4002, "Dark Mage", 5, Element.Shadow, "DarkMage", 11, 12, Weapon.Scythe, Weapon.Orb, A(AC.Scythe_Slash, AC.DarkMage_CraftScythe)),
            Legend(5000, "Caspian", 2, Element.Shadow, "MasterThief", 4, 4, Weapon.Gauntlets, Weapon.Katars, A(AC.Any_BurnForThreeCard, AC.MasterThief_GrabBomb)),
            Legend(5001, "Raymesis", 5, Element.Shadow, "Raymesis", 9, 16, Weapon.Gauntlets, Weapon.Axe, A(AC.Axe_Swing, AC.Raymesis_Devour)),
            Legend(EC.MastermindId, "Mastermind", 4, Element.Shadow, "Loki", 5, 10, Weapon.Katars, Weapon.Scythe, A(AC.Scythe_Slash), whenPlayed: EC.Mastermind_WhenPlayed, whileInPlay: EC.StageLock_WhileInPlay),
            Legend(5003, "Ninja Spirit", 2, Element.Shadow, "Ninja_Spirit", 3, 1, Weapon.Sword, null, A(AC.NinjaSpirit_PhantomSlash)),
            Legend(5004, "Hellshot Hattori", 3, Element.Shadow, "Hellshot_Hattori", 8, 6, Weapon.Sword, Weapon.Blasters, A(AC.Sword_Slash, AC.Blaster_Shot, AC.Blaster_DoubleShot)),
            Legend(5005, "Dullahan Jiro", 3, Element.Shadow, "DullahanJiro", 5, 7, Weapon.Sword, Weapon.Scythe, A(AC.Sword_Slash, AC.Scythe_Slash, AC.Jiro_SpawnAndPlayNinjaSpirit)),
            Legend(5006, "Kitsune Hattori", 5, Element.Shadow, "Kitsune", 12, 10, Weapon.Sword, Weapon.Spear, A(AC.Sword_Slash, AC.Spear_Stab)),
            Legend(5007, "Final Form Petra", 10, Element.Shadow, "FinalFormPetra", 18, 25, Weapon.Gauntlets, Weapon.Orb, A(AC.Gauntlets_Punch, AC.Orb_Swing), whenEliminated: EC.Fallout),
            Legend(5008, "Crow", 3, Element.Shadow, "Crow", 5, 1, Weapon.Katars, null, A(AC.Owl_WingAttack)),
            Legend(EC.StalkerId, "Stalker", 6, Element.Shadow, "Stalker", 2, 16, Weapon.RocketLance, Weapon.Katars, A(AC.Stalker_Stab, AC.Stalker_Assassinate), whenPlayed: EC.Stalker_WhenPlayed, whileInPlay: EC.Stalker_WhileInPlay),
            Legend(5010, "Bats", 2, Element.Shadow, "Bats", 1, 1, Weapon.Katars, null, A(AC.Owl_WingAttack), startTurn: EC.Bats_StartTurn),
            // Wild legends
            Legend(6000, "The Minotaur", 5, Element.Wild, "Teros", 10, 15, Weapon.Axe, Weapon.Hammer, A(AC.Axe_Swing, AC.Hammer_Swing)),
            Legend(6001, "Fox Spirit", 2, Element.Wild, "Fox_Spirit", 1, 6, Weapon.Bow, Weapon.Hammer, A(AC.Hammer_Swing, AC.Yumiko_GrabOrbs)),
            Legend(6002, "Dander", 1, Element.Wild, "Dander", 5, 2, Weapon.Katars, null, A(AC.Katar_Slash)),
            Legend(6003, "The Rock", 5, Element.Wild, "TheRock", 4, 20, Weapon.Hammer, Weapon.Katars, A(AC.Hammer_Swing, AC.Katar_Slash)),
            Legend(EC.BountyHunterId, "Bounty Hunter", 6, Element.Wild, "BountyHunter", 12, 12, Weapon.Blasters, Weapon.Orb,
                A(AC.Blaster_Shot, AC.Blaster_DoubleShot, AC.BountyHunter_SetBounty), whileInPlay: EC.BountyHunter_WhileInPlay),
            // Arctic legends
            Legend(7000, "Snowman Kor", 4, Element.Arctic, "SnowmanKor", 0, 16, Weapon.Gauntlets, Weapon.Hammer, A(AC.Kor_Freeze), whenEliminated: EC.SnowmanKor_Snowball),
            Legend(7001, "Atlantean Ada", 2, Element.Arctic, "Atlantean_Ada", 2, 5, Weapon.Blasters, Weapon.Spear, A(AC.Blaster_Shot, AC.Spear_Stab, AC.Ada_SpawnAndPlayAtlantis)),
            Legend(7002, "Alpine Kaya", 4, Element.Arctic, "AlpineKaya", 2, 16, Weapon.Spear, Weapon.Bow, A(AC.Kaya_CraftSnowball, AC.Kaya_BuildASnowman)),
            Legend(7003, "Owl Spirit", 4, Element.Arctic, "OwlSpirit", 5, 5, Weapon.Katars, null, A(AC.Owl_WingAttack, AC.Owl_IcicleThrow)),
            Legend(7004, "Snow Stalker", 6, Element.Arctic, "SnowStalker", 8, 20, Weapon.Spear, Weapon.Bow, A(AC.Spear_Stab, AC.Stalker_SnowArrow, AC.Stalker_SummonOwlSpirit)),

            // Weapons
            W2(13000, "Axe of Regrowth", Element.Nature, "Axe_of_Regrowth", Weapon.Axe),
            W2(13001, "Buzz Axe", Element.Wild, "BuzzAxe", Weapon.Axe),
            W(13002, "Boiling Point", Element.Fire, "BoilingPoint", Weapon.Axe),
            W2(13003, "Bifrost Edge", Element.Cosmic, "BifrostEdge", Weapon.Axe),
            W(13004, "Darkheart Axe", Element.Shadow, "DarkheartAxe", Weapon.Axe),
            W4(13005, "Permafrost", Element.Arctic, "Permafrost", Weapon.Axe, WeaponPerk.Freeze | WeaponPerk.Bleed),
            W3(13006, "Chopsicle", Element.Arctic, "Chopsicle", Weapon.Axe, WeaponPerk.Freeze),
            W(13007, "Snow Shovel", Element.Arctic, "SnowShovel", Weapon.Axe),
            W2(13008, "Goofy Goober", Element.Arctic, "GoofyGoober", Weapon.Axe),
            W3(13009, "Flashfire", Element.Fire, "Flashfire", Weapon.Axe, WeaponPerk.Burn),
            W4(13010, "Axe of 1000 Battles", Element.Fire, "AxeOf1000Battles", Weapon.Axe, WeaponPerk.Burn | WeaponPerk.Bleed),
            W(13011, "Ship Wheel", Element.Arctic, "ShipWheel", Weapon.Axe),
            W(13012, "Koa Wood Axe", Element.Wild, "KoaWoodAxe", Weapon.Axe),
            W(13013, "Dwarven-Forged Axe", Element.Fire, "DwarvenForgedAxe", Weapon.Axe),
            W2(13014, "Twinkling Justice", Element.Cosmic, "TwinklingJustice", Weapon.Axe),
            W(14000, "Molten Boots", Element.Fire, "MoltenBoots", Weapon.BattleBoots),
            W3(15000, "Blazing Fire", Element.Fire, "BlazingFire", Weapon.Blasters, WeaponPerk.Burn),
            W(15001, "Revolvers", Element.Shadow, "Revolvers", Weapon.Blasters),
            W(15002, "Aqua Blasters", Element.Arctic, "Aqua_Blasters", Weapon.Blasters),
            W(15003, "Splish Splash", Element.Arctic, "Splish_Splash", Weapon.Blasters),
            W(15004, "Hardlight Blasters", Element.Cosmic, "HardlightBlasters", Weapon.Blasters),
            W3(15005, "Ani Electrode", Element.Cosmic, "AniElectrode", Weapon.Blasters, WeaponPerk.Stun),
            W(16000, "Sakura Strike", Element.Nature, "Sakura_Strike", Weapon.Bow),
            W(16001, "North Wind", Element.Arctic, "TheNorthWind", Weapon.Bow),
            W4(16002, "Empress' Favor", Element.Fire, "EmpressFavor", Weapon.Bow, WeaponPerk.Burn | WeaponPerk.Stun),
            W(26000, "Molten Cannon", Element.Fire, "MoltenCannon", Weapon.Cannon),
            W(17000, "Sleight of Hand", Element.Shadow, "Sleight_of_Hand", Weapon.Gauntlets),
            W(17001, "Rippers", Element.Wild, "MordexGaunts", Weapon.Gauntlets),
            W(17002, "Hot Lava", Element.Fire, "HotLava", Weapon.Gauntlets),
            W(17003, "Infinite & Absolute", Element.Cosmic, "InfiniteAndAbsolute", Weapon.Gauntlets),
            W(17004, "Spine-Chilling Fists", Element.Nature, "SpineChillingFists", Weapon.Gauntlets),
            W(18000, "Law of the Land", Element.Nature, "LawOfTheLand", Weapon.Greatsword),
            W2(18001, "Vinetouched Greatsword", Element.Nature, "VinetouchedGreatsword", Weapon.Greatsword),
            W(19000, "Primrose Mallet", Element.Nature, "Primrose_Mallet", Weapon.Hammer),
            W(19001, "Chikara", Element.Wild, "Chikara", Weapon.Hammer),
            W(19002, "Ice Crusher", Element.Arctic, "IceCrusher", Weapon.Hammer),
            W(19003, "Hardlight Hammer", Element.Cosmic, "HardlightHammer", Weapon.Hammer),
            W(19004, "Smasher", Element.Wild, "Smasher", Weapon.Hammer),
            W3(19005, "Circuit Breaker", Element.Shadow, "CircuitBreaker", Weapon.Hammer, WeaponPerk.Stun),
            W3(19006, "Menace Maul", Element.Shadow, "MenaceMaul", Weapon.Hammer, WeaponPerk.Bleed),
            W(20000, "Nightmare Claws", Element.Wild, "Nightmare_Claws", Weapon.Katars),
            W(20001, "Winter Daggers", Element.Arctic, "Winter_Daggers", Weapon.Katars),
            W(20002, "Katars of the Raven", Element.Shadow, "KatarsOfTheRaven", Weapon.Katars),
            W(21000, "Galaxy Lance", Element.Cosmic, "GalaxyLance", Weapon.RocketLance),
            W(21001, "Magma Bolt", Element.Fire, "MagmaBolt", Weapon.RocketLance),
            W3(21002, "Spark of Madness", Element.Shadow, "SparkOfMadness", Weapon.RocketLance, WeaponPerk.Stun),
            W2(21003, "Core Collapse", Element.Cosmic, "CoreCollapse", Weapon.RocketLance),
            W2(22000, "Remnant of Fate", Element.Magic, "RemnantOfFate", Weapon.Orb),
            W(22001, "Sacred Relic", Element.Nature, "SacredRelic", Weapon.Orb),
            W(22002, "Scrying Glass", Element.Cosmic, "ScryingGlass", Weapon.Orb),
            W2(22004, "Eldritch Core", Element.Nature, "EldritchCore", Weapon.Orb),
            W3(22003, "The Firehawk", Element.Fire, "TheFirehawk", Weapon.Orb, WeaponPerk.Burn),
            W(23000, "Searing Blade", Element.Fire, "SearingBlade", Weapon.Scythe),
            W(23001, "Shooting Star", Element.Cosmic, "ShootingStar", Weapon.Scythe),
            W(23002, "Starry Scythe", Element.Cosmic, "StarryScythe", Weapon.Scythe),
            W(23003, "Candlelit Scythe", Element.Fire, "Candlelit_Scythe", Weapon.Scythe),
            W(23004, "Amethyst Scythe", Element.Magic, "Constellation_Carver", Weapon.Scythe),
            W(23005, "Necro Aura", Element.Shadow, "NecromanticAuraBlack", Weapon.Scythe),
            W3(24000, "Magma Spear", Element.Fire, "MagmaSpear", Weapon.Spear, WeaponPerk.Burn),
            W(24001, "Piercing Regret", Element.Nature, "PiercingRegret", Weapon.Spear),
            W(24002, "Sweet Magi", Element.Cosmic, "SweetMagi", Weapon.Spear),
            W2(24003, "Shattering Star", Element.Cosmic, "ShatteringStar", Weapon.Spear),
            W3(24004, "Glacier's Grace", Element.Arctic, "GlaciersGrace", Weapon.Spear, WeaponPerk.Freeze),
            W(24005, "Hand Saw", Element.Wild, "HandSaw", Weapon.Spear),
            W(24006, "Holy Covenant", Element.Magic, "HolyCovenant", Weapon.Spear),
            W(24007, "Shadow Spear", Element.Shadow, "ShadowSpear", Weapon.Spear),
            W3(24008, "Thermal Runaway", Element.Cosmic, "ThermalRunaway", Weapon.Spear, WeaponPerk.Stun),
            W(25000, "Shadow Edge", Element.Shadow, "ShadowEdge", Weapon.Sword),
            W(25001, "Mahou Shoujo", Element.Magic, "MahouShoujo", Weapon.Sword),
            W3(25002, "Frozen Edge", Element.Arctic, "FrozenEdge", Weapon.Sword, WeaponPerk.Freeze),
            W(25003, "Ancestor's Flame", Element.Fire, "Ancestors_Flame", Weapon.Sword),

            // Battle cards
            new BattleCard(500, "Bouncy Bomb", 3, "When Played: Deal 7 damage to an enemy legend", Element.Shadow, "BouncyBomb", oneTimeUse: true, stackable: false, friendlyFire: false, whenPlayedEffect: EC.BattleCardDirectDamageWhenPlayed, damage: 7),
            new BattleCard(501, "Vial of Crows", 1, "When Played: Heal one of your legends 6 health", Element.Shadow, "Vial_of_Crows", true, false, true, EC.BattleCardHealWhenPlayed, healthModifier: 6),
            new BattleCard(502, "Snowball", 2, "When Played: Deal 3 damage to an enemy legend", Element.Arctic, "Snowball", true, false, false, EC.BattleCardDirectDamageWhenPlayed, damage: 3),
            new BattleCard(503, "Super Saiyan", 6, "When Played: Give one of your legends +5/+5", Element.Wild, "SuperSaiyan", false, true, true, EC.BoostHealthAndPower, powerModifier: 5, healthModifier: 5),
            new BattleCard(504, "Orb", 0, "When Played: Deal 1 damage to an enemy legend", Element.Magic, "Orb", true, false, false, EC.BattleCardDirectDamageWhenPlayed, damage: 1),
            new BattleCard(505, "Xull's Fury", 3, "When Played: Give one of your legends +5 power", Element.Fire, "XullsFury", false, true, true, EC.BoostHealthAndPower, powerModifier: 5, healthModifier: 0),
            new BattleCard(506, "Chest", 1, "When Played: Craft 2 random cards", Element.Magic, "CardChest", true, false, true, EC.CardChest, targetRequired: false),
            new BattleCard(507, "<3", 2, "When Played: Give one of your legends +7 max health", Element.Magic, "Avatar_Heart", true, false, true, EC.BoostHealthAndPower, powerModifier: 0, healthModifier: 7),
            new BattleCard(508, "Fire Nation", 2, "When Played: Give all your Fire legends +2/+2", Element.Fire, "Avatar_Fire", true, false, true, EC.BoostHealthAndPowerAllYourLegends, powerModifier: 2, healthModifier: 2, targetElements: new[] { Element.Fire }, multiTarget: true),
            new BattleCard(509, "Water Tribe", 2, "When Played: Give all your Arctic legends +2/+2", Element.Arctic, "Avatar_Water", true, false, true, EC.BoostHealthAndPowerAllYourLegends, powerModifier: 2, healthModifier: 2, targetElements: new[] { Element.Arctic }, multiTarget: true),
            new BattleCard(510, "Krabby Patty", 2, "When Played: Heal one of your legends to full health", Element.Arctic, "Avatar_Krabby_Patty", true, false, true, EC.BattleCardHealWhenPlayed, healthModifier: 1000),
            new BattleCard(511, "Bubble", 1, "When Played: Stun an enemy legend", Element.Arctic, "Bubble", oneTimeUse: true, stackable: false, friendlyFire: false, whenPlayedEffect: EC.Bubble),
            new BattleCard(512, "Cosmic Chest", 3, "When Played: Craft 2 random Cosmic cards", Element.Cosmic, "Cosmic_Chest", true, false, true, EC.CosmicChest, targetRequired: false),
            new BattleCard(513, "Wild Chest", 3, "When Played: Craft 2 random Wild cards", Element.Wild, "Wild_Chest", true, false, true, EC.WildChest, targetRequired: false),
            new BattleCard(514, "Dragon's Chest", 3, "When Played: Craft 2 random Fire cards", Element.Fire, "Dragon_Chest", true, false, true, EC.DragonChest, targetRequired: false),
            new BattleCard(515, "Sunken Chest", 3, "When Played: Craft 2 random Arctic cards", Element.Arctic, "Sunken_Chest", true, false, true, EC.SunkenChest, targetRequired: false),
            new BattleCard(516, "Forgeborne Chest", 3, "When Played: Craft 2 random Shadow cards", Element.Shadow, "Shadow_Chest", true, false, true, EC.ShadowChest, targetRequired: false),
            new BattleCard(517, "Dark Duo", 4, "When Played: Craft 2 random Shadow legends", Element.Shadow, "DarkDuo", true, false, true, EC.DarkDuo, targetRequired: false),
            new BattleCard(518, "Witch Party", 6, "When Played: Craft Fait, Witch Scarlet, Amethyst Scythe and Galaxy Lance", Element.Magic, "WitchParty", true, false, true, EC.WitchParty, targetRequired: false),
            new BattleCard(519, "Promotion I", 3, "When Played: Give yourself +15 max health", Element.Magic, "Avatar_CollectorsPackI", true, false, false, EC.PromotionI, targetRequired: false),
            new BattleCard(520, "Promotion II", 6, "When Played: Give yourself +30 max health", Element.Magic, "Avatar_CollectorsPack", true, false, false, EC.PromotionII, targetRequired: false),
            new BattleCard(521, "Adrenaline", 2, "When Played: One of your legends can attack again", Element.Nature, "Adrenaline", true, false, true, EC.Adrenaline),
            new BattleCard(522, "Death's Hour", 7, "When Played: Every legend's health becomes 1", Element.Shadow, "DeathsHour", true, false, false, EC.DeathsHour, targetRequired: false),
            new BattleCard(523, "Cursed Kunai", 3, "When Played: Craft a random Katars legend and a random Katars weapon", Element.Shadow, "CursedKunai", true, false, false, EC.CursedKunai, targetRequired: false),
            new BattleCard(524, "Ymir's Breath", 8, "When Played: Freeze all enemy legends", Element.Arctic, "YmirsBreath", true, false, false, EC.YmirsBreath, targetRequired: false),
            new BattleCard(525, "Cody Travis", 5, "When Played: An enemy legend's power becomes 0", Element.Wild, "finger", oneTimeUse: true, stackable: false, friendlyFire: false, whenPlayedEffect: EC.The_Finger),
            new BattleCard(526, "Scythe Forever", 3, "When Played: Craft 3 random Scythe weapons", Element.Cosmic, "sandstorm", true, false, false, EC.ScytheForever, targetRequired: false),
            new BattleCard(527, "Did Shaw Win Yet?", 3, "When Played: Craft 2 copies of The Rock", Element.Wild, "shaw", true, false, false, EC.DidShawWinYet, targetRequired: false),
            new BattleCard(528, "Tombstone", 6, "When Played: Eliminate an enemy legend", Element.Shadow, "Tombstone", oneTimeUse: true, stackable: false, friendlyFire: false, whenPlayedEffect: EC.Tombstone),
            new BattleCard(529, "A-Oooooo", 6, "When Played: Give all your Wild legends +4 power", Element.Wild, "AOooooo", true, false, true, EC.BoostHealthAndPowerAllYourLegends, powerModifier: 4, healthModifier: 0, targetElements: new[] { Element.Wild }, multiTarget: true),
            new BattleCard(530, "Fallout", 9, "When Played: Deal 999 damage to every legend", Element.Fire, "Fallout", true, false, false, EC.Fallout, targetRequired: false),
            new BattleCard(531, "Superfan Brynn", 4, "When Played: Give all your Spear and Axe legends +2/+2. Craft a random Spear and a random Axe", Element.Arctic, "Avatar_Superfan_Brynn", true, false, true, EC.SuperfanBrynn, powerModifier: 2, healthModifier: 2, targetRequired: false),
            new BattleCard(532, "Art Class", 3, "When Played: Craft 2 random legends that cost 2 or less", Element.Magic, "ArtClass", true, false, false, EC.ArtClass, targetRequired: false),
            new BattleCard(533, "Afterlife", 3, "When Played: Revive a legend of your choice: put it from your discard pile into your hand", Element.Shadow, "Afterlife", true, false, false, EC.Afterlife, picksFromDiscard: true),
            new BattleCard(534, "Beta Cupcake", 1, "When Played: Cure one of your legends of every status effect (stun, freeze, burn and bleeding)", Element.Magic, "BetaCupcake", true, false, true, EC.BetaCupcake),
            new BattleCard(536, "Full Armor", 7, "When Played: Give one of your legends 3 armor. Each armor blocks one hit from an attack, whatever the damage", Element.Fire, "FullArmor", true, false, true, EC.FullArmor),
            new BattleCard(EC.BloodShardId, "Blood Shard", 2, "Play this on one of your legends. Every time a legend is eliminated, this legend gets +2/+2", Element.Shadow, "BloodShard", oneTimeUse: false, stackable: true, friendlyFire: true),
            new BattleCard(EC.PsychoPowerId, "Psycho Power", 5, "Play this on one of your legends. It gets an additional attack every turn", Element.Magic, "PsychoPower", oneTimeUse: false, stackable: true, friendlyFire: true, whenPlayedEffect: EC.PsychoPower),
            new BattleCard(EC.FireballsId, "Fireballs", 5, "When Played: Deal 5 damage to every enemy legend", Element.Fire, "Fireballs", oneTimeUse: true, stackable: false, friendlyFire: false, whenPlayedEffect: EC.Fireballs, targetRequired: false),
            new BattleCard(EC.AbracadabraId, "Abracadabra", 2, "When Played: Return one of your legends and every card on it to your hand", Element.Magic, "Abracadabra", oneTimeUse: true, stackable: false, friendlyFire: true, whenPlayedEffect: EC.Abracadabra),
            new BattleCard(EC.ShootingStarCardId, "Shooting Star", 4, "When Played: Choose a legend from your deck and put it in your hand, then shuffle your deck", Element.Cosmic, "ShootingStarCard", oneTimeUse: true, stackable: false, friendlyFire: true, whenPlayedEffect: EC.ShootingStar, picksFromDeck: true),
            new BattleCard(EC.ImposterId, "Imposter", 1, "When Played: Put a decoy on your field, disguised as a random legend you could have paid for. Your opponent sees a normal legend and the full cost being paid. It can't attack, its abilities are off, and any damage reveals and eliminates it", Element.Shadow, "Imposter", true, false, false, EC.Imposter, targetRequired: false),
            new BattleCard(537, "Snow Globe", 3, "When Played: Freeze an enemy legend", Element.Arctic, "SnowGlobe", oneTimeUse: true, stackable: false, friendlyFire: false, whenPlayedEffect: EC.SnowGlobe),
            new BattleCard(544, "Serene Night", 6, "When Played: Your legends are cured and heal to full health. Until your next turn, they can't lose health and are immune to enemy attacks, hexes and battle cards", Element.Nature, "SereneNight", true, false, true, EC.SereneNight, targetRequired: false),
            new BattleCard(545, "The Test Lab", 3, "Play this on one of your legends. It gets a random While In Play effect", Element.Cosmic, "TestLab", oneTimeUse: false, stackable: true, friendlyFire: true, whenPlayedEffect: EC.TestLab),
            new BattleCard(EC.WantedId, "Intergalactic Outlaw", 3, "Play this on one of your legends. While a Wanted legend is in play, your opponent can only attack Wanted legends", Element.Wild, "Wanted", false, true, true),
        };

        static readonly Dictionary<int, Card> ById = BuildIndex();

        static Dictionary<int, Card> BuildIndex()
        {
            var index = new Dictionary<int, Card>();
            foreach (Card card in Prototypes)
            {
                if (index.ContainsKey(card.Id))
                    throw new InvalidOperationException($"Duplicate card id {card.Id}");
                index.Add(card.Id, card);
            }
            return index;
        }

        /// <summary>Read-only prototypes, for browsing (deck builder). Do not mutate.</summary>
        public static IReadOnlyList<Card> All => Prototypes;

        public static bool Exists(int id) => ById.ContainsKey(id);

        public static Card Get(int id)
        {
            if (!ById.TryGetValue(id, out Card card))
                throw new KeyNotFoundException($"Card with ID {id} not found.");
            return card;
        }

        /// <summary>A fresh, playable copy of the card.</summary>
        public static Card Create(int id) => Get(id).Clone();

        /// <summary>Chest, Cosmic Chest, Wild Chest, Dragon's Chest, Sunken Chest and Forgeborne Chest.</summary>
        static readonly HashSet<int> ChestIds = new HashSet<int> { 506, 512, 513, 514, 515, 516 };

        public static bool IsChest(int id) => ChestIds.Contains(id);

        /// <param name="noChests">Leaves chests out of the pool, so a chest can never craft another chest.</param>
        public static Card CreateRandom(Random rng, Element? element = null, CardType? type = null, bool noChests = false, int minCost = 0)
        {
            List<Card> pool = Prototypes
                .Where(c => (element == null || c.Element == element) && (type == null || c.Type == type)
                            && !(noChests && IsChest(c.Id)) && c.Cost >= minCost)
                .ToList();
            if (pool.Count == 0)
                throw new InvalidOperationException($"No cards for element '{element?.ToString() ?? "Any"}' and type '{type?.ToString() ?? "Any"}'.");
            return pool[rng.Next(pool.Count)].Clone();
        }

        /// <summary>Picks a random weapon type (not Any), then a random weapon card of that type.</summary>
        public static Card CreateRandomWeapon(Random rng)
        {
            Weapon[] types = ((Weapon[])Enum.GetValues(typeof(Weapon))).Where(w => w != Weapon.Any).ToArray();
            return CreateRandomWeapon(rng, types[rng.Next(types.Length)]);
        }

        public static Card CreateRandomWeapon(Random rng, Weapon weapon)
        {
            List<WeaponCard> pool = Prototypes.OfType<WeaponCard>().Where(w => w.Weapon == weapon).ToList();
            if (pool.Count == 0)
                throw new InvalidOperationException($"No cards available for weapon type {weapon}.");
            return pool[rng.Next(pool.Count)].Clone();
        }

        public static Card CreateRandomLegend(Random rng, int maxCost)
        {
            List<LegendCard> pool = Prototypes.OfType<LegendCard>().Where(l => l.Cost <= maxCost).ToList();
            if (pool.Count == 0)
                throw new InvalidOperationException($"No legends that cost {maxCost} or less.");
            return pool[rng.Next(pool.Count)].Clone();
        }

        public static Card CreateRandomLegendWithWeapon(Random rng, Weapon weapon)
        {
            List<LegendCard> pool = Prototypes.OfType<LegendCard>().Where(l => l.HasWeapon(weapon)).ToList();
            if (pool.Count == 0)
                throw new InvalidOperationException($"No legends available with the weapon {weapon}.");
            return pool[rng.Next(pool.Count)].Clone();
        }
    }
}
