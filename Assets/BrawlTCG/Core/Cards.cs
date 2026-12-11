using System;
using System.Collections.Generic;
using System.Linq;

namespace BrawlTCG.Core
{
    public abstract class Card
    {
        public int Id { get; }
        public string Name { get; }
        public int Cost { get; }
        /// <summary>The card's current element. Only a legend's can change, and only during a match (High Priestess's shifts).</summary>
        public Element Element { get; protected set; }
        /// <summary>The element printed on the card.</summary>
        public Element PrintedElement { get; }
        /// <summary>Art key (file name without extension under Resources/BrawlTCG/Art).</summary>
        public string Art { get; }

        public Player Owner { get; internal set; }
        public bool IsDiscarded { get; internal set; }

        /// <summary>
        /// Null for cards that came from a deck. For cards made during the match, what made them: a card
        /// ("Dark Duo", "The Workshop") or an attack ("Yumiko · Craft 3 Orbs"). Display only.
        /// </summary>
        public string CraftedBy { get; internal set; }

        /// <summary>Null unless the card came back from the discard pile; then what brought it back ("Afterlife"). Display only.</summary>
        public string RevivedBy { get; internal set; }

        public Effect StartTurnEffect { get; }
        public Effect WhenPlayedEffect { get; }
        public Effect WhenDiscardedEffect { get; }
        public Effect WhileInPlayEffect { get; }

        public abstract CardType Type { get; }

        /// <summary>Short text shown in lists (deck builder) and on the zoomed card.</summary>
        public abstract string Description { get; }

        protected Card(int id, string name, int cost, Element element, string art,
            Effect startTurnEffect = null, Effect whenPlayedEffect = null,
            Effect whenDiscardedEffect = null, Effect whileInPlayEffect = null)
        {
            Id = id;
            Name = name;
            Cost = cost;
            Element = element;
            PrintedElement = element;
            Art = art;
            StartTurnEffect = startTurnEffect;
            WhenPlayedEffect = whenPlayedEffect;
            WhenDiscardedEffect = whenDiscardedEffect;
            WhileInPlayEffect = whileInPlayEffect;
        }

        /// <summary>A fresh copy in its pristine state (no owner, not discarded, base stats).</summary>
        public Card Clone()
        {
            Card copy = (Card)MemberwiseClone();
            copy.Owner = null;
            copy.IsDiscarded = false;
            copy.CraftedBy = null;
            copy.RevivedBy = null;
            copy.ResetRuntimeState();
            return copy;
        }

        protected virtual void ResetRuntimeState() { }

        /// <summary>For <see cref="Game.CloneForSearch"/>: an exact copy, runtime state included. The caller re-points
        /// <see cref="Owner"/> and a legend's stacked cards at the copied match.</summary>
        internal Card CopyForSearch()
        {
            Card copy = (Card)MemberwiseClone();
            copy.CopyMutableState();
            return copy;
        }

        /// <summary>For <see cref="Game.FastClone"/>: a copy that shares nothing a move can change. A legend's stacked
        /// cards and stalked list start empty: the caller fills them.</summary>
        internal Card CopyForTake(Player owner, Player cardOwner = null)
        {
            Card copy = (Card)MemberwiseClone();
            copy.Owner = cardOwner ?? owner;
            if (copy is LegendCard legend) legend.StartFresh();
            return copy;
        }

        protected virtual void CopyMutableState() { }

        /// <summary>
        /// Back to its printed state for a return from the discard pile (Afterlife): base stats, nothing stacked, no
        /// statuses. Unlike <see cref="Clone"/>, it stays the same card and keeps its owner and crafted mark.
        /// </summary>
        internal void ResetForReturn()
        {
            IsDiscarded = false;
            ResetRuntimeState();
        }

        public string EffectDescription => GenerateEffectDescription(this);

        public static string GenerateEffectDescription(Card c)
        {
            string description = "";
            if (c.StartTurnEffect != null)
                description += $"Start Turn: {c.StartTurnEffect.Description}\n";
            if (c.WhenPlayedEffect != null)
                description += $"When Played: {c.WhenPlayedEffect.Description}\n";
            if (c.WhenDiscardedEffect != null)
                description += $"{(c is LegendCard ? "When Eliminated" : "When Discarded")}: {c.WhenDiscardedEffect.Description}\n";
            if (c.WhileInPlayEffect != null)
                description += $"While In Play: {c.WhileInPlayEffect.Description}\n";
            if (c is LegendCard legend)
                foreach (Effect granted in legend.GrantedEffects)
                    description += $"While In Play: {granted.Description}\n";
            return description;
        }

