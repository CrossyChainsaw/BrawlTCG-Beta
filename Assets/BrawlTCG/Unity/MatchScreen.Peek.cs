using System.Collections;
using System.Collections.Generic;
using BrawlTCG.Core;
using UnityEngine;

namespace BrawlTCG.UnityApp
{
    /// <summary>Stalker: the player who played it gets to see the opponent's hand until they click.</summary>
    public sealed partial class MatchScreen
    {
        bool _peeking;

        /// <summary>Lets the Stalker land first. The turn clock keeps running.</summary>
        IEnumerator PeekSoon(int player)
        {
            int turn = _game.TurnNumber;
            yield return new WaitForSecondsRealtime(0.8f);
            // Wait out anything that was opened meanwhile (the burn picker, the options menu...).
            while (!_ended && !_game.IsOver && _game.TurnNumber == turn && (_overlay.childCount > 0 || PileViewOpen || OptionsOpen))
                yield return null;
            if (_ended || _game.IsOver || _game.TurnNumber != turn || _viewer != player) yield break;
            ShowOpponentHand(_game.Players[1 - player]);
        }

        void ShowOpponentHand(Player opponent)
        {
            UI.Clear(_drag); // a card being dragged
            RectTransform dim = ShowOverlay(0.93f);
            _peeking = true;
            UI.Clicks(dim.gameObject, _ => CloseOverlay());

            List<Card> hand = opponent.Hand;
            Text(hand.Count == 0 ? $"{opponent.Name.ToUpperInvariant()} HAS NO CARDS IN HAND" : $"{opponent.Name.ToUpperInvariant()}'S HAND", 48, Theme.Text, 60, 64);
            Text("CLICK ANYWHERE WHEN YOU'RE DONE LOOKING", 22, Theme.Gold, 1000, 36);

            // As big as fits: the fewest rows that give the largest cards.
            const float areaW = 1800, top = 150, areaH = 820, gap = 18;
            float scale = 0;
            int columns = 1, rows = 1;
            for (int r = 1; r <= Mathf.Max(1, hand.Count); r++)
            {
                int c = Mathf.Max(1, Mathf.CeilToInt(hand.Count / (float)r));
                float fit = Mathf.Min(1.9f, (areaW - gap * (c - 1)) / c / CardView.W, (areaH - gap * (r - 1)) / r / CardView.H);
                if (fit <= scale) continue;
                (scale, columns, rows) = (fit, c, r);
            }
            float w = CardView.W * scale, h = CardView.H * scale;
            float y0 = top + (areaH - rows * h - (rows - 1) * gap) / 2;
            for (int i = 0; i < hand.Count; i++)
            {
                int row = i / columns, inRow = Mathf.Min(columns, hand.Count - row * columns);
                float x0 = (App.Width - inRow * w - (inRow - 1) * gap) / 2;
                CardView view = CardView.Create(dim, hand[i], true, x0 + (i % columns) * (w + gap), y0 + row * (h + gap), scale);
                view.GetComponent<CanvasGroup>().blocksRaycasts = false; // a click on a card closes too
            }

            void Text(string text, int size, Color color, float y, float height)
            {
                var label = Theme.Label(dim, text, size, color, 0, y, App.Width, height, TextAnchor.MiddleCenter, display: true);
                label.raycastTarget = false;
            }
        }
    }
}
