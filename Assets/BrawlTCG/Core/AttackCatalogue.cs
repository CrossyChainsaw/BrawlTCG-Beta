using System;
using System.Collections.Generic;

namespace BrawlTCG.Core
{
    public static class AttackCatalogue
    {
        /// <summary>Status attacks use this modifier so they never deal damage and never hit the player.</summary>
        const int Status = -1000;

        /// <summary>Deals the attack's damage to the target. Returns true when the target's armor blocked the hit.</summary>
        /// <param name="thrown">Weapon Throw: the weapons thrown, the only ones whose perks apply (null for other attacks).</param>
        public static bool DefaultAttack(LegendCard attacker, object target, Attack attack, bool burn = false,
            IReadOnlyList<WeaponCard> thrown = null)
        {
            int damage = Attack.CalculateDamage(attacker, attack);
            if (target is LegendCard legend)
            {
                bool wasFrozen = legend.IsFrozen;
                bool blocked = legend.TakeHit(damage); // armor can block it
                if (burn) legend.SetBurn(true);
                if (!blocked && damage > 0) ApplyWeaponPerks(attacker, attack, legend, wasFrozen, thrown);
                return blocked;
            }
            if (target is Player player)
                player.LoseHealth(damage);
            return false;
        }

        /// <summary>
        /// The 3-cost weapons on the attacker: a hit that lands (not blocked by armor, more than 0 damage) gets their perk,
        /// but only from weapons the attack uses (<see cref="Attack.UsesWeapon"/>): a Spark of Madness stuns with Rocket
        /// Lance attacks, not with a Scythe Slash.
        /// Burn: the target is set on fire (Fire legends can't burn, as always). Freeze: the target is frozen, only when the
        /// player chose to freeze (<see cref="Attack.FreezeChosen"/>, which burns 1 more weapon). Stun: the target is
        /// stunned (not when it is frozen: the freeze covers it).
        /// Either is credited to the weapon. A hit on a legend that was frozen only shatters it: no new freeze.
        /// </summary>
        static void ApplyWeaponPerks(LegendCard attacker, Attack attack, LegendCard target, bool wasFrozen,
            IReadOnlyList<WeaponCard> thrown = null)
        {
            if (attacker == null) return;
            // Weapon Throw: only the thrown weapon's perks, freeze included (throwing it is the cost, no switch needed).
            bool throwing = thrown != null;
            foreach (WeaponCard w in thrown ?? attacker.StackedWeapons)
            {
                if (attack != null && !attack.UsesWeapon(w.Weapon)) continue;
                if (w.HasPerk(WeaponPerk.Burn) && !target.IsBurned)
                {
                    EffectContext.Push(w.Name);
                    try { target.SetBurn(true); }
                    finally { EffectContext.Pop(); }
                }
                // Freeze weapons only freeze when the player chose to (and paid the extra burn): see Game.CanChooseFreeze.
                if (w.HasPerk(WeaponPerk.Freeze) && (throwing || (attack != null && attack.FreezeChosen)) && !wasFrozen && !target.IsFrozen)
                {
                    EffectContext.Push(w.Name);
                    try { target.Freeze(); }
                    finally { EffectContext.Pop(); }
                }
                if (w.HasPerk(WeaponPerk.Bleed) && !target.IsBleeding)
                {
                    EffectContext.Push(w.Name);
                    try { target.SetBleed(true); }
                    finally { EffectContext.Pop(); }
                }
                if (w.HasPerk(WeaponPerk.Stun) && !target.IsStunned && !target.IsFrozen)
                {
                    EffectContext.Push(w.Name);
                    try { target.Stun(); }
                    finally { EffectContext.Pop(); }
                }
            }
        }

        /// <summary>
        /// A hit that also freezes (Freeze, Snow Arrow). When armor blocks the hit, the freeze is blocked too. On a frozen
        /// legend the hit only shatters the ice (no extra damage): it doesn't freeze it again.
        /// </summary>
        static void HitAndFreeze(LegendCard attacker, object target, Attack attack)
        {
            bool wasFrozen = target is LegendCard l && l.IsFrozen;
            if (!DefaultAttack(attacker, target, attack) && !wasFrozen && target is LegendCard legend)
                legend.Freeze();
        }