        public override string ToString() => $"{Name}#{Id}";
    }

    public sealed class EssenceCard : Card
    {
        public override CardType Type => CardType.Essence;
        public override string Description => EffectDescription;

        public EssenceCard(int id, string name, int cost, Element element, string art, Effect startTurnEffect)
            : base(id, name, cost, element, art, startTurnEffect: startTurnEffect) { }
    }

    public sealed class StageCard : Card
    {
        public override CardType Type => CardType.Stage;
        public override string Description => EffectDescription;

        public StageCard(int id, string name, int cost, Element element, string art,
            Effect startTurnEffect = null, Effect whenPlayedEffect = null,
            Effect whenDiscardedEffect = null, Effect whileInPlayEffect = null)
            : base(id, name, cost, element, art, startTurnEffect, whenPlayedEffect, whenDiscardedEffect, whileInPlayEffect) { }
    }

    public sealed class WeaponCard : Card
    {
        public Weapon Weapon { get; }
        /// <summary>Extra damage this weapon adds when it matches its legend's element: 2 for the special 2- and 3-cost weapons, else 1.</summary>
        public int ElementalBonus { get; }
        /// <summary>The 3-cost weapons: an effect the holder's attacks that use this weapon get (sets the target on fire...).</summary>
        public WeaponPerk Perk { get; }
        public override CardType Type => CardType.Weapon;
        public override string Description => Perk != WeaponPerk.None
            ? $"Play this on {GetArticle(Weapon.ToString())} {Weapon} legend. {PerkText(Perk, Weapon)}"
              + (ElementalBonus > 1 ? $". +{ElementalBonus} elemental bonus" : "")
            : $"Play this on {GetArticle(Weapon.ToString())} {Weapon} legend to unlock attacks"
              + (ElementalBonus > 1 ? $". Gives +{ElementalBonus} elemental bonus" : "");

        public bool HasPerk(WeaponPerk perk) => (Perk & perk) != 0;

        /// <summary>What the perks do, as card text: "Its Hammer attacks stun the target and make it bleed".</summary>
        public static string PerkText(WeaponPerk perk, Weapon weapon)
        {
            var parts = new List<string>();
            if ((perk & WeaponPerk.Burn) != 0) parts.Add("set the target on fire");
            if ((perk & WeaponPerk.Bleed) != 0) parts.Add(parts.Count > 0 ? "make it bleed" : "make the target bleed");
            if ((perk & WeaponPerk.Stun) != 0) parts.Add(parts.Count > 0 ? "stun it" : "stun the target");
            // Freeze is a choice, not automatic: the attack burns 1 more weapon to freeze (Game.FreezeVariant).
            string freeze = (perk & WeaponPerk.Freeze) != 0
                ? (parts.Count > 0 ? ", and can freeze it" : "can freeze the target") + " by burning 1 more weapon, or by throwing this one"
                : "";
            if (parts.Count == 0 && freeze == "") return "";
            string list = parts.Count == 0 ? "" : parts.Count == 1 ? parts[0] : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
            return $"Its {(weapon == Weapon.RocketLance ? "Rocket Lance" : weapon.ToString())} attacks " + list + freeze;
        }

        /// <param name="elementalBonus">Overrides the bonus that comes with the cost (1, or 2 from 2 cost up).</param>
        public WeaponCard(int id, string name, int cost, Element element, string art, Weapon weapon,
            WeaponPerk perk = WeaponPerk.None, int? elementalBonus = null)
            : base(id, name, cost, element, art)
        {
            Weapon = weapon;
            ElementalBonus = elementalBonus ?? (cost >= 2 ? 2 : 1);
            Perk = perk;
        }

        public static string GetArticle(string word)
        {
            word = word.Trim().ToLowerInvariant();
            return word.Length > 0 && "aeiou".IndexOf(word[0]) >= 0 ? "an" : "a";
        }
    }

    public sealed class BattleCard : Card
    {
        readonly string _description;

