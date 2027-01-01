using Game031;
using UnityEngine.Rendering.Universal;
using UnityEngine;

namespace UnityStandardAssets._2D
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraFollow : MonoBehaviour
    {
        [SerializeField] private PlayerController player;
        [SerializeField, Min(0.01f)] private float horizontalTime = 0.14f;
        [SerializeField, Min(0.01f)] private float verticalTime = 0.36f;
        [SerializeField, Min(1f)] private float verticalSpeed = 9f;
        [SerializeField, Min(0f)] private float landingDelay = 0.08f;
        [SerializeField, Min(0f)] private float verticalDeadZone = 0.18f;
        [SerializeField, Min(0f)] private float riseThreshold = 3.25f;
        [SerializeField, Min(0f)] private float fallThreshold = 1.5f;
        [SerializeField] private float verticalOffset = -1.5f;

        [Tooltip("Fraction of each screen edge where the camera starts catching up.")]
        [SerializeField, Range(0.05f, 0.4f)] private float edgeMargin = 0.22f;
        [SerializeField, Min(1f)] private float edgeSpeedMultiplier = 4f;

        [Tooltip("Outer boundary of the visible world. Edit the outline in Scene view.")]
        [SerializeField] private Vector2[] limits;

        private Camera view;
        private PixelPerfectCamera pixelCamera;
        private CameraBounds bounds;
        private Vector2 lastSize;
        private int lastPixelHeight;
        private Vector2 velocity;
        internal float LookAhead { get; set; }

        private void OnValidate() => bounds = null;

        private float heightAnchor;
        private float groundedTime;
        internal Transform RoomFocus { get; set; }

        private void Start()
        {
            // Keep the prefab self-contained without inheriting motion from its player.
            transform.SetParent(null, true);
            view = GetComponent<Camera>();
            pixelCamera = GetComponent<PixelPerfectCamera>();
            UpdateBounds();
            SnapToPlayer();
        }

        internal void SnapToPlayer()
        {
            // Awake has already placed the body at the selected scene entrance.
            Vector2 position = player.GetComponent<Rigidbody2D>().position;
            heightAnchor = position.y;
            velocity = Vector2.zero;
            SetPosition(Confine(position + new Vector2(LookAhead, verticalOffset)));
        }

        private void LateUpdate()
        {
            UpdateBounds();
            if (!player || Time.deltaTime <= 0f)
                return;

            Vector2 position = player.transform.position;
            // Ignore momentary contacts at tile edges and small platform vibrations.
            groundedTime = player.IsGrounded ? groundedTime + Time.deltaTime : 0f;
            if (player.IsGrounded && groundedTime >= landingDelay)
            {
                if (Mathf.Abs(position.y - heightAnchor) > verticalDeadZone)
                    heightAnchor = position.y;
            }
            else
            {
                heightAnchor = Mathf.Clamp(heightAnchor, position.y - riseThreshold,
                    position.y + fallThreshold);
            }

            Vector2 current = transform.position;
            float halfHeight = view.orthographicSize;
            float horizontalBoost = EdgeBoost(position.x - current.x, halfHeight * view.aspect);
            float verticalBoost = EdgeBoost(position.y - current.y, halfHeight);

            // The jump dead zone must not hold the target outside the safe area.
            float safeHeight = halfHeight * (1f - 2f * edgeMargin);
            float targetY = Mathf.Clamp(heightAnchor + verticalOffset,
                position.y - safeHeight, position.y + safeHeight);
            Vector2 target = new Vector2(position.x + LookAhead, targetY);
            if (RoomFocus)
            {
                // Frame the exhibit while keeping the player and the floor on screen.
                Vector2 margin = new Vector2(halfHeight * view.aspect, halfHeight) - Vector2.one * 1.5f;
                margin = Vector2.Max(margin, Vector2.zero);
                target = Vector2.Max(position - margin, Vector2.Min(position + margin, RoomFocus.position));
            }
            target = Confine(target);
            Vector2 next = new Vector2(
                Mathf.SmoothDamp(current.x, target.x, ref velocity.x, horizontalTime / horizontalBoost),
                Mathf.SmoothDamp(current.y, target.y, ref velocity.y,
                    verticalTime / verticalBoost, verticalSpeed * verticalBoost));
            Vector2 limited = Confine(next);
            if (!Mathf.Approximately(limited.y, next.y))
                velocity.y = 0f;
            SetPosition(limited);
        }

        private float EdgeBoost(float offset, float halfSize)
        {
            float distance = Mathf.Abs(offset) / halfSize;
            float t = Mathf.InverseLerp(1f - 2f * edgeMargin, 1f, distance);
            return Mathf.SmoothStep(1f, edgeSpeedMultiplier, t);
        }

        private void SetPosition(Vector2 position)
        {
            transform.position = new Vector3(position.x, position.y, transform.position.z);
        }

        private Vector2 Confine(Vector2 point) => bounds?.Confine(point) ?? point;

        private void UpdateBounds()
        {
            if (limits == null || limits.Length < 3)
            {
                bounds = null;
                return;
            }

            bool pixelPerfect = pixelCamera && pixelCamera.isActiveAndEnabled;
            float height = pixelPerfect ? pixelCamera.orthographicSize : view.orthographicSize;
            Vector2 size = new Vector2(height * view.aspect, height);
            if (bounds != null && size == lastSize && view.pixelHeight == lastPixelHeight) return;
            lastPixelHeight = view.pixelHeight;
            lastSize = size;

            // Reserve half a display pixel for URP's final camera position rounding.
            float fittedHeight = height;
            float pixels = Mathf.Max(1, view.pixelHeight);
            float unitHeight = pixelPerfect ? pixels / (2f * pixelCamera.assetsPPU) : 0f;
            int zoom = pixelPerfect ? Mathf.Max(1, Mathf.RoundToInt(unitHeight / height)) : 1;
            for (int i = 0; i < 16; i++)
            {
                float padding = pixelPerfect ? fittedHeight / pixels : 0f;
                Vector2 half = new Vector2(view.aspect, 1f) * fittedHeight;
                bounds = new CameraBounds(limits, half + Vector2.one * padding);
                if (bounds.Fits) break;
                // Increase zoom one integer step at a time to preserve pixel alignment.
                fittedHeight = pixelPerfect ? unitHeight / ++zoom : fittedHeight * 0.8f;
            }
            if (!bounds.Fits)
            {
                Debug.LogWarning("Camera outline has no usable interior. Check its vertices.", this);
                return;
            }

            if (pixelPerfect)
                pixelCamera.CorrectCinemachineOrthoSize(fittedHeight);
            view.orthographicSize = fittedHeight;
        }
    }
}
