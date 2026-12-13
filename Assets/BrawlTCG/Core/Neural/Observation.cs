using System;
using System.Collections.Generic;

namespace BrawlTCG.Core
{
    /// <summary>
    /// What one player can see of a match, as numbers for <see cref="NeuralNet"/>. Reads only public information and the
    /// player's own cards: of the opponent's hand and deck, nothing but the number of cards. (It is also only ever
    /// given a <see cref="Game.FairView"/>, where those cards are blanks.)
    /// </summary>
    public sealed class Observation
    {
        /// <summary>Card groups of the sparse part: each has one entry per card of the catalogue.</summary>
        public const int MyHand = 0, MyDeck = 1, MyDiscard = 2, TheirDiscard = 3, MyStage = 4, TheirStage = 5, Groups = 6;
        public const int MaxLegends = 2 * Game.MaxLegendsOnField;
        public const int LegendSize = 60, GlobalSize = 52, AttackSlots = 5;
        public const int MaxSparse = 400;

        /// <summary>The card ids the network knows, in order. Cards added later share the last entry ("unknown").</summary>
        public static int CardSlots => IdToSlot.Count + 1;
        static readonly Dictionary<int, int> IdToSlot = MakeSlots();

        static Dictionary<int, int> MakeSlots()
        {
            var ids = new List<int>();
            foreach (Card c in CardCatalogue.All) ids.Add(c.Id);
            ids.Sort();
            var map = new Dictionary<int, int>();
            foreach (int id in ids) map[id] = map.Count;
            return map;
        }

        public static int SlotOf(int cardId) => IdToSlot.TryGetValue(cardId, out int slot) ? slot : IdToSlot.Count;

        /// <summary>Sparse part: entry (group * CardSlots + card slot) and its count.</summary>
        public readonly int[] SparseIndex = new int[MaxSparse];
        public readonly float[] SparseValue = new float[MaxSparse];
        public int SparseCount;

        /// <summary>The legends on the field, mine first: card slot, side and <see cref="LegendSize"/> numbers each.</summary>
        public readonly int[] LegendSlot = new int[MaxLegends];
        public readonly bool[] LegendMine = new bool[MaxLegends];
        public readonly float[] Legends = new float[MaxLegends * LegendSize];
        public int LegendCount;

        public readonly float[] Globals = new float[GlobalSize];

        readonly int[] _counts = new int[CardSlots];
        readonly int[] _touched = new int[CardSlots];

        public void Read(Game game, int viewer)
        {
            Player me = game.Players[viewer], them = game.Players[1 - viewer];
            SparseCount = 0;
            LegendCount = 0;
            Bag(MyHand, me.Hand);
            Bag(MyDeck, me.Deck);
            Bag(MyDiscard, me.DiscardPile);
            Bag(TheirDiscard, them.DiscardPile);
            if (game.ActiveStage != null)
                Add((game.ActiveStageOwner == me ? MyStage : TheirStage) * CardSlots + SlotOf(game.ActiveStage.Id), 1);

            Array.Clear(Globals, 0, GlobalSize);
            int g = 0;
            g = Side(game, me, true, me.Essence, g);
            g = Side(game, them, false, them.ShownEssence, g);
            Globals[g++] = game.ActiveIndex == viewer ? 1 : 0;
            Globals[g++] = Math.Min(game.TurnNumber, 80) / 40f;
            Globals[g++] = game.ActiveStage == null ? 1 : 0;
            Globals[g++] = game.ActiveStage == null ? 0 : game.ActiveStageOwner == me ? 1 : -1;
            Globals[g++] = game.StageLocked ? 1 : 0;
            Globals[g++] = game.DrawCardStartTurn ? 0 : 1;
            Globals[g++] = viewer;
            int affordable = 0, essence = 0, legends = 0, weapons = 0, battles = 0, next = me.EssenceField.Count + 1;
            foreach (Card c in me.Hand)
            {
                if (c is EssenceCard) { essence++; continue; }
                if (c.Cost <= next) affordable++;
                if (c is LegendCard) { if (c.Cost <= next) legends++; }
                else if (c is WeaponCard) weapons++;
                else if (c is BattleCard) battles++;
            }
            Globals[g++] = affordable / 5f;
            Globals[g++] = Math.Min(essence, 5) / 3f;
            Globals[g++] = legends / 3f;
            Globals[g++] = weapons / 4f;
            Globals[g++] = battles / 4f;
        }

