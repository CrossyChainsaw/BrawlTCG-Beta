using System.IO;
using System.Linq;
using BrawlTCG.Core;
using BrawlTCG.UnityApp;
using UnityEditor;
using UnityEngine;

namespace BrawlTCG.EditorTools
{
    /// <summary>BrawlTCG > Record Card: saves an animated card as PNG frames (Play mode) for a video or GIF.</summary>
    public sealed class CardRecorderWindow : EditorWindow
    {
        string _card = "Witch Party";
        float _scale = 6, _seconds = 8;
        int _fps = 30;
        Color _background = new Color32(14, 16, 38, 255);

        [MenuItem("BrawlTCG/Record Card")]
        static void Open() => GetWindow<CardRecorderWindow>("Record Card");

        void OnGUI()
        {
            _card = EditorGUILayout.TextField("Card name", _card);
            _scale = EditorGUILayout.Slider("Scale", _scale, 1, 10);
            _seconds = EditorGUILayout.Slider("Seconds", _seconds, 1, 30);
            _fps = EditorGUILayout.IntSlider("Frames per second", _fps, 10, 60);
            _background = EditorGUILayout.ColorField("Background", _background);
            Card card = CardCatalogue.All.FirstOrDefault(c => string.Equals(c.Name, _card.Trim(), System.StringComparison.OrdinalIgnoreCase));
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings", card != null ? card.Art ?? card.Name : "card"));
            EditorGUILayout.HelpBox(card == null ? "No card with that name."
                : $"{Mathf.RoundToInt((CardView.W + 60) * _scale)} x {Mathf.RoundToInt((CardView.H + 60) * _scale)}, {Mathf.RoundToInt(_seconds * _fps)} frames\n{folder}", card == null ? MessageType.Warning : MessageType.Info);
            using (new EditorGUI.DisabledScope(!Application.isPlaying || card == null || CardRecorder.Busy))
                if (GUILayout.Button(Application.isPlaying ? (CardRecorder.Busy ? "Recording..." : "Record") : "Enter Play mode to record"))
                    CardRecorder.Record(card.Clone(), _scale, _seconds, _fps, _background, folder);
        }

        void OnInspectorUpdate() => Repaint();
    }
}