        public bool OneTimeUse { get; }
        public bool Stackable { get; }
        public bool FriendlyFire { get; }
        public bool TargetRequired { get; }
        public int Damage { get; }
        public int PowerModifier { get; }
        public int HealthModifier { get; }
        public Element[] TargetElements { get; }
        public bool MultiTarget { get; }
        /// <summary>
        /// Played by picking a legend from your own discard pile (Afterlife): the command's target index is the
        /// discard-pile index, and the effect gets that legend. Implies no target on the field.
        /// </summary>
        public bool PicksFromDiscard { get; }
        /// <summary>
        /// Played by picking a legend from your own deck (Shooting Star): the command's target index is the card's id
        /// (not its place: copies of the match for the bot have their decks shuffled), and the effect gets that legend. Implies no target on the field.
        /// </summary>
        public bool PicksFromDeck { get; }
        /// <summary>Picks a legend from a pile (discard or deck) instead of targeting the field.</summary>
        public bool PicksFromPile => PicksFromDiscard || PicksFromDeck;

        public override CardType Type => CardType.Battle;
        public override string Description => _description;

        public BattleCard(int id, string name, int cost, string description, Element element, string art,
            bool oneTimeUse, bool stackable, bool friendlyFire, Effect whenPlayedEffect = null,
            int damage = 0, int powerModifier = 0, int healthModifier = 0,
            Element[] targetElements = null, bool multiTarget = false, bool targetRequired = true, bool picksFromDiscard = false,
            bool picksFromDeck = false)
            : base(id, name, cost, element, art, whenPlayedEffect: whenPlayedEffect)
        {
            if (oneTimeUse == stackable)
                throw new ArgumentException($"Battle card {name} must be either one-time-use or stackable.");
            _description = description;
            OneTimeUse = oneTimeUse;
            Stackable = stackable;
            FriendlyFire = friendlyFire;
            Damage = damage;
            PowerModifier = powerModifier;
            HealthModifier = healthModifier;
            TargetElements = targetElements ?? Array.Empty<Element>();
            MultiTarget = multiTarget;
            TargetRequired = targetRequired && !picksFromDiscard && !picksFromDeck;
            PicksFromDiscard = picksFromDiscard;
            PicksFromDeck = picksFromDeck;
        }

        /// <summary>The Test Lab: the while-in-play effect this card gives the legend it is on (rolled when played). Null for other cards.</summary>
        public Effect GrantedEffect { get; internal set; }

        protected override void ResetRuntimeState() => GrantedEffect = null;
    }

    public sealed class LegendCard : Card
    {
        public const int BurnDamage = 1;
        /// <summary>HP a bleeding legend loses every time it uses an attack.</summary>
        public const int BleedDamage = 2;


        readonly int _baseHealth;
        readonly int _basePower;
        readonly int _baseArmor;
        readonly Attack[] _printedAttacks;
        Attack[] _attacks; // the printed attacks, unless a shift swapped one (never mutated: clones share it)

        /// <summary>The power printed on the card (before buffs / debuffs).</summary>
        public int PrintedPower => _basePower;
        /// <summary>The health printed on the card (before buffs / debuffs).</summary>
        public int PrintedHealth => _baseHealth;
        /// <summary>The armor printed on the card.</summary>
        public int PrintedArmor => _baseArmor;

        /// <summary>
        /// Armor: each point blocks one whole hit from an attack or a damage battle card (Snowball, Bouncy Bomb, Orb),
        /// however much damage it deals (a one-hit K.O. too).
        /// A blocked hit uses up 1 armor and deals no damage, and a stun that comes with the hit is blocked too.
        /// With no armor left, hits damage the legend normally. Other damage (burn, stages, eliminations) ignores armor.
        /// </summary>
        public int Armor { get; internal set; }

        public int BaseHealth { get; internal set; }
        public int CurrentHP { get; internal set; }
        public int Power { get; internal set; }
        public Weapon PrimaryWeapon { get; }
        /// <summary>Null for a single-weapon legend.</summary>
        public Weapon? SecondaryWeapon { get; }
        public bool IsSingleWeapon => SecondaryWeapon == null;
        public List<Card> StackedCards { get; private set; } = new List<Card>();
        /// <summary>The attacks printed on the card (Weapon Throw is not one of them).</summary>
        public IReadOnlyList<Attack> Attacks => _attacks;
        /// <summary>Every attack this legend can use: its printed ones, then Weapon Throw (at <see cref="WeaponThrowIndex"/>).</summary>
        public int AttackCount => _attacks.Length + 1;
        public int WeaponThrowIndex => _attacks.Length;
        /// <summary>Attack <paramref name="index"/> of <see cref="AttackCount"/>: a printed attack, or Weapon Throw.</summary>
        public Attack AttackAt(int index) => index == _attacks.Length ? AttackCatalogue.WeaponThrow : _attacks[index];