        void Add(int index, float value)
        {
            if (SparseCount == MaxSparse) return;
            SparseIndex[SparseCount] = index;
            SparseValue[SparseCount++] = value;
        }

        void Bag(int group, List<Card> cards)
        {
            int touched = 0;
            foreach (Card c in cards)
            {
                int slot = SlotOf(c.Id);
                if (_counts[slot]++ == 0) _touched[touched++] = slot;
            }
            for (int i = 0; i < touched; i++)
            {
                Add(group * CardSlots + _touched[i], _counts[_touched[i]]);
                _counts[_touched[i]] = 0;
            }
        }

        int Side(Game game, Player p, bool mine, int essence, int g)
        {
            float damage = 0, health = 0;
            for (int i = 0; i < p.PlayingField.Count; i++)
            {
                LegendCard l = p.PlayingField[i];
                damage += Legend(game, p, l, mine, i);
                health += Math.Max(0, l.CurrentHP);
            }
            float[] v = Globals;
            int hp = p.Health, deck = p.Deck.Count;
            v[g++] = hp / 50f;
            v[g++] = Math.Min(hp, 10) / 10f;
            v[g++] = Math.Min(hp, 25) / 25f;
            v[g++] = p.MaxHealth / 50f - 1;
            v[g++] = Math.Min(p.EssenceField.Count, 15) / 10f;
            v[g++] = Math.Min(p.EssenceField.Count, 5) / 5f;
            v[g++] = Math.Min(essence, 20) / 10f;
            v[g++] = p.PlayedEssenceCardThisTurn ? 1 : 0;
            v[g++] = p.Hand.Count / 10f;
            v[g++] = p.Hand.Count >= Game.MaxCardsInHand ? 1 : 0;
            v[g++] = Math.Min(p.Hand.Count, 3) / 3f;
            v[g++] = deck / 40f;
            v[g++] = Math.Min(deck, 8) / 8f;
            v[g++] = Math.Min(p.NoDrawStreak, 10) / 5f;
            v[g++] = p.PlayingField.Count / 5f;
            v[g++] = p.PlayingField.Count == 0 ? 1 : 0;
            v[g++] = Math.Min(damage, 60) / 20f;
            v[g++] = Math.Min(health, 100) / 30f;
            v[g++] = p.DiscardPile.Count / 30f;
            return g;
        }