        static void OneHitKO(object target)
        {
            if (target is LegendCard legend)
                legend.TakeHit(Math.Max(1, legend.CurrentHP)); // armor blocks a one-hit K.O. like any other hit
        }

        static void ModifyStat(object target, Stat stat, int amount)
        {
            if (target is LegendCard legend)
                legend.ModifyStat(stat, amount);
        }

        static void SelfDestruct(LegendCard attacker) => attacker.Eliminate();

        /// <summary>A plain hit: damage and the weapons' perks, nothing else. See <see cref="Attack.IsPlainHit"/>.</summary>
        internal static readonly AttackAction Default = (attacker, target, attack, game) => DefaultAttack(attacker, target, attack);

        // ───────────── Universal ─────────────
        /// <summary>
        /// Every legend can use this besides its own attacks (it is not in <see cref="LegendCard.Attacks"/>; see
        /// <see cref="LegendCard.AttackAt"/>): 1 damage, whatever the legend's ATK, and burns 1 weapon of any kind.
        /// </summary>
        public static readonly Attack WeaponThrow = new Attack("Weapon Throw", 0, Weapon.Any, 1,
            (a, t, atk, g) => DefaultAttack(a, t, atk, thrown: g?.ThrownWeapons ?? Array.Empty<WeaponCard>()),
            weaponOneBurnAmount: 1, fixedDamage: 1);

        // ───────────── Default weapon attacks ─────────────
        public static readonly Attack Spear_Stab = new Attack("Spear Stab", 0, Weapon.Spear, 1, Default);
        public static readonly Attack Spear_CosmicSlam = new Attack("Cosmic Slam", 3, Weapon.Spear, 2, Default);
        public static readonly Attack Cannon_Blast = new Attack("Cannon Blast", 0, Weapon.Cannon, 1, Default);
        public static readonly Attack Orb_Throw = new Attack("Orb Throw", 3, Weapon.Orb, 1, Default, weaponOneBurnAmount: 1);
        public static readonly Attack Orb_Swing = new Attack("Orb Swing", 0, Weapon.Orb, 1, Default);
        public static readonly Attack Greatsword_Swing = new Attack("Stab", 0, Weapon.Greatsword, 1, Default);
        public static readonly Attack Greatsword_String = new Attack("Stab, Slice, Swing", 6, Weapon.Greatsword, 3, Default);
        public static readonly Attack Scythe_Slash = new Attack("Scythe Slash", 0, Weapon.Scythe, 1, Default);
        public static readonly Attack Scythe_Gimp = new Attack("Scythe Gimp", 0, Weapon.Scythe, 3,
            (a, t, atk, g) => OneHitKO(t), weaponOneBurnAmount: 2, oneHitKO: true);
        public static readonly Attack Lance_Poke = new Attack("Lance Poke", 0, Weapon.RocketLance, 1, Default);
        public static readonly Attack Lance_Flamethrower = new Attack("Flamethrower", 3, Weapon.RocketLance, 2,
            (a, t, atk, g) => DefaultAttack(a, t, atk, burn: true), effectText: "SETS TARGET ON FIRE (-1 HEALTH EACH TURN)");
        public static readonly Attack Hammer_Swing = new Attack("Hammer Swing", 0, Weapon.Hammer, 1, Default);
        public static readonly Attack Hammer_Gimp = new Attack("Hammer Gimp", 0, Weapon.Hammer, 3,
            (a, t, atk, g) => OneHitKO(t), weaponOneBurnAmount: 2, oneHitKO: true);
        public static readonly Attack Axe_Swing = new Attack("Axe Swing", 0, Weapon.Axe, 1, Default);
        public static readonly Attack Gauntlets_Punch = new Attack("Punch", 0, Weapon.Gauntlets, 1, Default);
        public static readonly Attack Gauntlets_PowerPunch = new Attack("Power Punch", 3, Weapon.Gauntlets, 2, Default);
        public static readonly Attack Katar_Slash = new Attack("Slash", 0, Weapon.Katars, 1, Default);
        public static readonly Attack Sword_Slash = new Attack("Slash", 0, Weapon.Sword, 1, Default);
        public static readonly Attack Blaster_Shot = new Attack("Shot", 0, Weapon.Blasters, 1, Default);
        public static readonly Attack Blaster_DoubleShot = new Attack("Double Shot", 3, Weapon.Blasters, 2, Default);