        /// <summary>Stunned legends cannot attack and their abilities are off. They can still be attacked and have cards played on them.</summary>
        /// <summary>Stunned: can't use attacks this turn. Its abilities still work and cards can still be played on it.</summary>
        public bool IsStunned { get; internal set; }
        /// <summary>
        /// Frozen: can't use attacks, its abilities are off and its owner can't play cards on it. It lasts until the
        /// next hit that lands (an attack or a damage card), which shatters the ice. Losing health (stages, burn,
        /// bleed) is not a hit and leaves it frozen. Freezing replaces a stun; a frozen legend can't
        /// be stunned on top.
        /// </summary>
        public bool IsFrozen { get; internal set; }
        public string FrozenBy { get; private set; }
        /// <summary>
        /// Serene Night, until its owner's next turn: it can't lose health, be stunned, frozen, burned or made to bleed, and
        /// the opponent can't target it with attacks (hexes too) or battle cards. Stat changes from stages still apply,
        /// because they are undone when the stage leaves, and it can still eliminate itself.
        /// </summary>
        public bool IsProtected { get; internal set; }
        public bool IsBurned { get; internal set; }
        /// <summary>Bleeding: loses <see cref="BleedDamage"/> HP every time it uses an attack, until cured.</summary>
        public bool IsBleeding { get; internal set; }
        public bool CanAttack { get; internal set; } = true;
        /// <summary>No attacks left this turn (a legend gets <see cref="AttacksPerTurn"/>).</summary>
        public bool AttackedThisTurn { get; internal set; }
        /// <summary>Attacks used this turn.</summary>
        public int AttacksThisTurn { get; internal set; }
        /// <summary>1, plus 1 for Fired-Up Lin Fei's ability and 1 for every Psycho Power on the legend.</summary>
        public int AttacksPerTurn => 1 + (HasAbility(EffectCatalogue.LinFei_WhileInPlay) ? 1 : 0) + StackedCards.Count(c => c.Id == EffectCatalogue.PsychoPowerId);

        /// <summary>Played by choosing a card from your own deck (Headmaster): see <see cref="GameCommand.PlayLegend"/>.</summary>
        public bool PicksFromDeck => Id == EffectCatalogue.HeadmasterId;

        /// <summary>While-in-play effects from cards on the legend (The Test Lab), on top of its printed one.</summary>
        public IEnumerable<Effect> GrantedEffects =>
            StackedCards.OfType<BattleCard>().Where(b => b.GrantedEffect != null).Select(b => b.GrantedEffect);

        /// <summary>Whether the legend has this while-in-play effect, printed or granted.</summary>
        public bool HasAbility(Effect effect) => WhileInPlayEffect == effect || GrantedEffects.Contains(effect);

        internal void UseAttack()
        {
            AttacksThisTurn++;
            AttackedThisTurn = AttacksThisTurn >= AttacksPerTurn;
        }

        /// <summary>Gives back one used attack (Adrenaline).</summary>
        internal void RefundAttack()
        {
            AttacksThisTurn = Math.Max(0, Math.Min(AttacksThisTurn, AttacksPerTurn) - 1);
            AttackedThisTurn = AttacksThisTurn >= AttacksPerTurn;
        }

        internal void ResetAttacks()
        {
            AttacksThisTurn = 0;
            AttackedThisTurn = false;
        }
        public bool OnPlayingField { get; internal set; }
        /// <summary>
        /// The tile it stands on, 0 (left) to <see cref="Game.MaxLegendsOnField"/> - 1; -1 when not on the field.
        /// Legends keep their tile until they leave: the others don't slide over. <see cref="Player.PlayingField"/> is
        /// kept sorted by tile, so field indices still go left to right. See <see cref="Game.PutOnField"/>.
        /// </summary>
        public int Slot { get; internal set; } = -1;
        /// <summary>Stalker: the legends it attacked (the cards themselves, not copies) and on which turn, this turn and last turn only.</summary>
        internal List<(LegendCard target, int turn)> Stalked { get; set; } = new List<(LegendCard target, int turn)>();
        /// <summary>Western Air Temple swapped this legend's HP and attack; it swaps back when the stage leaves.</summary>
        public bool SwappedByTemple { get; internal set; }

