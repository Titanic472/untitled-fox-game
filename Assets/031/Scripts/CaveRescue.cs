using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityStandardAssets._2D;

namespace Game031
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class CaveRescue : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField] private Transform restingSpot;
        [SerializeField] private BoxCollider2D rabbitInteraction;
        [SerializeField] private AudioClip heartbeat;
        [SerializeField] private Sprite[] lying;
        [SerializeField] private DialogueSpeaker stranger;
        [SerializeField] private DialogueSpeaker rabbit;
        [SerializeField] private string[] whispers = { "żyjesz?", "obudź sie", "wstawaj" };
        [SerializeField] private bool enableHarryEasterEgg = true;
        [SerializeField] private string[] encounter = {
            "Cudem przeżyłeś ten upadek! Znalazłem cie na dnie jaskini.",
            "Odpocznij chwile przy ogniu. Musisz nabrać sił, zanim ruszysz dalej."
        };

        [Header("Shaft daylight")]
        [SerializeField, Range(0f, 1f)] private float daylightIntensity = 0.16f;
        [Tooltip("Distance below the fall entrance where daylight disappears, in world units.")]
        [SerializeField, Min(1f)] private float daylightDepth = 16f;

        private GameManager game;
        private UIManager hiddenHud;
        private SpriteRenderer pose;
        private AudioSource pulse;
        private RawImage edges, curtain;
        private Canvas overlay;
        private Texture2D gradient;
        private SpriteRenderer daylight;
        private Sprite beamSprite;
        private Texture2D rays;
        private readonly float[] samples = new float[1024];
        private float envelope;
        private bool triggered;
        private bool paused;

        private void Start()
        {
            game = GameManager.instance;
            // Do not replay the rescue on a later return to the camp checkpoint.
            if (player.transform.position.y < transform.position.y + 3f)
            {
                rabbitInteraction.enabled = true;
                GetComponent<BoxCollider2D>().enabled = false;
                return;
            }
            player.LockMovement();
            overlay = new GameObject("Rescue fade", typeof(Canvas)).GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 50;
            CreateDaylight(player.transform.position);
            pulse = gameObject.AddComponent<AudioSource>();
            pulse.clip = heartbeat;
            pulse.loop = true;
            pulse.spatialBlend = 0f;
            heartbeat.LoadAudioData();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (triggered || !pulse || other.gameObject != player.gameObject) return;
            triggered = true;
            StartCoroutine(Rescue());
        }

        private void Update()
        {
            bool pause = game.currentGameState == GameManager.GameState.PAUSE_MENU;
            if (overlay) overlay.enabled = !pause;
            if (daylight) ApplyDaylightSettings();
            if (!pose) return;
            pose.sprite = lying[(int)(Time.time * 2.4f) % lying.Length];
            if (!edges) return;
            if (pause != paused)
            {
                if (pause) pulse.Pause();
                else pulse.UnPause();
                paused = pause;
            }
            if (pause || !pulse.isPlaying) return;
            // Measure the playing sound rather than assuming a fixed BPM.
            pulse.GetOutputData(samples, 0);
            float peak = 0f;
            foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
            envelope = Mathf.Max(Mathf.Clamp01(peak * 3f), envelope - 3.8f * Time.deltaTime);
            edges.color = new Color(0.65f, 0.015f, 0.06f, 0.16f + 0.62f * envelope);
        }

        private IEnumerator Rescue()
        {
            RemoveDaylight();
            GetComponent<BoxCollider2D>().enabled = false;
            var body = player.GetComponent<Rigidbody2D>();
            var animator = player.GetComponent<Animator>();
            var normal = player.GetComponent<SpriteRenderer>();
            player.enabled = false;
            animator.enabled = false;
            normal.enabled = false;
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            float floor = GetComponent<BoxCollider2D>().offset.y + transform.position.y;
            pose = new GameObject("Breathing").AddComponent<SpriteRenderer>();
            pose.transform.SetParent(transform);
            pose.transform.position = new Vector3(body.position.x, floor + 0.5f, 0);
            pose.sortingLayerID = normal.sortingLayerID;
            pose.sprite = lying[0];
            game.AddLives(1 - game.Health);
            CreateVignette();
            pulse.volume = game.globalSFXVolume;
            Camera.main.GetComponent<CameraShake>()?.Shake(0.12f);
            const float impactDuration = 0.9f;
            for (float t = 0; t < impactDuration; t += Time.deltaTime)
            {
                float strength = Mathf.SmoothStep(0.98f, 0.16f, t / impactDuration);
                edges.color = new Color(0.88f, 0.015f, 0.04f, strength);
                yield return null;
            }
            pulse.Play();
            yield return Fade(Color.black, 4.4f, true);
            // Dialogue briefly returns to gameplay between the dream and the camp.
            hiddenHud = game.GetComponent<UIManager>();
            hiddenHud.SetHudHidden(true);
            pulse.Stop();
            Destroy(edges.gameObject);
            edges = null;
            yield return new WaitForSeconds(0.5f);
            yield return Speak(stranger, whispers);
            if (enableHarryEasterEgg)
            {
                yield return Fade(Color.white, 1.15f);
                yield return new WaitForSeconds(0.35f);
                yield return Speak(new[]
                {
                    new DialogueLine { text = "Gdzie ja jestem? Kim jestem?" },
                    new DialogueLine { speaker = stranger, text = "Jesteś czarodziejem, Harry" },
                    new DialogueLine { text = "Kim jestem?" },
                    new DialogueLine { speaker = stranger, text = "Nie wygłupiaj sie, wstawaj bo i tak długo leżysz" }
                });
            }

            var position = restingSpot.position;
            pose.transform.position = position + Vector3.up * 0.5f;
            player.PlaceAtCamp((Vector2)position + Vector2.up * 0.925f);
            Camera.main.GetComponent<CameraFollow>().SnapToPlayer();
            Color clear = curtain.color;
            clear.a = 0f;
            yield return Fade(clear, 1.5f);
            Destroy(overlay.gameObject);
            yield return new WaitForSeconds(0.6f);
            yield return Speak(rabbit, encounter);
            RestoreHud();
            while (game.Health < game.FullHealth)
            {
                yield return new WaitForSeconds(1.05f);
                game.AddLives(1);
            }
            yield return new WaitForSeconds(0.7f);
            Destroy(pose.gameObject);
            body.simulated = true;
            normal.flipX = false;
            normal.enabled = true;
            animator.enabled = true;
            animator.SetBool("isPanicking", false);
            player.enabled = true;
            player.FinishRest();
            // Sample the first crouch frame before the lying sprite disappears.
            animator.Update(0f);
            while (player.IsMovementLocked) yield return null;
            rabbitInteraction.enabled = true;
            enabled = false;
        }

        private IEnumerator Speak(DialogueSpeaker speaker, string[] text)
        {
            var lines = new DialogueLine[text.Length];
            for (int i = 0; i < text.Length; i++)
                lines[i] = new DialogueLine { speaker = speaker, text = text[i] };
            return Speak(lines);
        }

        private IEnumerator Speak(DialogueLine[] lines)
        {
            game.GetComponent<DialogueManager>().Play(lines);
            while (game.currentGameState != GameManager.GameState.GAME) yield return null;
        }

        private IEnumerator Fade(Color target, float seconds, bool fadeHeartbeat = false)
        {
            Color start = curtain.color;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float a = Mathf.SmoothStep(0f, 1f, t / seconds);
                curtain.color = Color.Lerp(start, target, a);
                if (fadeHeartbeat) pulse.volume = game.globalSFXVolume * (1f - a * a);
                yield return null;
            }
            curtain.color = target;
        }

        private const float AboveEntrance = 12f;

        private void ApplyDaylightSettings()
        {
            daylight.color = new Color(1f, 0.94f, 0.76f, daylightIntensity);
            daylight.transform.localScale = new Vector3(24f, AboveEntrance + daylightDepth, 1f);
        }

        private void CreateDaylight(Vector3 entrance)
        {
            // Draw behind the actual terrain so even angled tiles mask the light.
            daylight = new GameObject("Light from the shaft").AddComponent<SpriteRenderer>();
            daylight.sortingLayerName = "Background";
            daylight.sortingOrder = 0;
            daylight.transform.position = new Vector3(entrance.x, entrance.y + AboveEntrance, 0f);
            ApplyDaylightSettings();
            const int size = 128;
            rays = new Texture2D(size, size, TextureFormat.RGBA32, false);
            rays.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float depth = 1f - y / (size - 1f);
                float offset = x / (size - 1f) - 0.5f + depth * 0.03f;
                float beam = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(offset) * 2f);
                float streaks = 0.86f + 0.14f * Mathf.Cos(offset * 64f / (0.65f + depth));
                float falloff = 1f - Mathf.SmoothStep(0f, 1f, depth);
                rays.SetPixel(x, y, new Color(1, 1, 1, beam * streaks * falloff));
            }
            rays.Apply(false);
            beamSprite = Sprite.Create(rays, new Rect(0, 0, size, size), new Vector2(0.5f, 1f),
                size, 0, SpriteMeshType.FullRect);
            daylight.sprite = beamSprite;
        }

        private void RemoveDaylight()
        {
            if (daylight) Destroy(daylight.gameObject);
            if (beamSprite) Destroy(beamSprite);
            if (rays) Destroy(rays);
            daylight = null;
            beamSprite = null;
            rays = null;
        }

        private void CreateVignette()
        {
            // Normalized coordinates keep the clear oval centered at any aspect ratio.
            const int size = 256;
            gradient = new Texture2D(size, size, TextureFormat.RGBA32, false);
            gradient.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = 2f * x / (size - 1) - 1f;
                float dy = 2f * y / (size - 1) - 1f;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.49f, 1.15f, radius));
                pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
            }
            gradient.SetPixels32(pixels);
            gradient.Apply(false, true);
            edges = Layer(overlay, "Heartbeat");
            edges.texture = gradient;
            curtain = Layer(overlay, "Blackout");
        }

        private static RawImage Layer(Canvas parent, string label)
        {
            var image = new GameObject(label, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent.transform, false);
            image.raycastTarget = false;
            image.color = Color.clear;
            image.rectTransform.anchorMin = Vector2.zero;
            image.rectTransform.anchorMax = Vector2.one;
            image.rectTransform.sizeDelta = Vector2.zero;
            return image;
        }

        private void RestoreHud()
        {
            if (hiddenHud) hiddenHud.SetHudHidden(false);
            hiddenHud = null;
        }

        private void OnDestroy()
        {
            RestoreHud();
            RemoveDaylight();
            if (overlay) Destroy(overlay.gameObject);
            if (gradient) Destroy(gradient);
        }
    }
}