        // ───────────── Stun ─────────────
        public static readonly Attack Any_BlowAKiss = new Attack("Blow a Kiss", Status, Weapon.Any, 1,
            (a, t, atk, g) => EffectCatalogue.StunLegendCard(t),
            kind: AttackKind.Hex);
        // Snowman Kor: any weapon (he can only hold Gauntlets or Hammers), and every freeze burns one of them.
        public static readonly Attack Kor_Freeze = new Attack("Freeze", 0, Weapon.Any, 1,
            (a, t, atk, g) => HitAndFreeze(a, t, atk), weaponOneBurnAmount: 1, effectText: "FREEZES TARGET").MarkFreezes();

        // ───────────── Insta effects ─────────────
        public static readonly Attack Any_BurnForThreeCard = new Attack("Draw Three Cards", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.DrawCards(g.ActivePlayer, 3), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Draw);
        public static readonly Attack Any_CraftFireCard = new Attack("Craft Fire Card", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.GenerateRandomCards(1, Element.Fire), instaEffect: true,
            kind: AttackKind.Craft);
        public static readonly Attack Any_CraftCosmicCard = new Attack("Craft Cosmic Card", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.GenerateRandomCards(1, Element.Cosmic), instaEffect: true,
            kind: AttackKind.Craft);
        // High Priestess: switches between Cosmic and Magic, so the other element's weapons give her their elemental bonus.
        // After a shift the attack turns into the one back (see LegendCard.ShiftElement).
        public static readonly Attack Priestess_ShiftToMagic = new Attack("Shift to Magic", Status, Weapon.Any, 1,
            (a, t, atk, g) => a.ShiftElement(Element.Magic), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Shift, effectText: "BECOMES MAGIC");
        public static readonly Attack Priestess_ShiftToCosmic = new Attack("Shift to Cosmic", Status, Weapon.Any, 1,
            (a, t, atk, g) => a.ShiftElement(Element.Cosmic), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Shift, effectText: "BECOMES COSMIC");
        // Spectral Guardian: needs 1 weapon of any kind and burns it.
        public static readonly Attack SpectralGuardian_ArmorUp = new Attack("Armor Up", Status, Weapon.Any, 1,
            (a, t, atk, g) => a.GainArmor(2), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Boost, effectText: "GAINS 2 ARMOR");
        // Star Speaker: like Craft Cosmic Card, but never the cheap ones.
        public static readonly Attack StarSpeaker_ReadTheStars = new Attack("Read the Stars", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.GenerateRandomCards(1, Element.Cosmic, minCost: 2), instaEffect: true,
            kind: AttackKind.Craft, effectText: "CRAFTS A COSMIC CARD THAT COSTS 2+");
        public static readonly Attack StarSpeaker_CraftShootingStar = new Attack("Craft Shooting Star", Status, Weapon.Scythe, 1,
            (a, t, atk, g) => g.GenerateCard(EffectCatalogue.ShootingStarCardId), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Craft);
        /// <summary>The shift attack a legend of <paramref name="element"/> has: the one to the other element.</summary>
        public static Attack ShiftAttackFor(Element element) => element == Element.Magic ? Priestess_ShiftToCosmic : Priestess_ShiftToMagic;
        public static readonly Attack Any_CraftBattleCard = new Attack("Craft Battle Card", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.GenerateRandomCards(1, type: CardType.Battle), instaEffect: true,
            kind: AttackKind.Craft);
        public static readonly Attack Any_GenerateAndPlayMatrix = new Attack("Set stage to Matrix", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.GenerateAndPlayStage(EffectCatalogue.MatrixId), instaEffect: true,
            kind: AttackKind.Set);