        /// <summary>Writes one legend; returns the damage it could do with an attack it has the weapons for.</summary>
        float Legend(Game game, Player owner, LegendCard l, bool mine, int fieldIndex)
        {
            if (LegendCount == MaxLegends) return 0;
            int at = LegendCount++;
            LegendSlot[at] = SlotOf(l.Id);
            LegendMine[at] = mine;
            float[] v = Legends;
            int o = at * LegendSize;
            Array.Clear(v, o, LegendSize);
            int start = o;

            int total = 0, one = 0, two = 0, own = 0, wanted = 0, psycho = 0, shards = 0, granted = 0;
            WeaponPerk perks = WeaponPerk.None;
            foreach (Card s in l.StackedCards)
            {
                if (s is WeaponCard w)
                {
                    total++;
                    if (w.Weapon == l.PrimaryWeapon) one++;
                    else if (l.SecondaryWeapon == w.Weapon) two++;
                    if (w.Element == l.Element) own++;
                    perks |= w.Perk;
                }
                else if (s is BattleCard b)
                {
                    if (b.Id == EffectCatalogue.WantedId) wanted++;
                    else if (b.Id == EffectCatalogue.PsychoPowerId) psycho++;
                    else if (b.Id == EffectCatalogue.BloodShardId) shards++;
                    if (b.GrantedEffect != null) granted++;
                }
            }
            int hp = Math.Max(0, l.CurrentHP);
            v[o++] = Math.Min(hp, 60) / 10f;
            v[o++] = Math.Min(hp, 5) / 5f;
            v[o++] = Math.Max(0, Math.Min(l.BaseHealth, 60)) / 10f;
            v[o++] = Math.Max(-10, Math.Min(l.Power, 60)) / 10f;
            v[o++] = Math.Max(0, Math.Min(l.Armor, 6)) / 3f;
            v[o++] = l.IsBurned ? 1 : 0;
            v[o++] = l.IsBleeding ? 1 : 0;
            v[o++] = l.IsStunned ? 1 : 0;
            v[o++] = l.IsFrozen ? 1 : 0;
            v[o++] = l.IsProtected ? 1 : 0;
            v[o++] = l.CanAttack ? 1 : 0;
            v[o++] = l.AttackedThisTurn ? 1 : 0;
            v[o++] = Math.Max(0, l.AttacksPerTurn - l.AttacksThisTurn) / 2f;
            v[o++] = mine && l.IsImposter ? 1 : 0;
            v[o++] = wanted > 0 ? 1 : 0;
            v[o++] = psycho;
            v[o++] = shards / 2f;
            v[o++] = granted;
            v[o++] = l.SwappedByTemple ? 1 : 0;
            v[o++] = l.HeldByReef ? Math.Max(0, Math.Min(60, l.ReefSavedMaxHP.Value)) / 10f : 0;
            v[o + (int)l.Element] = 1; o += 7;
            v[o++] = total / 4f;
            v[o++] = one / 3f;
            v[o++] = two / 3f;
            v[o++] = own / 3f;
            v[o++] = (perks & WeaponPerk.Burn) != 0 ? 1 : 0;
            v[o++] = (perks & WeaponPerk.Freeze) != 0 ? 1 : 0;
            v[o++] = (perks & WeaponPerk.Bleed) != 0 ? 1 : 0;
            v[o++] = (perks & WeaponPerk.Stun) != 0 ? 1 : 0;

            float best = 0, later = 0;
            int attacks = Math.Min(AttackSlots, l.Attacks.Count);
            for (int a = 0; a < attacks; a++)
            {
                Attack attack = l.Attacks[a];
                int missing = Missing(l, attack);
                float dmg = attack.Kind != AttackKind.Strike ? 0 : attack.OneHitKO ? 15 : Math.Min(60, Attack.CalculateDamage(l, attack));
                v[o + a * 3] = missing == 0 ? 1 : 0;
                v[o + a * 3 + 1] = dmg / 10f;
                v[o + a * 3 + 2] = missing / 3f;
                if (missing == 0 && !attack.OneHitKO) best = Math.Max(best, dmg);
                later = Math.Max(later, dmg);
            }
            o += AttackSlots * 3;
            if (l.IsImposter && mine) best = later = 0;
            v[o++] = best / 10f;
            v[o++] = later / 10f;
            if (mine)
            {
                int handOne = 0, handTwo = 0;
                foreach (Card c in owner.Hand)
                    if (c is WeaponCard w)
                    {
                        if (w.Weapon == l.PrimaryWeapon) handOne++;
                        else if (l.SecondaryWeapon == w.Weapon) handTwo++;
                    }
                v[o++] = handOne / 3f;
                v[o++] = handTwo / 3f;
            }
            else o += 2;
            List<LegendCard> field = owner.PlayingField;
            int neighbours = 0;
            if (fieldIndex > 0 && field[fieldIndex - 1].Slot == l.Slot - 1) neighbours++;
            if (fieldIndex + 1 < field.Count && field[fieldIndex + 1].Slot == l.Slot + 1) neighbours++;
            v[o++] = neighbours / 2f;
            if (o - start > LegendSize) throw new InvalidOperationException($"Legend needs {o - start} numbers.");
            return l.IsFrozen || l.IsStunned || !l.CanAttack ? 0 : best;
        }

        static int Missing(LegendCard l, Attack a)
        {
            int one = 0, two = 0;
            foreach (Card s in l.StackedCards)
                if (s is WeaponCard w)
                {
                    if (a.WeaponOne == Weapon.Any || a.WeaponOne == w.Weapon) one++;
                    if (a.WeaponTwo != null && (a.WeaponTwo == Weapon.Any || a.WeaponTwo == w.Weapon)) two++;
                }
            return Math.Max(0, a.WeaponOneAmount - one) + (a.WeaponTwo == null ? 0 : Math.Max(0, a.WeaponTwoAmount - two));
        }
    }
}
