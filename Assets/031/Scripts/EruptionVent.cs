using UnityEngine;

namespace Game031
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class EruptionVent : MonoBehaviour
    {
        private enum Fluid { Water, Lava }
        private enum StreamStyle { Ribbons, LooseParticles }
        // Avoid adding a whole physics tick for rounding at a phase boundary.
        private const float TimeTolerance = 0.00001f;

        [SerializeField] private Fluid fluid;
        [SerializeField] private StreamStyle streamStyle = StreamStyle.LooseParticles;
        [SerializeField] private ParticleSystem stream;

        [SerializeField] private AudioClip eruptionSound;
        [SerializeField, Range(0f, 1f)] private float eruptionVolume = 0.9f;
        [SerializeField] private AudioClip flowSound;
        private AudioSource eruptionSource;
        private AmbientLoop flow;

        [Header("Eruption")]
        [Tooltip("Length from the mouth along local +Y, in tiles at unit scale.")]
        [SerializeField, Min(0.01f)] private float range = 5f;
        [Tooltip("Active seconds including rise, excluding lingering droplets.")]
        [SerializeField, Min(0.01f)] private float duration = 1.8f;
        [Tooltip("Seconds to reach full length. Zero gives an instant jet.")]
        [SerializeField, Min(0f)] private float riseTime;
        [Tooltip("Remaining particle lifetime after shutoff, randomized by ±30%. Zero clears the jet immediately.")]
        [SerializeField, Min(0f)] private float fallTime;
        [Tooltip("Seconds from the end of one eruption until the next.")]
        [SerializeField, Min(0f)] private float cooldown = 2.4f;
        [Tooltip("Time until the first automatic eruption. Erupt() ignores the wait.")]
        [SerializeField, Min(0f)] private float initialDelay = 1f;
        [Tooltip("Disable for manual eruptions only.")]
        [SerializeField] private bool automatic = true;

        [Header("Water")]
        [Tooltip("Launch speed at the mouth in units per second. It drops toward the tip.")]
        [SerializeField, Min(0f)] private float pushPower = 23f;

        [Header("Mouth")]
        [SerializeField] private float mouthY = 0.3125f;
        [SerializeField, Min(0.01f)] private float width = 0.5f;
        [SerializeField] private bool drawGizmo = true;

        [Header("Optional lift")]
        [Tooltip("Child platform with its pivot at the bottom of the slab.")]
        [SerializeField] private Transform platform;
        [Tooltip("Extra time to lower the platform before cooldown starts.")]
        [SerializeField, Min(0.1f)] private float descentTime = 1.6f;

        private BoxCollider2D hitbox;
        internal Vector2 Mouth => transform.TransformPoint(Vector3.up * mouthY);
        internal Vector2 StreamTip => transform.TransformPoint(Vector3.up *
            (mouthY + (hitbox.enabled ? hitbox.size.y : 0f)));
        private VentParticles particles;
        private float wait;
        private float elapsed;
        private bool active;
        private bool pressureRising;

        private void Awake()
        {
            hitbox = GetComponent<BoxCollider2D>();
            hitbox.isTrigger = true;
            hitbox.enabled = false;
            if (!stream)
            {
                Debug.LogError("Assign the vent's particle system to Stream.", this);
                enabled = false;
                return;
            }
            particles = new VentParticles(stream, fluid == Fluid.Lava);
        }

        private void OnEnable()
        {
            wait = initialDelay;
            if (automatic && wait <= 0f) Erupt();
        }

        private void OnDisable()
        {
            if (eruptionSource) eruptionSource.Stop();
            active = false;
            if (platform) platform.localPosition = Vector3.up * mouthY;
            if (hitbox) hitbox.enabled = false;
            if (stream) stream.Clear();
            particles?.ClearSpray();
        }

        private void OnValidate()
        {
            riseTime = Mathf.Clamp(riseTime, 0f, duration);
        }

        [ContextMenu("Erupt (Play Mode)")]
        public void Erupt()
        {
            if (!Application.IsPlaying(gameObject) || !isActiveAndEnabled || particles == null) return;
            if (platform && active) return;
            if (cooldown > 0 && eruptionSound)
            {
                if (!eruptionSource) eruptionSource = gameObject.AddComponent<AudioSource>();
                eruptionSource.clip = eruptionSound;
                eruptionSource.volume = VentVolume();
                eruptionSource.Play();
            }
            active = true;
            pressureRising = riseTime > 0f;
            elapsed = 0f;
            SetLength(riseTime > 0f ? 0f : range);
        }

        private float VentVolume()
        {
            var camera = Camera.main;
            Vector2 origin = Mouth;
            if (active && fluid == Fluid.Water && camera)
                origin.y = Mathf.Clamp(camera.transform.position.y, origin.y, StreamTip.y);
            float distance = camera ? Vector2.Distance(origin, camera.transform.position) : 0f;
            float sfx = GameManager.instance ? GameManager.instance.globalSFXVolume : 1f;
            return eruptionVolume * sfx * (1f - Mathf.InverseLerp(4f, 18f, distance));
        }

        private void Update()
        {
            if (!active && (!eruptionSource || !eruptionSource.isPlaying)) return;

            float volume = VentVolume();
            // Equal-power crossfade: the shared loop has an independent playback phase.
            float age = elapsed + Mathf.Clamp(Time.time - Time.fixedTime, 0f, Time.fixedDeltaTime);
            float blend = cooldown > 0 && eruptionSound && flowSound
                ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.87f, 1.29f, age)) : 1f;
            float angle = blend * Mathf.PI * 0.5f;
            if (eruptionSource && eruptionSource.isPlaying)
            {
                float target = active && cooldown > 0 && Time.timeScale > 0
                    ? volume * (flowSound ? Mathf.Max(0f, Mathf.Cos(angle)) : 1f) : 0f;
                eruptionSource.volume = Mathf.MoveTowards(eruptionSource.volume, target, 12f * Time.unscaledDeltaTime);
                if (eruptionSource.volume == 0 && (!active || blend >= 1f && flowSound)) eruptionSource.Stop();
            }
            if (active) RequestFlow(volume * Mathf.Sin(angle));
        }

        internal void RumbleSound(float strength) => RequestFlow(VentVolume() * Mathf.Clamp01(strength));

        private void RequestFlow(float volume)
        {
            if (!flowSound || volume <= 0) return;
            if (!flow) flow = AmbientLoop.ForScene(gameObject.scene, flowSound);
            flow.RequestVolume(volume);
        }

        private void FixedUpdate()
        {
            if (!active)
            {
                if (!automatic) return;
                wait -= Time.fixedDeltaTime;
                if (wait <= TimeTolerance) Erupt();
                else if (wait <= 0.45f) particles.Warn(mouthY, width, wait);
                return;
            }

            // Even when riseTime equals duration, let the full tip participate
            // in at least one physics step before switching the trigger off.
            bool reachedTip = elapsed + TimeTolerance >= riseTime;
            pressureRising = !reachedTip;
            elapsed += Time.fixedDeltaTime;
            if (elapsed + TimeTolerance >= duration && reachedTip)
            {
                if (platform && elapsed < duration + descentTime - TimeTolerance)
                {
                    SetLength(Mathf.SmoothStep(range, 0f, (elapsed - duration) / descentTime));
                    return;
                }
                active = false;
                if (platform) platform.localPosition = Vector3.up * mouthY;
                hitbox.enabled = false;
                particles.Release(fallTime);
                stream.Clear(false);
                // A manual eruption must not consume a pending long initial delay.
                wait = Mathf.Max(wait, cooldown);
                if (automatic && wait <= 0f) Erupt();
                return;
            }

            float fraction = elapsed + TimeTolerance >= riseTime ? 1f : elapsed / riseTime;
            SetLength(platform ? Mathf.SmoothStep(0f, range, fraction) : range * fraction);
        }

        private void SetLength(float length)
        {
            if (platform) platform.localPosition = Vector3.up * (mouthY + length);
            if (length <= 0f)
            {
                hitbox.enabled = false;
                stream.Clear(false);
                return;
            }
            Vector2 size = new Vector2(width, length);
            Vector2 center = Vector2.up * (mouthY + length * 0.5f);
            if (!hitbox.size.Equals(size)) hitbox.size = size;
            if (!hitbox.offset.Equals(center)) hitbox.offset = center;
            if (!hitbox.enabled) hitbox.enabled = true;
            particles.Draw(mouthY, width, length, elapsed, streamStyle == StreamStyle.LooseParticles);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!active || !other.TryGetComponent(out PlayerController player)) return;
            if (fluid == Fluid.Lava)
            {
                player.TakeDamageWithReset();
                return;
            }

            Push(other, player);
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            // Track rising pressure only while the player is still inside the jet.
            if (active && pressureRising && fluid == Fluid.Water &&
                other.TryGetComponent(out PlayerController player))
                Push(other, player);
        }

        private void Push(Collider2D other, PlayerController player)
        {
            if (pushPower <= 0f) return;
            // Measure the near side of the player's hitbox along the rotated stream.
            Vector2 axis = transform.TransformVector(Vector2.up);
            Vector2 direction = axis.normalized;
            Vector2 mouth = transform.TransformPoint(Vector3.up * mouthY);
            Bounds bounds = other.bounds;
            float radius = Mathf.Abs(direction.x) * bounds.extents.x +
                           Mathf.Abs(direction.y) * bounds.extents.y;
            float distance = Vector2.Dot((Vector2)bounds.center - mouth, direction) - radius;
            float pressure = hitbox.size.y / range;
            float fraction = Mathf.InverseLerp(0f, hitbox.size.y * axis.magnitude, distance);
            float speed = pushPower * pressure * Mathf.Lerp(1f, 0.35f, fraction);
            player.LaunchFromWater(direction * speed);
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmo || !enabled) return;
            bool live = Application.IsPlaying(gameObject);
            if (live && (!hitbox || !hitbox.enabled)) return;
            Vector2 size = live ? hitbox.size : new Vector2(width, range);
            Vector2 center = live ? hitbox.offset : Vector2.up * (mouthY + range * 0.5f);
            var matrix = Gizmos.matrix;
            Color color = Gizmos.color;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = fluid == Fluid.Lava ? new Color(1f, 0.12f, 0.06f, 0.9f)
                                               : new Color(0.06f, 0.52f, 1f, 0.9f);
            Gizmos.DrawWireCube(center, new Vector3(size.x, size.y, 0.01f));
            Gizmos.matrix = matrix;
            Gizmos.color = color;
        }
    }
}
