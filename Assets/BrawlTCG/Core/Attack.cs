using System;
using System.Linq;

namespace BrawlTCG.Core
{
    /// <param name="attacker">The attacking legend.</param>
    /// <param name="target">A Player, a LegendCard or null (insta effects).</param>
    public delegate void AttackAction(LegendCard attacker, object target, Attack attack, Game game);

    public sealed class Attack
    {
        readonly AttackAction _execute;

        public string Name { get; }
        public int AttackModifier { get; }
        public Weapon WeaponOne { get; }
        public int WeaponOneAmount { get; }
        public int WeaponOneBurnAmount { get; }
        public Weapon? WeaponTwo { get; }

        /// <summary>
        /// Whether a weapon of this kind takes part in the attack, so its perk (burn, freeze, bleed, stun) applies:
        /// the attack names it (Scythe Slash uses scythes, Phantom Slash swords even at 0x), or it takes weapons of
        /// any kind (Weapon Throw, Freeze). An attack that needs no weapon at all (Wing Attack, 0x Any) uses none.
        /// </summary>
        public bool UsesWeapon(Weapon weapon) =>
            WeaponOne == weapon || WeaponTwo == weapon
            || (WeaponOne == Weapon.Any && WeaponOneAmount > 0)
            || (WeaponTwo == Weapon.Any && WeaponTwoAmount > 0);
        public int WeaponTwoAmount { get; }
        public int WeaponTwoBurnAmount { get; }
        public bool FriendlyFire { get; }
        /// <summary>Hits every opposing legend.</summary>
        public bool MultiHit { get; }
        /// <summary>Resolves immediately without a target.</summary>
        public bool InstaEffect { get; }
        /// <summary>Targets one legend on either side, yours or your opponent's (Set Bounty). See <see cref="AttackMode.AnyLegend"/>.</summary>
        public bool AnySide { get; }

        /// <summary>What kind of attack this is; Silent Galaxy only blocks <see cref="AttackKind.Strike"/>.</summary>
        public AttackKind Kind { get; }
        /// <summary>Knocks out the target legend outright. Can never hit a player.</summary>
        public bool OneHitKO { get; }
        /// <summary>Optional extra requirement. Returns an error message when the attack cannot be used.</summary>
        public Func<Game, LegendCard, string> Precondition { get; }
        /// <summary>Short text for what the attack does on top of its damage ("SETS TARGET ON FIRE"), shown with its tags.</summary>
        public string EffectText { get; }
        /// <summary>Damage that ignores the legend's ATK and gets no elemental bonus (Weapon Throw). Null for normal attacks.</summary>
        public int? FixedDamage { get; }
        /// <summary>Healing attacks: they heal the target by the legend's ATK plus this. Null for attacks that don't heal.</summary>
        public int? HealBonus { get; }
        /// <summary>How much this attack heals when <paramref name="attacker"/> uses it (0 if it doesn't heal).</summary>
        public int HealAmount(LegendCard attacker) => HealBonus == null ? 0 : Math.Max(0, attacker.Power + HealBonus.Value);

        public Attack(string name, int attackModifier, Weapon weaponOne, int weaponOneAmount, AttackAction execute,
            int weaponOneBurnAmount = 0, Weapon? weaponTwo = null, int weaponTwoAmount = 0, int weaponTwoBurnAmount = 0,
            bool friendlyFire = false, bool multiHit = false, bool instaEffect = false, bool oneHitKO = false,
            Func<Game, LegendCard, string> precondition = null, AttackKind kind = AttackKind.Strike, string effectText = null,
            int? fixedDamage = null, int? healBonus = null, bool anySide = false)
        {
            AnySide = anySide;
            Name = name;
            AttackModifier = attackModifier;
            WeaponOne = weaponOne;
            WeaponOneAmount = weaponOneAmount;
            _execute = execute;
            WeaponOneBurnAmount = weaponOneBurnAmount;
            WeaponTwo = weaponTwo;
            WeaponTwoAmount = weaponTwo == null ? 0 : weaponTwoAmount;
            WeaponTwoBurnAmount = weaponTwoBurnAmount;
            FriendlyFire = friendlyFire;
            MultiHit = multiHit;
            InstaEffect = instaEffect;
            OneHitKO = oneHitKO;
            Precondition = precondition;
            Kind = kind;
            EffectText = effectText;
            FixedDamage = fixedDamage;
            HealBonus = healBonus;
        }

        /// <summary>The attack freezes on its own (Freeze, Snow Arrow): a freeze weapon offers nothing more.</summary>
        public bool Freezes { get; private set; }
        /// <summary>
        /// The player chose to freeze with a freeze weapon (see <see cref="Game.CanChooseFreeze"/>): this copy of the
        /// attack burns 1 more weapon and its hits freeze. Without the choice, freeze weapons don't freeze.
        /// </summary>
        public bool FreezeChosen { get; private set; }

        /// <summary>Marks a printed attack that freezes by itself.</summary>
        internal Attack MarkFreezes()
        {
            Freezes = true;
            return this;
        }

        /// <summary>After the attack its legend goes back to its owner's hand (Kick and Retreat). See <see cref="Game.RetreatLegend"/>.</summary>
        public bool Retreats { get; private set; }

        /// <summary>
        /// Splash: the enemy legend next to the target is hit too, or both of them with
        /// <see cref="HitsBothNeighbours"/> (Gauntlet Dsig). See <see cref="Game.NeighboursOf"/>. The target follows
        /// the usual rules (Wanted, immune); a neighbour is only skipped when immune.
        /// </summary>
        public bool HitsNeighbour { get; private set; }
        /// <summary>With <see cref="HitsNeighbour"/>: the legends on both sides of the target are hit, not just one.</summary>
        public bool HitsBothNeighbours { get; private set; }

