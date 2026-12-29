using TMPro;
using UnityEngine;

namespace Game031
{
    // Dialogue pauses game time. Keep both the reveal and the dissolve on the UI clock.
    internal sealed class DreamCaption
    {
        private readonly TextMeshProUGUI label;
        private readonly TextMeshProUGUI hint;
        private float time;
        private bool dissolving;
        internal bool Visible => label.gameObject.activeSelf;

        internal DreamCaption(RectTransform canvas, TMP_FontAsset font)
        {
            label = CreateText(canvas, font, "Narration", 32);
            label.characterSpacing = 4f;
            label.color = new Color(0.83f, 0.93f, 1f);
            hint = CreateText(label.rectTransform, font, "Continue", 14);
            hint.rectTransform.anchoredPosition = Vector2.down * 94f;
            hint.text = "SPACJA";
        }

        private static TextMeshProUGUI CreateText(RectTransform parent, TMP_FontAsset font, string name, float size)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI))
                .GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.rectTransform.anchorMin = new Vector2(0.06f, 0.5f);
            text.rectTransform.anchorMax = new Vector2(0.94f, 0.5f);
            text.rectTransform.sizeDelta = new Vector2(0, 160);
            text.alignment = TextAlignmentOptions.Center;
            text.raycastTarget = false;
            text.font = font;
            text.fontSize = size;
            return text;
        }

        internal void Show(string text)
        {
            label.gameObject.SetActive(true);
            label.text = text;
            dissolving = false;
            time = 0f;
            Tick(false);
        }

        internal bool Tick(bool advance)
        {
            const float reveal = 1.15f, dissolve = 0.42f;
            if (advance && !dissolving)
            {
                if (time < reveal) time = reveal;
                else
                {
                    dissolving = true;
                    time = 0f;
                }
            }
            time += Time.unscaledDeltaTime;
            if (dissolving && time >= dissolve)
            {
                Hide();
                return true;
            }

            hint.alpha = dissolving ? 0f : Mathf.SmoothStep(0f, 0.65f, (time - reveal) * 4f);
            // Start from the original glyph positions on every frame to avoid accumulating offsets.
            label.ForceMeshUpdate();
            var info = label.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var letter = info.characterInfo[i];
                if (!letter.isVisible) continue;
                float phase = i / (float)Mathf.Max(1, info.characterCount - 1);
                float alpha = dissolving
                    ? 1f - Mathf.SmoothStep(0f, 1f, (time / dissolve - phase * 0.3f) / 0.7f)
                    : Mathf.SmoothStep(0f, 1f, (time / reveal - phase * 0.6f) / 0.4f);
                float drift = (dissolving ? 14f : -10f) * (1f - alpha);
                float wave = 1.6f * Mathf.Sin(time * 2f + i * 0.35f);
                var mesh = info.meshInfo[letter.materialReferenceIndex];
                for (int j = letter.vertexIndex; j < letter.vertexIndex + 4; j++)
                {
                    mesh.vertices[j].y += drift + wave;
                    mesh.colors32[j].a = (byte)(255 * alpha);
                }
            }
            label.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices | TMP_VertexDataUpdateFlags.Colors32);
            return false;
        }

        internal void Hide() => label.gameObject.SetActive(false);
    }
}
