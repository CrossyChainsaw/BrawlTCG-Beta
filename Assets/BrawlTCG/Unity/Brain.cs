using System;
using System.IO;
using BrawlTCG.Core;
using UnityEngine;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// The Extreme bot's network: Resources/BrawlTCG/Bot/brain.bytes, made by Tools/RL (train.py). Loaded once. If it is
    /// missing or was trained for other cards (cards added or removed since), <see cref="Net"/> is null and Extreme
    /// plays with the old hand-written logic (<see cref="Bot"/>) until the network is trained again.
    /// </summary>
    public static class Brain
    {
        static NeuralNet _net;
        static bool _tried;

        public static NeuralNet Net
        {
            get
            {
                if (_tried) return _net;
                _tried = true;
                try
                {
                    var file = Resources.Load<TextAsset>("BrawlTCG/Bot/brain");
                    if (file == null) Debug.LogWarning("Extreme bot: no network (Resources/BrawlTCG/Bot/brain.bytes); using the old logic.");
                    else using (var stream = new MemoryStream(file.bytes)) _net = NeuralNet.Load(stream);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Extreme bot: the network doesn't fit this version of the game; using the old logic. Train it again (Tools/RL). " + e.Message);
                }
                return _net;
            }
        }

        /// <summary>The settings that tested best in the simulator (Tools/RL: duel).</summary>
        public static NeuralPlayer Player(NeuralNet net, int index, int seed) => new NeuralPlayer(net, index, seed)
        {
            Search = true,
            TurnsAhead = 2,
            JudgeWeight = 12,
            Worlds = 12,
            // Same on every platform, the browser too: no new opponent replies are started after this (a safety net).
            MaxMilliseconds = 2500,
        };
    }
}