        /// <summary>Marks a printed attack that also hits the target's neighbour, or both neighbours.</summary>
        internal Attack MarkHitsNeighbour(bool bothSides = false)
        {
            HitsNeighbour = true;
            HitsBothNeighbours = bothSides;
            return this;
        }

        /// <summary>
        /// The attack only hits (<see cref="AttackCatalogue.Default"/>): at 0 damage it does nothing at all, as weapon
        /// perks need a hit that deals damage. Attacks that also burn, freeze, stun, heal... are not plain hits.
        /// </summary>
        public bool IsPlainHit => _execute == AttackCatalogue.Default;

        /// <summary>Marks a printed attack that its legend retreats after.</summary>
        internal Attack MarkRetreats()
        {
            Retreats = true;
            return this;
        }

        /// <summary>
        /// This attack with the freeze chosen: 1 more weapon burned, from the requirement <paramref name="slotTwo"/> names
        /// (the one the freeze weapon fits).
        /// </summary>
        internal Attack WithFreeze(bool slotTwo)
        {
            var copy = new Attack(Name, AttackModifier, WeaponOne, WeaponOneAmount, _execute,
                WeaponOneBurnAmount + (slotTwo ? 0 : 1), WeaponTwo, WeaponTwoAmount, WeaponTwoBurnAmount + (slotTwo ? 1 : 0),
                FriendlyFire, MultiHit, InstaEffect, OneHitKO, Precondition, Kind, EffectText, FixedDamage, HealBonus, AnySide);
            copy.Freezes = Freezes;
            copy.Retreats = Retreats;
            copy.HitsNeighbour = HitsNeighbour;
            copy.HitsBothNeighbours = HitsBothNeighbours;
            copy.FreezeChosen = true;
            return copy;
        }

        public void Execute(LegendCard attacker, object target, Game game)
        {
            if (_execute == null) return;
            EffectContext.Push($"{attacker?.Name} · {Name}");
            try { _execute(attacker, target, this, game); }
            finally { EffectContext.Pop(); }
        }

        /// <summary>Number of stacked weapons that count for the given requirement ("Any" counts every weapon).</summary>
        public static int CountWeapons(LegendCard legend, Weapon weapon)
        {
            return weapon == Weapon.Any
                ? legend.StackedWeapons.Count()
                : legend.StackedWeapons.Count(w => w.Weapon == weapon);
        }

        public bool MeetsWeaponRequirements(LegendCard legend)
        {
            if (CountWeapons(legend, WeaponOne) < WeaponOneAmount) return false;
            if (WeaponTwo != null && CountWeapons(legend, WeaponTwo.Value) < WeaponTwoAmount) return false;
            return true;
        }

        /// <summary>Power + modifier, never below zero.</summary>
        public static int CalculateBaseDamage(LegendCard attacker, Attack attack)
        {
            if (attack.FixedDamage != null) return Math.Max(0, attack.FixedDamage.Value);
            long damage = (long)attacker.Power + attack.AttackModifier;
            return (int)Math.Max(0, Math.Min(int.MaxValue, damage));
        }

        /// <summary>
        /// Elemental bonus: for each weapon requirement, every weapon of that type in the legend's own element adds its
        /// <see cref="WeaponCard.ElementalBonus"/> (1, or 2 for the special 2-cost weapons). Only as many weapons as the
        /// requirement asks for count, the strongest first (Storm with 2 Nature Orbs and 1 Magic Orb gets +2). An attack that deals no damage of its own
        /// (0 ATK, e.g. after The Finger) gets no bonus either.
        /// </summary>
        public static int CalculateElementalBonus(LegendCard attacker, Attack attack)
        {
            if (attack.FixedDamage != null || CalculateBaseDamage(attacker, attack) <= 0) return 0;
            int bonus = 0;
            bonus += BonusFor(attacker, attack.WeaponOne, attack.WeaponOneAmount);
            if (attack.WeaponTwo != null)
                bonus += BonusFor(attacker, attack.WeaponTwo.Value, attack.WeaponTwoAmount);
            return bonus;

            static int BonusFor(LegendCard legend, Weapon weapon, int required)
            {
                if (required <= 0) return 0;
                return legend.StackedWeapons
                    .Where(w => w.Weapon == weapon && w.Element == legend.Element)
                    .Select(w => w.ElementalBonus)
                    .OrderByDescending(b => b)
                    .Take(required)
                    .Sum();
            }
        }

        public static int CalculateDamage(LegendCard attacker, Attack attack)
        {
            long total = (long)CalculateBaseDamage(attacker, attack) + CalculateElementalBonus(attacker, attack);
            return (int)Math.Min(int.MaxValue, total);
        }

        /// <summary>Whether this attack is allowed to hit the opposing player directly.</summary>
        public bool CanHitPlayer(LegendCard attacker) => !OneHitKO && CalculateDamage(attacker, this) > 0;

        /// <summary>"1x Spear (burn 1) + 1x Greatsword - Hits All"</summary>
        public string WeaponDescription
        {
            get
            {
                string s = $"{WeaponOneAmount}x {WeaponOne}{BurnText(WeaponOneBurnAmount)}";
                if (WeaponTwo != null)
                    s += $" + {WeaponTwoAmount}x {WeaponTwo}{BurnText(WeaponTwoBurnAmount)}";
                if (MultiHit) s += " - Hits All";
                if (HitsNeighbour) s += HitsBothNeighbours ? " - Hits Neighbours" : " - Hits Neighbour";
                return s;
            }
        }

        static string BurnText(int n) => n > 0 ? $" (burns {n})" : "";
    }
}
