namespace BrawlTCG.Core
{
    public enum Element
    {
        Fire,
        Magic,
        Nature,
        Cosmic,
        Arctic,
        Wild,
        Shadow,
    }

    /// <summary>
    /// What a special weapon (3 cost and up) adds to every attack of the legend holding it. Flags: a weapon can have
    /// several (Permafrost: Stun | Bleed). <see cref="None"/> for normal weapons.
    /// </summary>
    [System.Flags]
    public enum WeaponPerk
    {
        None = 0,
        /// <summary>Every hit sets the target legend on fire.</summary>
        Burn = 1,
        /// <summary>Every hit freezes the target legend.</summary>
        Freeze = 2,
        /// <summary>Every hit makes the target legend bleed.</summary>
        Bleed = 4,
        /// <summary>Every hit stuns the target legend (it can't attack on its next turn).</summary>
        Stun = 8,
    }

    public enum Weapon
    {
        Any,
        Blasters,
        RocketLance,
        Spear,
        Katars,
        Axe,
        Bow,
        Gauntlets,
        Scythe,
        Sword,
        Cannon,
        Orb,
        Greatsword,
        BattleBoots,
        Hammer,
    }

    /// <summary>What an attack does. Only Strikes deal damage.</summary>
    public enum AttackKind
    {
        /// <summary>Deals damage (the default for every attack with a damage modifier).</summary>
        Strike,
        /// <summary>Puts new cards into your hand.</summary>
        Craft,
        /// <summary>Draws cards from your deck.</summary>
        Draw,
        /// <summary>Puts a stage into play.</summary>
        Set,
        /// <summary>Puts a legend onto your field.</summary>
        Summon,
        /// <summary>Helps one of your own legends (buffs, healing).</summary>
        Boost,
        /// <summary>Targets an enemy legend without dealing damage (curses, stuns).</summary>
        Hex,
        /// <summary>Changes the legend's own element (High Priestess).</summary>
        Shift,
    }

    public enum Stat
    {
        Health,
        Power,
    }

    public enum CardType
    {
        Essence,
        Stage,
        Legend,
        Weapon,
        Battle,
    }

    /// <summary>How an attack picks its target(s), derived from the attack and the board.</summary>
    public enum AttackMode
    {
        /// <summary>No valid way to use the attack right now.</summary>
        None,
        /// <summary>Resolves immediately without a target (crafting, drawing, spawning).</summary>
        Insta,
        /// <summary>Hits the opposing player directly (their field is empty).</summary>
        Player,
        /// <summary>Requires one of your own legends as target (stunned ones too).</summary>
        OwnLegend,
        /// <summary>Requires one opposing legend as target (stunned ones too).</summary>
        EnemyLegend,
        /// <summary>
        /// Requires one legend on either side (Set Bounty). <see cref="GameCommand.TargetIndex"/> is the enemy field index,
        /// or <see cref="Game.MaxLegendsOnField"/> + the index for one of your own legends (see <see cref="Game.AnyLegendTarget"/>).
        /// </summary>
        AnyLegend,
        /// <summary>Hits every opposing legend.</summary>
        AllEnemies,
    }
}