        /// <summary>
        /// Imposter (#48): set on a decoy legend, the Imposter battle card that made it. The decoy is a copy of a random
        /// legend and looks exactly like it, but it can't attack, its abilities are off, and any damage or HP loss
        /// eliminates it; then this card goes to the discard pile in its place. Null for real legends.
        /// </summary>
        public BattleCard ImposterSource { get; internal set; }
        public bool IsImposter => ImposterSource != null;

        /// <summary>Mako's Reef: the max HP this legend had when the reef set its max HP to 1, given back when the reef leaves.
        /// Null when the reef is not holding it. While held, max-HP gains and losses go to this value as well.</summary>
        public int? ReefSavedMaxHP { get; private set; }
        public bool HeldByReef => ReefSavedMaxHP != null;
        int _reefEnteredMaxHP; // max HP when the reef took hold, so the reef's own modifier entry cancels out when it leaves

        /// <summary>A net stat change from one source (a card, or "Legend · Attack"), for showing what affects this legend.</summary>
        public sealed class StatModifier
        {
            public string Source { get; internal set; }
            public int Power { get; internal set; }
            public int Health { get; internal set; }
        }

        List<StatModifier> _modifiers = new List<StatModifier>(); // replaced (not cleared) on reset: clones must not share it
        /// <summary>Net ATK / max-HP changes per source, oldest first. Changes that cancel out are dropped.</summary>
        public IReadOnlyList<StatModifier> Modifiers => _modifiers;
        /// <summary>What stunned / burned this legend most recently (only meaningful while it is stunned / burned).</summary>
        public string StunnedBy { get; private set; }
        public string BurnedBy { get; private set; }
        public string BleedingBy { get; private set; }

        public override CardType Type => CardType.Legend;
        public override string Description => $"{_baseHealth}hp  {_basePower}att  " + (_baseArmor > 0 ? $"{_baseArmor}armor  " : "") + WeaponText();

        public LegendCard(int id, string name, int cost, Element element, string art,
            int power, int health, Weapon primaryWeapon, Weapon? secondaryWeapon,
            Attack[] attacks = null,
            Effect startTurnEffect = null, Effect whenPlayedEffect = null,
            Effect whenDiscardedEffect = null, Effect whileInPlayEffect = null, int armor = 0)
            : base(id, name, cost, element, art, startTurnEffect, whenPlayedEffect, whenDiscardedEffect, whileInPlayEffect)
        {
            _basePower = power;
            _baseHealth = health;
            _baseArmor = Math.Max(0, armor);
            PrimaryWeapon = primaryWeapon;
            SecondaryWeapon = secondaryWeapon == primaryWeapon ? null : secondaryWeapon; // "Sword / Sword" is just a Sword legend
            _printedAttacks = (attacks ?? Array.Empty<Attack>()).Where(a => a != null).ToArray();
            ResetRuntimeState();
        }

        /// <summary>
        /// Changes the legend's element until it leaves the field (High Priestess). Its shift attack becomes the one
        /// back (Shift to Magic turns into Shift to Cosmic), in the same slot so attack indices don't move.
        /// </summary>
        internal void ShiftElement(Element element)
        {
            Element = element;
            _attacks = _attacks.Select(a => a.Kind == AttackKind.Shift ? AttackCatalogue.ShiftAttackFor(element) : a).ToArray();
        }

        protected override void ResetRuntimeState()
        {
            Slot = -1;
            Element = PrintedElement;
            _attacks = _printedAttacks;
            BaseHealth = _baseHealth;
            CurrentHP = _baseHealth;
            Power = _basePower;
            Armor = _baseArmor;
            StackedCards = new List<Card>();
            IsStunned = false;
            IsFrozen = false;
            FrozenBy = null;
            IsProtected = false;
            IsBurned = false;
            IsBleeding = false;
            CanAttack = true;
            AttackedThisTurn = false;
            AttacksThisTurn = 0;
            OnPlayingField = false;
            Stalked = new List<(LegendCard target, int turn)>();
            SwappedByTemple = false;
            ReefSavedMaxHP = null;
            _reefEnteredMaxHP = 0;
            _modifiers = new List<StatModifier>();
            StunnedBy = null;
            BurnedBy = null;
            BleedingBy = null;
        }

