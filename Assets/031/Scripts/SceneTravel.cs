using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace Game031
{
    internal static class SceneTravel
    {
        private static string destination;
        private static string entrance;
        internal static bool Loading => destination != null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear() => destination = entrance = null;

        internal static bool Load(string address, bool resetSession = false, bool fromBlack = false)
        {
            if (Loading) return false;

            string[] parts = (address ?? "").Split('#');
            string scene = parts[0].Trim();
            if (scene.Length == 0 || parts.Length > 2 ||
                (parts.Length == 2 && string.IsNullOrWhiteSpace(parts[1])) ||
                !Application.CanStreamedLevelBeLoaded(scene))
            {
                Debug.LogError($"Invalid destination '{address}'. Use SceneName#EntranceName and enable the scene in Build Profiles.");
                return false;
            }

            destination = scene;
            entrance = parts.Length == 2 ? parts[1].Trim() : null;
            GameManager.instance.StartCoroutine(Transition(resetSession, fromBlack));
            return true;
        }

        internal static Image CreateCurtain()
        {
            var canvas = new GameObject("Scene fade", typeof(Canvas), typeof(GraphicRaycaster))
                .GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var curtain = new GameObject("Curtain", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            curtain.transform.SetParent(canvas.transform, false);
            curtain.rectTransform.anchorMin = Vector2.zero;
            curtain.rectTransform.anchorMax = Vector2.one;
            curtain.rectTransform.sizeDelta = Vector2.zero;
            curtain.color = Color.clear;
            return curtain;
        }

        private static IEnumerator Transition(bool resetSession, bool fromBlack)
        {
            var game = GameManager.instance;
            var curtain = CreateCurtain();
            var canvas = curtain.canvas;
            Object.DontDestroyOnLoad(canvas.gameObject);
            try
            {
                game.RefreshTimeScale();
                if (fromBlack) curtain.color = Color.black;
                else yield return Fade(curtain, 0f, 1f, 0.3f);
                // Render a fully black frame before loading can stall rendering.
                yield return null;
                if (resetSession) GameManager.ResetSession();
                var operation = SceneManager.LoadSceneAsync(destination, LoadSceneMode.Single);
                if (operation != null) yield return operation;
                // Let the new camera snap to the entrance before revealing it.
                yield return null;
                yield return Fade(curtain, 1f, 0f, 0.4f);
            }
            finally
            {
                Clear();
                if (canvas) Object.Destroy(canvas.gameObject);
                if (game) game.RefreshTimeScale();
            }
        }

        internal static IEnumerator Fade(Image curtain, float from, float to, float duration, bool scaled = false)
        {
            for (float t = 0f; t < duration; t += scaled ? Time.deltaTime : Time.unscaledDeltaTime)
            {
                curtain.color = new Color(0f, 0f, 0f, Mathf.SmoothStep(from, to, t / duration));
                yield return null;
            }
            curtain.color = new Color(0f, 0f, 0f, to);
        }

        internal static bool TryGetArrival(Scene scene, out SceneEntrance point)
        {
            point = null;
            if (entrance == null) return SceneEntrance.TryFind(scene, null, out point);
            // A dot can be part of a level name (Level4.5).
            string name = System.IO.Path.GetFileName(destination);
            if (name.EndsWith(".unity", System.StringComparison.OrdinalIgnoreCase))
                name = System.IO.Path.GetFileNameWithoutExtension(name);
            if (!string.Equals(scene.name, name, System.StringComparison.OrdinalIgnoreCase))
                return false;
            return SceneEntrance.TryFind(scene, entrance, out point);
        }
    }
}
