using UnityEngine;
using UnityStandardAssets._2D;

namespace Game031
{
    [DefaultExecutionOrder(60)]
    public sealed class MinecartLaunch : MonoBehaviour
    {
        [SerializeField] Transform trackEnd;
        [SerializeField] EruptionVent geyser;
        [SerializeField] SpriteRenderer question;
        [SerializeField] Transform exit;
        [SerializeField] Transform cart;
        [SerializeField, Range(0, .5f)] float landingDepth = .25f;
        [SerializeField, Min(.1f)] float rumbleDuration = 1.5f;

        public bool Armed { get; private set; }
        internal bool AtRest => landed && !lifting;
        bool falling, landed, lifting;
        float progress, landingTime, launchTime, rumble = -1;
        Vector2 start;
        Vector3 initialCamera;
        Camera view;
        CameraFollow follow;
        MinecartRide ride;

        void Start()
        {
            view = Camera.main;
            follow = view.GetComponent<CameraFollow>();
            ride = GetComponent<MinecartRide>();
            question.enabled = false;
        }

        public void Arm() => Armed = true;

        internal void ResetSequence(bool died)
        {
            if (!Armed) return;
            Armed = falling = landed = lifting = false;
            progress = 0;
            rumble = -1;
            question.enabled = false;
            follow.enabled = true;
        }

        internal bool Guide(Vector2 contact, float speed, float dt, out Vector2 position, out float angle)
        {
            position = contact;
            angle = 0;
            if (!Armed || contact.x + speed * dt < trackEnd.position.x) return false;
            if (!falling)
            {
                falling = true;
                start = contact;
            }
            Vector2 seat = geyser.Mouth - Vector2.up * landingDepth;
            if (!landed)
            {
                Vector2 end = seat;
                progress = Mathf.Clamp01(progress + speed * dt / Mathf.Max(.01f, end.x - start.x));
                position = new Vector2(Mathf.Lerp(start.x, end.x, progress),
                    Mathf.Lerp(start.y, end.y, progress * progress));
                angle = -22 * Mathf.Sin(progress * Mathf.PI);
                if (progress >= 1)
                {
                    landed = true;
                    initialCamera = view.transform.position;
                    landingTime = Time.time;
                    follow.enabled = false;
                }
            }
            else if (lifting)
            {
                // Ease out of the vent over the first tile of the rising jet.
                Vector2 tip = geyser.StreamTip;
                float depth = Mathf.SmoothStep(landingDepth, 0, tip.y - geyser.Mouth.y);
                position = tip - Vector2.up * depth;
            }
            else position = seat;
            return true;
        }

        public void ShowQuestion() => question.enabled = AtRest;
        public void Rumble() => rumble = Time.time;
        public void Launch()
        {
            if (!AtRest) return;
            lifting = true;
            question.enabled = false;
            launchTime = Time.time;
            geyser.Erupt();
        }

        void Update()
        {
            if (AtRest && rumble >= 0)
                geyser.RumbleSound(Mathf.SmoothStep(0f, .55f, (Time.time - rumble) / rumbleDuration));
        }

        void LateUpdate()
        {
            if (!landed) return;
            var mouth = geyser.Mouth;
            float close = Mathf.SmoothStep(0, 1, (Time.time - landingTime) / .85f);
            float open = lifting ? Mathf.SmoothStep(0, 1, (Time.time - launchTime) / 1.12f) : 0;
            float size = ride.WideSize * Mathf.Lerp(1, .52f, close * (1 - open));
            view.orthographicSize = size;
            Vector3 center = new Vector3(mouth.x, mouth.y + 1.4f, initialCamera.z);
            if (lifting)
            {
                float rise = Mathf.Max(0, cart.position.y - mouth.y);
                float fraction = Mathf.Clamp01(rise / (exit.position.y - mouth.y - 1.4f));
                center.y += rise - (size - 1.1f) * fraction * fraction;
            }
            var eye = Vector3.Lerp(initialCamera, center, close);
            if (rumble >= 0)
            {
                float strength = Mathf.Clamp01((Time.time - rumble) / rumbleDuration);
                if (lifting) strength *= 1 - open;
                eye += new Vector3(Mathf.Sin(Time.time * 83), Mathf.Cos(Time.time * 113)) * (.19f * strength * strength);
            }
            view.transform.position = eye;
            if (question.enabled)
                question.transform.position = cart.position + Vector3.up * (3 + .08f * Mathf.Sin(Time.time * 6));
        }
    }
}