        protected override void CopyMutableState()
        {
            var modifiers = new List<StatModifier>(_modifiers.Count);
            foreach (StatModifier m in _modifiers)
                modifiers.Add(new StatModifier { Source = m.Source, Power = m.Power, Health = m.Health });
            _modifiers = modifiers;
        }

        internal void ReplaceStackedCards(List<Card> cards) => StackedCards = cards;

        /// <summary>See <see cref="Card.CopyForTake"/>. The modifier list is display only, so a search copy starts a new one.</summary>
        internal void StartFresh()
        {
            StackedCards = new List<Card>();
            Stalked = new List<(LegendCard target, int turn)>();
            _modifiers = new List<StatModifier>();
        }

        void Record(int power, int health)
        {
            if (power == 0 && health == 0) return;
            string source = EffectContext.Current ?? "Unknown";
            StatModifier m = _modifiers.Find(x => x.Source == source);
            if (m == null) _modifiers.Add(m = new StatModifier { Source = source });
            m.Power += power;
            m.Health += health;
            if (m.Power == 0 && m.Health == 0) _modifiers.Remove(m);
        }

        /// <summary>Sets ATK to a value (e.g. "power becomes 0"), remembering the change like a modifier.</summary>
        internal void SetPower(int value)
        {
            Record(value - Power, 0);
            Power = value;
        }

        public bool HasWeapon(Weapon weapon) => PrimaryWeapon == weapon || SecondaryWeapon == weapon;

        /// <summary>The legend's weapons, primary first (one or two).</summary>
        public IEnumerable<Weapon> Weapons
        {
            get
            {
                yield return PrimaryWeapon;
                if (SecondaryWeapon != null) yield return SecondaryWeapon.Value;
            }
        }

        /// <summary>"Sword / Axe", or just "Sword" for a single-weapon legend.</summary>
        public string WeaponText(Func<Weapon, string> name = null) =>
            string.Join(" / ", Weapons.Select(w => name != null ? name(w) : w.ToString()));

        public IEnumerable<WeaponCard> StackedWeapons => StackedCards.OfType<WeaponCard>();

        public void LoseHealth(int damage)
        {
            if (damage <= 0 || IsProtected) return;
            if (IsImposter) { CurrentHP = 0; return; } // 1 HP in disguise: any damage reveals it
            CurrentHP = (int)Math.Max(int.MinValue / 2, (long)CurrentHP - damage);
        }

        /// <summary>The legend eliminates itself (Forest Spirit): not damage, so protection doesn't stop it.</summary>
        internal void Eliminate() => CurrentHP = Math.Min(CurrentHP, 0);

        /// <summary>
        /// A hit from an attack. Armor blocks it whole (any amount of damage) and loses 1; without armor it is normal damage.
        /// Returns true when armor (or Serene Night, which uses no armor) blocked it. A hit that deals no damage doesn't use up armor.
        /// </summary>
        public bool TakeHit(int damage)
        {
            if (damage <= 0) return false;
            if (IsProtected) return true;
            if (Armor > 0)
            {
                Armor--;
                return true;
            }
            Shatter(); // the hit breaks the ice: the legend is free again (no extra damage)
            LoseHealth(damage);
            return false;
        }

        /// <summary>Freezes the legend until a hit shatters it. A stun is replaced by the freeze.</summary>
        public void Freeze()
        {
            if (IsProtected) return;
            IsFrozen = true;
            FrozenBy = EffectContext.Current;
            IsStunned = false;
            StunnedBy = null;
        }

        /// <summary>Breaks the ice of a frozen legend (a hit, burning a weapon, the cure). Does nothing if it isn't frozen.</summary>
        public void Shatter()
        {
            IsFrozen = false;
            FrozenBy = null;
        }

        /// <summary>Gives the legend more armor (each point blocks one more hit).</summary>
        public void GainArmor(int amount)
        {
            if (amount <= 0) return;
            Armor = (int)Math.Min(int.MaxValue / 2, (long)Armor + amount);
        }

