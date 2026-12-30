using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityStandardAssets._2D;

namespace Game031
{
    public sealed class MinecartRide : MonoBehaviour
    {
        [Header("Station")]
        [SerializeField] PlayerController player;
        [SerializeField] DialogueTrigger interaction;
        [SerializeField] Collider2D warning;
        [SerializeField] Transform spawn;
        [SerializeField] Transform cart;
        [SerializeField] SpriteRenderer passenger;
        [SerializeField] Transform[] wheels;
        [SerializeField] Sprite[] idle;
        [SerializeField] Sprite[] airborne;
        [Header("Ride")]
        [SerializeField, Min(1)] float speed = 7.5f;
        [SerializeField, Min(1)] float jumpSpeed = 15f;
        [SerializeField, Min(1)] float gravity = 35f;
        [SerializeField] float fallLimit = -5f;
        [SerializeField] LayerMask ground = 1 << 6;
        [SerializeField, Min(1)] float reboundSpeed = 10f;
        [Header("Camera")]
        [SerializeField, Range(1, 2f)] float rideViewScale = 1.68f;
        [SerializeField, Min(.1f)] float zoomDuration = 1f;
        Camera view;
        PixelPerfectCamera pixels;
        float stationSize, zoomProgress;
        internal float WideSize => StationSize * rideViewScale;
        float StationSize => pixels && pixels.isActiveAndEnabled ? pixels.orthographicSize : stationSize;
        readonly System.Collections.Generic.List<Collider2D> contacts = new(8);

        enum Phase { Waiting, Warning, Boarding, Riding }
        Phase phase;
        readonly PlayerJump jump = new();
        Rigidbody2D body;
        Animator animator;
        SpriteRenderer fox;
        CameraFollow follow;
        Vector2 station;
        float feet, vertical, tilt, bounce, rollout;
        bool grounded, held;

        bool Playing => !SceneTravel.Loading &&
            GameManager.instance.currentGameState == GameManager.GameState.GAME;

        void Start()
        {
            body = player.GetComponent<Rigidbody2D>();
            animator = player.GetComponent<Animator>();
            fox = player.GetComponent<SpriteRenderer>();
            view = Camera.main;
            follow = view.GetComponent<CameraFollow>();
            pixels = view.GetComponent<PixelPerfectCamera>();
            stationSize = view.orthographicSize;
            station = cart.position;
            feet = body.position.y - player.GetComponent<BoxCollider2D>().bounds.min.y;
            player.SetRespawnPoint(spawn);
            player.SetDamageResetPoint(spawn);
            interaction.Interacted += Board;
            player.Returned += Restore;
        }

        void OnDestroy()
        {
            if (player) player.Returned -= Restore;
            if (interaction) interaction.Interacted -= Board;
        }

        public void Warn()
        {
            if (phase != Phase.Waiting || !Playing || player.IsMovementLocked) return;
            phase = Phase.Warning;
            player.LockMovement();
            interaction.gameObject.SetActive(false);
            GameManager.instance.GetComponent<DialogueManager>().Play(new[]
            {
                new DialogueLine { text = "Nie chce ryzykować chodzenia po torach." }
            });
            StartCoroutine(BackAway());
        }

        IEnumerator BackAway()
        {
            yield return new WaitUntil(() => Playing);
            fox.flipX = true;
            animator.SetBool("isRunning", true);
            while (body.position.x > station.x - 1.65f)
            {
                body.linearVelocityX = -4f;
                yield return new WaitForFixedUpdate();
            }
            body.linearVelocityX = 0;
            animator.SetBool("isRunning", false);
            fox.flipX = false;
            phase = Phase.Waiting;
            interaction.gameObject.SetActive(true);
            player.EnableMovement();
        }

        void Board()
        {
            if (phase != Phase.Waiting || player.IsMovementLocked || !player.IsGrounded || !Playing) return;
            phase = Phase.Boarding;
            interaction.gameObject.SetActive(false);
            warning.gameObject.SetActive(false);
            player.LockMovement();
            fox.flipX = false;
            body.linearVelocity = Vector2.zero;
            body.bodyType = RigidbodyType2D.Kinematic;
            StartCoroutine(Leap());
        }

        IEnumerator Leap()
        {
            Vector2 start = body.position;
            Vector2 end = station + Vector2.up * 1.7f;
            animator.enabled = false;
            Sprite previous = fox.sprite;
            for (float time = 0; time < .58f; time += Time.fixedDeltaTime)
            {
                float t = time / .58f;
                fox.sprite = airborne[t < .52f ? 0 : 1];
                body.MovePosition(Vector2.Lerp(start, end, t) + Vector2.up * (7.2f * t * (1 - t)));
                yield return new WaitForFixedUpdate();
            }
            body.position = station + Vector2.up * feet;
            fox.sprite = previous;
            animator.enabled = true;
            fox.forceRenderingOff = true;
            passenger.enabled = true;
            player.SaveCurrentDamageResetPoint();
            phase = Phase.Riding;
            ResetMotion();
        }

        void ResetMotion()
        {
            grounded = true;
            vertical = tilt = 0;
            rollout = .45f;
            bounce = .16f;
            held = false;
            jump.Reset();
            cart.rotation = Quaternion.identity;
            cart.position = body.position - Vector2.up * feet;
        }