        // ───────────── Signature attacks ─────────────
        public static readonly Attack Arcadia_PinkRoses = new Attack("Pink Roses", 4, Weapon.Spear, 1, Default,
            weaponTwo: Weapon.Greatsword, weaponTwoAmount: 1);
        public static readonly Attack Artemis_IronLady_MeltDown = new Attack("Meltdown", 8, Weapon.Scythe, 1, Default,
            weaponOneBurnAmount: 1, weaponTwo: Weapon.RocketLance, weaponTwoAmount: 1, weaponTwoBurnAmount: 1);
        public static readonly Attack Enchantress_CursePower = new Attack("Curse Att by 3", Status, Weapon.Any, 1,
            (a, t, atk, g) => ModifyStat(t, Stat.Power, -3), weaponOneBurnAmount: 1,
            kind: AttackKind.Hex);
        public static readonly Attack Enchantress_CurseHealth = new Attack("Curse Health by 4", Status, Weapon.Any, 1,
            (a, t, atk, g) => ModifyStat(t, Stat.Health, -4), weaponOneBurnAmount: 1,
            kind: AttackKind.Hex);
        public static readonly Attack Enchantress_EnchantPower = new Attack("Enchant Att by 3", Status, Weapon.Any, 1,
            (a, t, atk, g) => ModifyStat(t, Stat.Power, 3), weaponOneBurnAmount: 1, friendlyFire: true,
            kind: AttackKind.Boost);
        public static readonly Attack Enchantress_EnchantHealth = new Attack("Enchant Health by 4", Status, Weapon.Any, 1,
            (a, t, atk, g) => ModifyStat(t, Stat.Health, 4), weaponOneBurnAmount: 1, friendlyFire: true,
            kind: AttackKind.Boost);
        public static readonly Attack DeathCap_Storm = new Attack("Storm", -4, Weapon.Orb, 2,
            (a, t, atk, g) =>
            {
                // Like the stun weapons: armor blocks the stun along with the hit.
                if (!DefaultAttack(a, t, atk)) EffectCatalogue.StunLegendCard(t);
            }, weaponOneBurnAmount: 1, multiHit: true, effectText: "STUNS TARGETS");
        public static readonly Attack Heatblast_Incinerate = new Attack("Incinerate", 2, Weapon.Blasters, 1,
            (a, t, atk, g) => DefaultAttack(a, t, atk, burn: true), weaponOneBurnAmount: 1,
            effectText: "SETS TARGET ON FIRE (-1 HEALTH EACH TURN)");
        public static readonly Attack LinFei_FireDance = new Attack("Fire Dance", -4, Weapon.Katars, 2,
            (a, t, atk, g) => DefaultAttack(a, t, atk, burn: true), weaponOneBurnAmount: 1, multiHit: true,
            effectText: "SETS TARGETS ON FIRE (-1 HEALTH EACH TURN)");
        public static readonly Attack AstroCommander_Silence = new Attack("Silence", Status, Weapon.Any, 3,
            (a, t, atk, g) => g.GenerateAndPlayStage(EffectCatalogue.SilentGalaxyId), weaponOneBurnAmount: 3, instaEffect: true,
            kind: AttackKind.Set);
        public static readonly Attack Stalker_Stab = new Attack("Stab", 0, Weapon.Katars, 1,
            (a, t, atk, g) =>
            {
                // Like the bleed weapons: armor blocks the bleed along with the hit.
                if (!DefaultAttack(a, t, atk) && t is LegendCard legend) legend.SetBleed(true);
            }, effectText: "MAKES TARGET BLEED");
        public static readonly Attack Stalker_Assassinate = new Attack("Assassinate", 0, Weapon.Katars, 2,
            (a, t, atk, g) => OneHitKO(t), weaponOneBurnAmount: 1, oneHitKO: true);
        // Thea. Lance Throw costs and adds the same as Icicle Throw; the retreat itself is in Game.PerformAttack.
        public static readonly Attack Thea_LanceThrow = new Attack("Lance Throw", 5, Weapon.RocketLance, 1, Default, weaponOneBurnAmount: 1);
        public static readonly Attack Thea_KickAndRetreat = new Attack("Kick and Retreat", 0, Weapon.BattleBoots, 1, Default,
            effectText: "RETURNS TO HAND, ATTACHED CARDS TO DECK").MarkRetreats();
        public static readonly Attack Thea_SuperSpeed = new Attack("Super Speed", 0, Weapon.BattleBoots, 0, Default);
        public static readonly Attack Thea_Silence = new Attack("Silence", Status, Weapon.Any, 2,
            (a, t, atk, g) => g.GenerateAndPlayStage(EffectCatalogue.SilentGalaxyId), weaponOneBurnAmount: 2, instaEffect: true,
            kind: AttackKind.Set);
        public static readonly Attack DarkMage_CraftScythe = new Attack("Craft Scythe", Status, Weapon.Orb, 1,
            (a, t, atk, g) => g.GenerateRandomWeaponCards(1, Weapon.Scythe), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Craft);
        /// <summary>Raymesis: knocks out the target legend and heals Raymesis to full HP.</summary>
        public static readonly Attack Raymesis_Devour = new Attack("Devour", 0, Weapon.Any, 3,
            (a, t, atk, g) =>
            {
                OneHitKO(t);
                a.GainHealth(Math.Max(0, a.BaseHealth - a.CurrentHP));
            }, weaponOneBurnAmount: 2, oneHitKO: true, effectText: "HEALS TO FULL HEALTH");
        public static readonly Attack MasterThief_GrabBomb = new Attack("Craft Bouncy Bomb", Status, Weapon.Gauntlets, 1,
            (a, t, atk, g) => g.GenerateCard(500), instaEffect: true,
            kind: AttackKind.Craft);
        public static readonly Attack PlagueKnight_GrabHealingPotion = new Attack("Craft Vial of Crows", Status, Weapon.Gauntlets, 1,
            (a, t, atk, g) => g.GenerateCard(501), instaEffect: true,
            kind: AttackKind.Craft);
        public static readonly Attack Yumiko_GrabOrbs = new Attack("Craft 3 Orbs", Status, Weapon.Any, 1,
            (a, t, atk, g) =>
            {
                g.GenerateCard(504);
                g.GenerateCard(504);
                g.GenerateCard(504);
            }, instaEffect: true,
            kind: AttackKind.Craft);
        public static readonly Attack WuShang_DownSig = new Attack("Gauntlet Dsig", 0, Weapon.Gauntlets, 2, Default,
            effectText: "ALSO HITS THE LEGENDS ON BOTH SIDES").MarkHitsNeighbour(bothSides: true);
        public static readonly Attack NinjaSpirit_PhantomSlash = new Attack("Phantom Slash", 0, Weapon.Sword, 0, Default);
        public static readonly Attack ForestSpirit_Explode = new Attack("Explode", 0, Weapon.Any, 0,
            (a, t, atk, g) =>
            {
                DefaultAttack(a, t, atk);
                SelfDestruct(a);
            }, effectText: "ELIMINATES ITSELF");
        /// <summary>Forest Spirit's heals: heal one of your legends by ATK (+ the attack's heal bonus), then the spirit is gone.</summary>
        static void HealAndSelfDestruct(LegendCard attacker, object target, Attack attack)
        {
            if (target is LegendCard legend) legend.GainHealth(attack.HealAmount(attacker));
            SelfDestruct(attacker);
        }
        public static readonly Attack ForestSpirit_Heal = new Attack("Heal", 0, Weapon.Any, 0,
            (a, t, atk, g) => HealAndSelfDestruct(a, t, atk), friendlyFire: true,
            kind: AttackKind.Boost, effectText: "ELIMINATES ITSELF", healBonus: 0);
        /// <summary>Forest Spirit's bow heal: heals one of your legends by ATK, and the spirit stays.</summary>
        public static readonly Attack ForestSpirit_HealingArrow = new Attack("Healing Arrow", 0, Weapon.Bow, 1,
            (a, t, atk, g) => { if (t is LegendCard legend) legend.GainHealth(atk.HealAmount(a)); },
            friendlyFire: true, kind: AttackKind.Boost, healBonus: 0);
        // Alpine Kaya: both count as her attack for the turn (insta = no target needed).
        public static readonly Attack Kaya_CraftSnowball = new Attack("Craft Snowball", Status, Weapon.Any, 1,
            (a, t, atk, g) => g.GenerateCard(502), instaEffect: true,
            kind: AttackKind.Craft);
        // ───────────── Owl Spirit / Snow Stalker ─────────────
        public static readonly Attack Owl_WingAttack = new Attack("Wing Attack", 0, Weapon.Any, 0, Default);
        public static readonly Attack Owl_IcicleThrow = new Attack("Icicle Throw", 5, Weapon.Katars, 1, Default, weaponOneBurnAmount: 1);
        public static readonly Attack Stalker_SnowArrow = new Attack("Snow Arrow", -2, Weapon.Bow, 3,
            (a, t, atk, g) => HitAndFreeze(a, t, atk), effectText: "FREEZES TARGET").MarkFreezes();
        public static readonly Attack Stalker_SummonOwlSpirit = new Attack("Summon Owl Spirit", Status, Weapon.Bow, 1,
            (a, t, atk, g) => g.GenerateAndPlayLegend(7003), instaEffect: true,
            precondition: (g, legend) => legend.Owner.PlayingField.Count >= Game.MaxLegendsOnField ? $"Already {Game.MaxLegendsOnField} legends" : null,
            kind: AttackKind.Summon);