        /// <summary>Mako's Reef comes into play (or this legend arrives while it is in play): max HP becomes 1 (so HP is 1 too),
        /// the old max HP is kept for when the reef leaves.</summary>
        internal void EnterReef()
        {
            if (HeldByReef || CurrentHP <= 0) return;
            ReefSavedMaxHP = BaseHealth;
            _reefEnteredMaxHP = BaseHealth;
            Record(0, 1 - BaseHealth);
            BaseHealth = 1;
            CurrentHP = 1;
        }

        /// <summary>Mako's Reef leaves play: the legend gets back its old max HP (never below 1) and is healed to it.</summary>
        internal void LeaveReef()
        {
            if (!HeldByReef) return;
            int max = Math.Max(1, ReefSavedMaxHP.Value);
            Record(0, _reefEnteredMaxHP - 1);
            BaseHealth = max;
            if (CurrentHP > 0) CurrentHP = max;
            ReefSavedMaxHP = null;
        }

        /// <summary>Sets HP to a value (Death's Hour), never above max HP.</summary>
        internal void SetHealth(int value)
        {
            if (IsProtected && value < CurrentHP) return;
            if (IsImposter && value < CurrentHP) value = 0;
            CurrentHP = Math.Min(BaseHealth, value);
        }

        public void GainHealth(int healing)
        {
            if (healing <= 0) return;
            CurrentHP = (int)Math.Min(BaseHealth, (long)CurrentHP + healing);
        }

        public void ModifyStat(Stat stat, int amount)
        {
            if (stat == Stat.Health)
            {
                if (HeldByReef)
                {
                    // Under the reef max HP stays 1: gains wait for it to leave; losses still hurt now.
                    ReefSavedMaxHP += amount;
                    if (amount < 0) CurrentHP += amount;
                }
                else
                {
                    BaseHealth += amount;
                    CurrentHP += amount;
                }
                if (IsImposter && amount < 0) CurrentHP = 0;
                Record(0, amount);
            }
            else
            {
                Power += amount;
                Record(amount, 0);
            }
        }

        public void SetBurn(bool burn)
        {
            if (burn && IsProtected) return;
            if (Element != Element.Fire)
            {
                IsBurned = burn;
                if (burn) BurnedBy = EffectContext.Current;
            }
        }

        /// <summary>
        /// How many times burn and bleeding have cost this legend HP. Only the screen reads these (to label the damage
        /// BURN or BLEED); they never change how the game plays, so clones, fingerprints and resets ignore them.
        /// </summary>
        public int BurnTicks { get; private set; }
        public int BleedTicks { get; private set; }

        public void TakeBurnDamage()
        {
            if (!IsBurned || IsProtected) return;
            LoseHealth(BurnDamage);
            BurnTicks++;
        }

        /// <summary>Makes the legend bleed (any element can bleed).</summary>
        public void SetBleed(bool bleed)
        {
            if (bleed && IsProtected) return;
            IsBleeding = bleed;
            BleedingBy = bleed ? EffectContext.Current : null;
        }

        /// <summary>After the legend uses an attack: a bleeding legend loses <see cref="BleedDamage"/> HP.</summary>
        internal void TakeBleedDamage()
        {
            if (!IsBleeding || IsProtected) return;
            LoseHealth(BleedDamage);
            BleedTicks++;
        }

        /// <summary>Beta Cupcake: ends the legend's stun, freeze, burn and bleeding.</summary>
        public void CureStatuses()
        {
            IsStunned = false;
            StunnedBy = null;
            IsFrozen = false;
            FrozenBy = null;
            IsBurned = false;
            BurnedBy = null;
            IsBleeding = false;
            BleedingBy = null;
        }

        public void Stun()
        {
            if (IsFrozen || IsProtected) return; // frozen already covers it
            IsStunned = true;
            StunnedBy = EffectContext.Current;
        }

        /// <summary>Removes up to <paramref name="amount"/> weapon cards of the given type and returns them.</summary>
        internal List<WeaponCard> BurnWeapon(Weapon? weapon, int amount)
        {
            var burned = new List<WeaponCard>();
            if (weapon == null || amount <= 0) return burned;
            for (int i = 0; i < StackedCards.Count && burned.Count < amount; i++)
            {
                if (StackedCards[i] is WeaponCard w && (w.Weapon == weapon || weapon == Weapon.Any))
                {
                    StackedCards.RemoveAt(i);
                    burned.Add(w);
                    i--;
                }
            }
            return burned;
        }
    }
}
