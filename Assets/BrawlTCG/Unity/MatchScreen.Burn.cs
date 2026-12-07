using System.Collections.Generic;
using System.Linq;
using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// Attacks that burn weapons: when the attacker has more fitting weapons than the attack burns (and they aren't all
    /// copies of one card), the player picks which ones go. Otherwise the attack goes straight through.
    /// </summary>
    public sealed partial class MatchScreen
    {
        sealed class BurnChoice
        {
            public LegendCard Legend;
            public int AttackIndex;
            public int Target;
            /// <summary>The freeze is chosen (freeze weapons): the attack burns 1 more weapon.</summary>
            public bool Freeze;
            public Attack Attack => Game.AttackFor(Legend, AttackIndex, Freeze);
            /// <summary>Picked stack indices, oldest first (a new pick in a full requirement replaces its oldest).</summary>
            public List<int> Picked;
        }

        /// <summary>The burn picker being shown (null when it is closed).</summary>
        BurnChoice _burn;

        /// <summary>Sends the attack, first asking which weapons to burn when there is a choice.</summary>
        void SubmitAttack(LegendCard legend, int attackIndex, int target, bool freeze)
        {
            int player = legend.Owner.Index, index = legend.Owner.PlayingField.IndexOf(legend);
            Attack attack = Game.AttackFor(legend, attackIndex, freeze);
            if (attack == null)
            {
                _app.Toast("This attack can't freeze.");
                return;
            }
            if (!Game.BurnChoiceNeeded(legend, attack))
            {
                if (Submit(GameCommand.Attack(player, index, attackIndex, target, freeze: freeze))) _freezeOn.Remove((legend, attackIndex));
                return;
            }
            string error = _game.Validate(GameCommand.Attack(player, index, attackIndex, target, freeze: freeze));
            if (error != null)
            {
                _app.Toast(error);
                return;
            }

            int mask = Game.DefaultBurnMask(legend, attack);
            var picked = new List<int>();
            for (int i = 0; i < legend.StackedCards.Count; i++)
                if ((mask & (1 << i)) != 0) picked.Add(i);

            CancelTargeting();
            CloseDetail();
            Refresh();
            _burn = new BurnChoice { Legend = legend, AttackIndex = attackIndex, Target = target, Freeze = freeze, Picked = picked };
            ShowBurnPicker();
        }

        void ShowBurnPicker()
        {
            BurnChoice b = _burn;
            var dim = ShowOverlay(0.94f); // resets _burn (any other overlay replaces the picker)
            _burn = b;

            LegendCard legend = b.Legend;
            Attack attack = b.Attack;
            List<Game.BurnSlot> slots = Game.BurnSlots(legend, attack);

            Theme.Label(dim, legend.Name.ToUpperInvariant() + "  ·  " + attack.Name.ToUpperInvariant() + (b.Freeze ? "  +  FREEZE" : ""), 18, Theme.Gold,
                0, 112, 1920, 26, TextAnchor.MiddleCenter, display: true);
            // Weapon Throw: the weapon thrown gives the hit its effect (fire, bleed, stun, freeze).
            bool isThrow = attack == AttackCatalogue.WeaponThrow;
            var title = Theme.Label(dim, isThrow ? "CHOOSE WHAT TO THROW" : "CHOOSE WHAT TO BURN", 58, Theme.Text, 0, 142, 1920, 80, TextAnchor.MiddleCenter, display: true);
            Theme.AddShadow(title, 3, 0.6f);
            string burns = string.Join(" and ", slots.Where(s => s.Amount > 0).Select(s => Count(s.Amount, s.Weapon)));
            if (isThrow)
            {
                // What the throw will do with the weapon picked now: always 1 damage, plus that weapon's effect.
                var thrown = b.Picked.Select(i => legend.StackedCards[i]).OfType<WeaponCard>().FirstOrDefault();
                bool effect = thrown != null && thrown.Perk != WeaponPerk.None;
                string result = thrown == null ? "Click the weapon to throw."
                    : $"Throwing {thrown.Name}: 1 damage" + (effect ? $" and {ThrowSentence(thrown.Perk)}." : ", no other effect.");
                Theme.Label(dim, result, 22, effect ? TriggerIcons.IceColor : Theme.TextDim, 0, 226, 1920, 30, TextAnchor.MiddleCenter,
                    display: effect);
            }
            else
                Theme.Label(dim, $"This attack burns {burns}. Click a weapon to burn it instead.",
                    20, Theme.TextDim, 0, 226, 1920, 30, TextAnchor.MiddleCenter);

            // Every weapon the attack could burn, in stack order.
            var candidates = slots.SelectMany(s => s.Candidates.Select(i => (slot: s, index: i))).OrderBy(c => c.index).ToList();
            int n = candidates.Count;
            const float gap = 18;
            float scale = Mathf.Min(1.3f, (1760 - (n - 1) * gap) / (n * CardView.W));
            float w = CardView.W * scale;
            float start = 960 - (n * w + (n - 1) * gap) / 2;
            for (int k = 0; k < n; k++)
            {
                (Game.BurnSlot slot, int index) = candidates[k];
                var weapon = (WeaponCard)legend.StackedCards[index];
                bool picked = b.Picked.Contains(index);
                float x = start + k * (w + gap), y = 300 + (picked ? 36 : 0);
                CardView v = CardView.Create(dim, weapon, true, x, y, scale);
                v.Clicked = _ =>
                {
                    TogglePick(b, slot, index);
                    Sfx.Play("ui_click", 0.5f);
                    ShowBurnPicker();
                };
                if (picked)
                {
                    v.SetDimmed(true, 0.85f);
                    v.AddCenterBanner(isThrow ? "THROW" : "BURN", Theme.Danger);
                }
                float labelY = y + CardView.H * scale + 6;
                if (isThrow)
                {
                    // A throw always deals 1 (no elemental bonus): what changes is the thrown weapon's effect.
                    bool effect = weapon.Perk != WeaponPerk.None;
                    Theme.Label(dim, effect ? ThrowEffect(weapon.Perk) : "NO EFFECT", 15, effect ? TriggerIcons.IceColor : Theme.TextFaint,
                        x, labelY, w, 22, TextAnchor.MiddleCenter, display: true);
                }
                else if (weapon.Element == legend.Element)
                    Theme.Label(dim, $"+{weapon.ElementalBonus} ELEMENTAL", 15, Theme.Gold, x, labelY, w, 22,
                        TextAnchor.MiddleCenter, display: true);
            }

            int missing = slots.Sum(s => s.Amount - s.Candidates.Count(b.Picked.Contains));
            string label = missing > 0 ? $"PICK {missing} MORE" : isThrow ? "THROW" : "BURN & ATTACK";
            Theme.Cta(dim, label, 960 - 210, 680, 420, 76, ConfirmBurn, 30);
            Theme.Ghost(dim, "CANCEL", 960 - 110, 776, 220, 52, CancelBurn);
        }

        /// <summary>Unpicks a picked weapon; picks an unpicked one, replacing the oldest pick of its requirement if that is full.</summary>
        static void TogglePick(BurnChoice b, Game.BurnSlot slot, int index)
        {
            if (b.Picked.Remove(index)) return;
            List<int> inSlot = b.Picked.Where(slot.Candidates.Contains).ToList();
            if (inSlot.Count >= slot.Amount && inSlot.Count > 0) b.Picked.Remove(inSlot[0]);
            b.Picked.Add(index);
        }

        void ConfirmBurn()
        {
            BurnChoice b = _burn;
            if (b == null) return;
            int mask = 0;
            foreach (int i in b.Picked) mask |= 1 << i;
            Attack attack = b.Attack;
            if (attack == null || !Game.IsValidBurnMask(b.Legend, attack, mask))
            {
                _app.Toast("Pick the weapons to burn first.");
                return;
            }
            CloseOverlay();
            if (Submit(GameCommand.Attack(b.Legend.Owner.Index, b.Legend.Owner.PlayingField.IndexOf(b.Legend), b.AttackIndex, b.Target, mask, b.Freeze)))
                _freezeOn.Remove((b.Legend, b.AttackIndex));
        }

        void CancelBurn()
        {
            CloseOverlay();
            Refresh();
        }

        // ───────────── Burn a Weapon (for 1 Essence) ─────────────

        const float BurnWeaponH = 46;

        /// <summary>Why the legend can't burn a weapon right now (null = it can); "" = not the viewer's to say.</summary>
        string BurnWeaponBlocker(LegendCard legend)
        {
            if (!legend.StackedWeapons.Any()) return "No weapon to burn";
            if (!CanControlAttacks(legend)) return legend.Owner == _game.ActivePlayer ? "" : "Only on its owner's turn";
            if (legend.AttackedThisTurn) return "Already attacked this turn";
            return null;
        }

        /// <summary>A compact button under Weapon Throw: burn one of the legend's weapons for +1 Essence this turn.</summary>
        void BurnWeaponButton(Transform t, LegendCard legend, float x, float y, float w)
        {
            string reason = BurnWeaponBlocker(legend);
            bool usable = reason == null;
            float alpha = usable ? 1f : 0.55f;

            var row = Theme.RoundedPanel(t, usable ? new Color(1, 1, 1, 0.09f) : new Color(1, 1, 1, 0.035f), x, y, w, BurnWeaponH, 12, "Burn a Weapon");
            Quiet(Theme.RoundedPanel(row.transform, usable ? new Color(Theme.Danger.r, Theme.Danger.g, Theme.Danger.b, 0.6f) : new Color(1, 1, 1, 0.1f),
                0, 0, w, BurnWeaponH, 12, "Line", outline: true));
            if (usable)
            {
                var b = row.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => ShowBurnWeaponPicker(legend));
                row.gameObject.AddComponent<HoverFx>().Init(row, new Color(1, 1, 1, 0.09f), new Color(1, 1, 1, 0.18f), 1.015f);
            }
            else row.raycastTarget = false;
            Transform rt = row.transform;

            Theme.Label(rt, "BURN A WEAPON", 16, new Color(1, 1, 1, alpha), 14, 2, w - 80, 22, TextAnchor.MiddleLeft, display: true).raycastTarget = false;
            string text = !string.IsNullOrEmpty(reason) ? reason : legend.IsFrozen ? "+1 ESSENCE THIS TURN  ·  THAWS IT" : "+1 ESSENCE THIS TURN";
            Color subColor = !string.IsNullOrEmpty(reason) ? new Color32(255, 160, 160, 255) : usable ? ReadyGreen : Theme.TextDim;
            var sub = Theme.Label(rt, text, 11, subColor, 14, 24, w - 80, 18, TextAnchor.MiddleLeft, display: true);
            sub.raycastTarget = false;
            Theme.Label(rt, "+1", 24, new Color(Theme.Gold.r, Theme.Gold.g, Theme.Gold.b, alpha), w - 64, 0, 50, 30, TextAnchor.MiddleRight, display: true).raycastTarget = false;
            Theme.Label(rt, "ESSENCE", 10, new Color(1, 1, 1, 0.6f * alpha), w - 84, 28, 70, 14, TextAnchor.MiddleRight, display: true).raycastTarget = false;
        }

        /// <summary>Full-screen choice of which of the legend's weapons to burn: clicking one burns it.</summary>
        void ShowBurnWeaponPicker(LegendCard legend)
        {
            if (BurnWeaponBlocker(legend) != null) return;
            // Nothing to choose (one weapon, or only copies of one card): burn it straight away, like attack burns.
            var choices = legend.StackedCards.OfType<WeaponCard>().ToList();
            if (choices.Count > 0 && choices.Select(c => c.Id).Distinct().Count() == 1)
            {
                CancelTargeting();
                BurnChosenWeapon(legend, choices[0]);
                return;
            }
            CancelTargeting();
            CloseDetail();
            Refresh();
            var dim = ShowOverlay(0.94f);

            Theme.Label(dim, legend.Name.ToUpperInvariant() + "  ·  BURN A WEAPON", 18, Theme.Gold, 0, 112, 1920, 26, TextAnchor.MiddleCenter, display: true);
            var title = Theme.Label(dim, "CHOOSE A WEAPON TO BURN", 58, Theme.Text, 0, 142, 1920, 80, TextAnchor.MiddleCenter, display: true);
            Theme.AddShadow(title, 3, 0.6f);
            Theme.Label(dim, legend.IsFrozen
                    ? $"It goes to your discard pile: +1 Essence this turn, and {legend.Name} breaks free of the ice."
                    : "It goes to your discard pile: +1 Essence this turn, whatever the weapon cost.",
                20, Theme.TextDim, 0, 226, 1920, 30, TextAnchor.MiddleCenter);

            var weapons = Enumerable.Range(0, legend.StackedCards.Count).Where(i => legend.StackedCards[i] is WeaponCard).ToList();
            int n = weapons.Count;
            const float gap = 18;
            float scale = Mathf.Min(1.3f, (1760 - (n - 1) * gap) / (n * CardView.W));
            float w = CardView.W * scale;
            float start = 960 - (n * w + (n - 1) * gap) / 2;
            for (int k = 0; k < n; k++)
            {
                var weapon = (WeaponCard)legend.StackedCards[weapons[k]];
                float x = start + k * (w + gap), y = 300;
                CardView v = CardView.Create(dim, weapon, true, x, y, scale);
                v.Clicked = _ => BurnChosenWeapon(legend, weapon);
                if (weapon.Element == legend.Element)
                    Theme.Label(dim, $"+{weapon.ElementalBonus} ELEMENTAL", 15, Theme.Gold, x, y + CardView.H * scale + 6, w, 22,
                        TextAnchor.MiddleCenter, display: true);
            }
            Theme.Ghost(dim, "CANCEL", 960 - 110, 776, 220, 52, CancelBurn);
        }

        /// <summary>Burns the chosen weapon, then reopens the legend so another can be burned.</summary>
        void BurnChosenWeapon(LegendCard legend, WeaponCard weapon)
        {
            int index = legend.Owner.PlayingField.IndexOf(legend), stacked = legend.StackedCards.IndexOf(weapon);
            CloseOverlay();
            if (index < 0 || stacked < 0) { Refresh(); return; }
            if (Submit(GameCommand.BurnWeapon(legend.Owner.Index, index, stacked)) && !_game.IsOver && legend.OnPlayingField && CanAct)
                OpenDetail(legend);
        }

        /// <summary>What throwing a perk weapon does to the target: "FREEZES  ·  BLEEDS".</summary>
        static string ThrowEffect(WeaponPerk perk)
        {
            var parts = new List<string>();
            if ((perk & WeaponPerk.Burn) != 0) parts.Add("SETS ON FIRE");
            if ((perk & WeaponPerk.Freeze) != 0) parts.Add("FREEZES");
            if ((perk & WeaponPerk.Bleed) != 0) parts.Add("BLEEDS");
            if ((perk & WeaponPerk.Stun) != 0) parts.Add("STUNS");
            return string.Join("  ·  ", parts);
        }

        /// <summary>The same as a sentence: "freezes the target and makes it bleed".</summary>
        static string ThrowSentence(WeaponPerk perk)
        {
            var parts = new List<string>();
            if ((perk & WeaponPerk.Burn) != 0) parts.Add("sets the target on fire");
            if ((perk & WeaponPerk.Freeze) != 0) parts.Add(parts.Count > 0 ? "freezes it" : "freezes the target");
            if ((perk & WeaponPerk.Bleed) != 0) parts.Add(parts.Count > 0 ? "makes it bleed" : "makes the target bleed");
            if ((perk & WeaponPerk.Stun) != 0) parts.Add(parts.Count > 0 ? "stuns it" : "stuns the target");
            return parts.Count <= 1 ? string.Join("", parts)
                : string.Join(", ", parts.Take(parts.Count - 1)) + " and " + parts[parts.Count - 1];
        }

        static string Count(int amount, Weapon weapon)
        {
            if (weapon == Weapon.Any) return amount == 1 ? "1 weapon" : $"{amount} weapons";
            string name = Pretty(weapon);
            return amount == 1 || name.EndsWith("s") ? $"{amount} {name}" : $"{amount} {name}s";
        }
    }
}