        public static readonly Attack Kaya_BuildASnowman = new Attack("Build a Snowman", Status, Weapon.Any, 2,
            (a, t, atk, g) => g.GenerateAndPlayLegend(7000), instaEffect: true,
            precondition: (g, legend) => legend.Owner.PlayingField.Count >= Game.MaxLegendsOnField ? $"Already {Game.MaxLegendsOnField} legends" : null,
            kind: AttackKind.Summon);

        public static readonly Attack Jiro_SpawnAndPlayNinjaSpirit = new Attack("Summon Ninja Spirit", Status, Weapon.Sword, 1,
            (a, t, atk, g) => g.GenerateAndPlayLegend(5003), instaEffect: true,
            precondition: (g, legend) => legend.Owner.PlayingField.Count >= Game.MaxLegendsOnField ? $"Already {Game.MaxLegendsOnField} legends" : null,
            kind: AttackKind.Summon);
        public static readonly Attack Ada_SpawnAndPlayAtlantis = new Attack("Set stage to Atlantis", Status, Weapon.Blasters, 1,
            (a, t, atk, g) => g.GenerateAndPlayStage(EffectCatalogue.AtlantisId), instaEffect: true,
            weaponTwo: Weapon.Spear, weaponTwoAmount: 1,
            kind: AttackKind.Set);
        /// <summary>Bounty Hunter: a crafted Wanted card goes onto any legend without one, yours or your opponent's.</summary>
        public static readonly Attack BountyHunter_SetBounty = new Attack("Set Bounty", Status, Weapon.Any, 1,
            (a, t, atk, g) => { if (t is LegendCard legend) g.SetBounty(a.Owner, legend); },
            kind: AttackKind.Hex, effectText: "MAKES TARGET WANTED", anySide: true);
        public static readonly Attack Seven_CraftWeapons = new Attack("Craft 4 Random Weapons", Status, Weapon.Spear, 1,
            (a, t, atk, g) => g.GenerateRandomWeaponCards(4), weaponOneBurnAmount: 1, instaEffect: true,
            kind: AttackKind.Craft);
    }
}
