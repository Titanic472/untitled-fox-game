using TMPro;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Game031
{
    public sealed class HUDController : MonoBehaviour
    {
        [SerializeField] private TMP_Text timerLabel;
        [SerializeField] private Image[] hearts;
        private Color fullHeart;
        private static readonly Color EmptyHeart = new Color32(77, 58, 69, 150);

        internal void SetTime(int seconds) => timerLabel.text = $"{seconds / 60:00}:{seconds % 60:00}";

        private void Awake()
        {
            fullHeart = hearts[0].color;
            timerLabel.outlineColor = new Color32(48, 36, 59, 255);
            timerLabel.outlineWidth = 0.18f;
        }

        internal void SetHealth(int value, bool immediate = false)
        {
            // Hiding the canvas must not interrupt a fade.
            StopAllCoroutines();
            for (int i = 0; i < hearts.Length; i++)
            {
                Color target = i < value ? fullHeart : EmptyHeart;
                if (immediate) hearts[i].color = target;
                else if (hearts[i].color != target) StartCoroutine(Fade(hearts[i], target));
            }
        }

        private static IEnumerator Fade(Image heart, Color target)
        {
            const float duration = 0.16f;
            Color start = heart.color;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                heart.color = Color.Lerp(start, target, t / duration);
                yield return null;
            }
            heart.color = target;
        }
    }
}
