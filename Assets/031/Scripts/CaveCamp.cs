using UnityEngine;

namespace Game031
{
    [DefaultExecutionOrder(120)]
    public sealed class CaveCamp : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer fire;
        [SerializeField] private SpriteRenderer bunny;
        [SerializeField] private SpriteRenderer glow;
        [SerializeField] private SpriteRenderer backdrop;
        [SerializeField] private Sprite[] flames;
        [SerializeField] private DialogueSpeaker rabbit;
        private Camera view;
        private float clock;

        private void Start() => view = Camera.main;

        private void LateUpdate()
        {
            // Keep the fire alive while the dialogue system pauses physics.
            if (GameManager.instance.currentGameState != GameManager.GameState.PAUSE_MENU)
                clock += Time.unscaledDeltaTime;

            fire.sprite = flames[(int)(clock * 10) % flames.Length];
            bunny.sprite = rabbit.frames[(int)(clock * rabbit.framesPerSecond) % rabbit.frames.Length];
            float flicker = Mathf.PerlinNoise(clock * 8f, 4.1f);
            glow.color = new Color(1f, 1f, 1f, 0.65f + flicker * 0.35f);
            glow.transform.localScale = Vector3.one * (1.3f + 0.32f * flicker);

            if (!view) return;
            Vector3 p = view.transform.position;
            Vector2 size = backdrop.sprite.bounds.size;
            float scale = Mathf.Max((view.orthographicSize * view.aspect * 2f + 9f) / size.x,
                (view.orthographicSize * 2f + 13f) / size.y);
            backdrop.transform.localScale = Vector3.one * scale;
            backdrop.transform.position = new Vector3(p.x * 0.82f, p.y * 0.86f + 4f, 2f);
        }
    }
}
