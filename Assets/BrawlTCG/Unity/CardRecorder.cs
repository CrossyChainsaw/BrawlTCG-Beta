#if UNITY_EDITOR
using System.Collections;
using System.IO;
using BrawlTCG.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BrawlTCG.UnityApp
{
    /// <summary>
    /// Editor tool (BrawlTCG > Record Card): draws one card on its own camera at a high resolution and saves every frame
    /// as a PNG, with time stepped evenly, so animated faces can be turned into a video or GIF. Play mode only.
    /// </summary>
    public sealed class CardRecorder : MonoBehaviour
    {
        public static bool Busy { get; private set; }

        public static void Record(Card card, float scale, float seconds, int fps, Color background, string folder)
        {
            if (Busy) return;
            var go = new GameObject("CardRecorder");
            go.AddComponent<CardRecorder>().StartCoroutine(go.GetComponent<CardRecorder>().Run(card, scale, seconds, fps, background, folder));
        }

        IEnumerator Run(Card card, float scale, float seconds, int fps, Color background, string folder)
        {
            Busy = true;
            const float margin = 30; // room for the glow around the card, in card units
            int w = Mathf.RoundToInt((CardView.W + 2 * margin) * scale), h = Mathf.RoundToInt((CardView.H + 2 * margin) * scale);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };

            var camGo = new GameObject("RecorderCamera");
            camGo.transform.SetParent(transform);
            camGo.transform.position = new Vector3(10000, 10000, -100);
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            cam.targetTexture = rt;
            cam.cullingMask = 1 << 31;
            cam.depth = -100;

            var canvasGo = new GameObject("RecorderCanvas", typeof(RectTransform));
            canvasGo.layer = 31;
            canvasGo.transform.SetParent(transform);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10;
            canvasGo.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;
            yield return null; // let the canvas take the render texture's size

            var view = CardView.Create(canvasGo.transform, card, true, margin * scale, margin * scale, scale);
            foreach (Transform t in canvasGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31;

            Directory.CreateDirectory(folder);
            foreach (string old in Directory.GetFiles(folder, "frame_*.png")) File.Delete(old);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            float before = Time.captureDeltaTime;
            Time.captureDeltaTime = 1f / fps; // even steps, however long saving takes
            for (int i = 0; i < 10; i++) yield return null; // settle
            int frames = Mathf.RoundToInt(seconds * fps);
            for (int i = 0; i < frames; i++)
            {
                yield return new WaitForEndOfFrame();
                foreach (Transform t in canvasGo.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 31; // parts added later
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, $"frame_{i:D4}.png"), tex.EncodeToPNG());
            }
            Time.captureDeltaTime = before;
            Debug.Log($"Card recorder: {frames} frames of {card.Name} ({w}x{h}) saved to {folder}");
            Destroy(tex);
            cam.targetTexture = null;
            rt.Release();
            Busy = false;
            Destroy(gameObject);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Busy = false;
    }
}
#endif