        void Restore(bool died)
        {
            if (phase == Phase.Waiting) return;
            if (!died && phase == Phase.Riding)
            {
                ResetMotion();
                return;
            }
            StopAllCoroutines();
            zoomProgress = 0;
            view.orthographicSize = StationSize;
            follow.LookAhead = 0;
            phase = Phase.Waiting;
            body.bodyType = RigidbodyType2D.Dynamic;
            animator.enabled = true;
            fox.forceRenderingOff = false;
            fox.flipX = false;
            player.EnableMovement();
            passenger.enabled = false;
            cart.SetPositionAndRotation(station, Quaternion.identity);
            warning.gameObject.SetActive(true);
            interaction.gameObject.SetActive(true);
        }

        void Update()
        {
            if (phase != Phase.Riding || player.Returning || !Playing || rollout > 0) return;
            held = Input.GetKey(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.Space)) jump.Queue(.12f);
        }

        void FixedUpdate()
        {
            if (phase != Phase.Riding || !Playing || player.Returning) return;
            float dt = Time.fixedDeltaTime;
            bounce = Mathf.Max(0, bounce - dt);
            if (rollout > 0)
            {
                rollout -= dt;
                return;
            }

            Vector2 contact = body.position - Vector2.up * feet;
            float dx = speed * dt;
            float x = contact.x + dx;
            float previousVertical = vertical;
            vertical = jump.Step(vertical, grounded, held, dt, .095f, jumpSpeed, .52f);
            bool rolling = grounded && vertical <= 0;
            vertical -= gravity * dt;
            float y = contact.y + vertical * dt;

            // Sweep across one physics step. Follow connected 45 degree rails in either
            // direction, but catch a new platform only when crossing its top from above.
            float reach = rolling ? dx + .02f : .012f;
            float ceiling = contact.y + reach;
            var hit = Physics2D.Raycast(new Vector2(x, ceiling), Vector2.down,
                Mathf.Max(0, ceiling - Mathf.Min(y, contact.y - reach)) + .005f, ground);
            grounded = vertical <= 0 && hit && hit.fraction > 0 && hit.normal.y > .6f;
            if (grounded)
            {
                if (!rolling) bounce = .14f;
                vertical = 0;
                y = hit.point.y;
            }
            // The player's walking collider is narrower and shorter than the loaded cart.
            Vector2 bottom = new Vector2(x, y);
            Vector2 up = Quaternion.Euler(0, 0, tilt) * Vector3.up;
            Physics2D.OverlapBox(bottom + up * .99f, new Vector2(1.25f, 1.94f),
                tilt, new ContactFilter2D { useTriggers = true }, contacts);
            foreach (var other in contacts)
            {
                if (!other.TryGetComponent(out RailObstacle obstacle)) continue;
                if (!obstacle.TryBreak(contact.y, previousVertical))
                {
                    player.TakeDamageWithReset();
                    return;
                }
                grounded = false;
                vertical = reboundSpeed;
                jump.Reset();
                y = contact.y;
            }
            float target = grounded ? Vector2.SignedAngle(Vector2.up, hit.normal)
                : Mathf.Clamp(vertical * 1.2f, -23, 18);
            tilt = Mathf.MoveTowards(tilt, target, 540 * dt);
            foreach (var wheel in wheels)
                wheel.Rotate(0, 0, -dx * Mathf.Rad2Deg / .25f);
            body.MovePosition(new Vector2(x, y + feet));
            if (y < fallLimit) player.TakeDamageWithReset();
        }

        void LateUpdate()
        {
            if (phase == Phase.Boarding || phase == Phase.Riding)
                zoomProgress = Mathf.MoveTowards(zoomProgress, 1, Time.deltaTime / zoomDuration);

            // Let the pixel camera handle snapping but keep the lens continuous between zoom steps.
            float blend = Mathf.SmoothStep(0, 1, zoomProgress);
            float size = Mathf.Lerp(StationSize, WideSize, blend);
            if (pixels && pixels.isActiveAndEnabled)
                pixels.CorrectCinemachineOrthoSize(size);
            view.orthographicSize = size;
            follow.LookAhead = 4 * blend;

            if (phase != Phase.Riding) return;
            Vector3 position = player.transform.position - Vector3.up * feet;
            float angle = tilt;
            // Straddle the crest instead of pivoting abruptly when the centre changes tile.
            if (grounded)
            {
                float axle = .5f * Mathf.Cos(tilt * Mathf.Deg2Rad);
                var rear = WheelContact(position, -axle);
                var front = WheelContact(position, axle);
                if (rear && front && rear.fraction > 0 && front.fraction > 0 &&
                    Mathf.Abs(front.point.y - rear.point.y) <= 2 * axle + .01f)
                {
                    position.y = (front.point.y + rear.point.y) * .5f;
                    angle = Vector2.SignedAngle(Vector2.right, front.point - rear.point);
                }
            }
            cart.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
            passenger.sprite = grounded ? idle[(int)(Time.time * 4) % idle.Length]
                : airborne[vertical > 0 ? 0 : 1];
            float bob = grounded ? .025f * Mathf.Sin(Time.time * 24) : .09f;
            passenger.transform.localPosition = new Vector3(0, 1.88f + bob - bounce, 0);
        }

        RaycastHit2D WheelContact(Vector3 center, float offset) =>
            Physics2D.Raycast(new Vector2(center.x + offset, center.y + .62f),
                Vector2.down, 1.24f, ground);
    }
}
