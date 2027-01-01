// Batorski, Budzyński
using System.Collections;
using UnityEngine;
using UnityStandardAssets._2D;

namespace Game031
{
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(PlayerInteraction))]
    [RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField, Range(0.01f, 15f)] private float moveSpeed = 7.5f;
        [SerializeField, Min(1f)] private float maxFallSpeed = 14f;
        [SerializeField] private LayerMask groundLayer;
        [SerializeField, Min(0.01f)] private float groundCheckDepth = 0.06f;

        [Header("Jump")]
        [SerializeField, Range(0.01f, 20f)] private float jumpForce = 16.67f;
        [SerializeField, Range(0f, 0.5f)] private float coyoteTime = 0.15f;
        [SerializeField, Range(0f, 0.5f)] private float jumpBufferTime = 0.12f;
        [SerializeField, Range(0.1f, 1f)] private float jumpCut = 0.5f;

        private readonly PlayerJump jump = new PlayerJump();
        private readonly Collider2D[] groundHits = new Collider2D[1];
        private readonly RaycastHit2D[] checkpointHits = new RaycastHit2D[1];
        private ContactFilter2D groundFilter;
        private Rigidbody2D body;
        private BoxCollider2D hitbox;
        private Animator animator;
        private SpriteRenderer sprite;
        // Session state survives scene replacement without keeping the player or camera alive.
        private static ReturnPoint respawnPoint;
        private ReturnPoint damageResetPoint;
        private static ReturnPoint pendingReturn;
        private ReturnPoint sceneStart;

        private sealed class ReturnPoint
        {
            public readonly string ScenePath;
            private readonly Transform marker;
            private readonly Vector2 savedPosition;
            private readonly Vector3 localOffset;

            public ReturnPoint(Transform source, Vector2 position, bool follow = false)
            {
                ScenePath = source.gameObject.scene.path;
                savedPosition = position;
                marker = follow ? source : null;
                if (follow)
                    localOffset = source.InverseTransformPoint(new Vector3(position.x, position.y, source.position.z));
            }

            public Vector2 Position => marker ? (Vector2)marker.TransformPoint(localOffset) : savedPosition;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ClearReturnPoints()
        {
            respawnPoint = pendingReturn = null;
        }

        private enum Reaction { None, Hurt, StandUp }
        private static readonly int HurtState = Animator.StringToHash("Base Layer.Hurt");
        private static readonly int StandUpState = Animator.StringToHash("Base Layer.StandUp");
        private Reaction reaction;
        private bool movementLocked;
        private bool returning;
        internal bool Returning => returning;
        internal event System.Action<bool> Returned;
        private SceneEntrance arrival;
        private bool firstArrivalStep;
        internal bool EnteringScene { get; private set; }
        private float entryTime;
        private float entryVelocity;
        public bool IsMovementLocked => movementLocked || returning || reaction != Reaction.None || entryTime > 0f;

        private float horizontal;
        private float waterVelocityX;
        private bool jumpHeld;
        public bool IsGrounded { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            hitbox = GetComponent<BoxCollider2D>();
            animator = GetComponent<Animator>();
            sprite = GetComponent<SpriteRenderer>();
            groundFilter.SetLayerMask(groundLayer);
            groundFilter.useTriggers = false;
            var defaultStart = new ReturnPoint(transform, body.position);
            if (pendingReturn == null && SceneTravel.TryGetArrival(gameObject.scene, out arrival))
            {
                Vector2 position = arrival.transform.position;
                if (arrival.SnapToGround && TryGetGroundPoint(arrival.gameObject, out ReturnPoint ground))
                    position = ground.Position;
                ReturnTo(position);
            }
            firstArrivalStep = EnteringScene = arrival != null;
            bool fallingEntry = arrival && arrival.Mode == SceneEntrance.EntryMode.Fall;
            sceneStart = fallingEntry ? defaultStart : new ReturnPoint(transform, body.position);
            respawnPoint ??= sceneStart;
            if (pendingReturn != null && pendingReturn.ScenePath == gameObject.scene.path)
            {
                ReturnTo(pendingReturn.Position);
                pendingReturn = null;
                reaction = Reaction.StandUp;
            }
            if (!fallingEntry)
                SaveCurrentDamageResetPoint();
        }

        private void Start()
        {
            if (reaction == Reaction.StandUp)
                BeginReaction(Reaction.StandUp);
            else if (arrival)
            {
                if (arrival.Mode == SceneEntrance.EntryMode.Fall)
                {
                    animator.SetBool("isGrounded", false);
                    animator.SetFloat("jumpPlayback", 1f);
                    animator.SetBool("isPanicking", arrival.FallStyle == SceneEntrance.FallAnimation.Panic);
                }
                else if (!movementLocked && arrival.WalkVelocity != 0f)
                {
                    entryVelocity = arrival.WalkVelocity;
                    entryTime = arrival.WalkDuration;
                    sprite.flipX = entryVelocity < 0f;
                    animator.SetBool("isGrounded", true);
                    animator.SetBool("isRunning", true);
                    animator.Play("Base Layer.Run", 0, 0f);
                }
            }
        }

        public void LockMovement()
        {
            movementLocked = true;
            StopInput();
        }

        public void EnableMovement() => movementLocked = false;

        internal IEnumerator WalkLeftTo(float targetX, float speed)
        {
            LockMovement();
            sprite.flipX = true;
            var step = new WaitForFixedUpdate();
            while (!IsGrounded) yield return step;
            animator.SetBool("isRunning", true);
            while (body.position.x > targetX + .01f)
            {
                float remaining = body.position.x - targetX;
                body.linearVelocityX = -Mathf.Min(speed, remaining / Time.fixedDeltaTime);
                yield return step;
            }
            StopInput();
        }

        internal void LaunchFromWater(Vector2 velocity)
        {
            if (!isActiveAndEnabled || IsMovementLocked || SceneTravel.Loading || pendingReturn != null)
                return;

            if (Vector2.Dot(body.linearVelocity, velocity) >= velocity.sqrMagnitude)
                return;

            // Releasing Space must not cut a launch as if it were a short jump.
            jump.Reset();
            waterVelocityX = velocity.x;
            body.linearVelocity = new Vector2(horizontal * moveSpeed + velocity.x, velocity.y);
        }

        private void StopInput()
        {
            waterVelocityX = 0f;
            entryTime = 0f;
            horizontal = 0f;
            jumpHeld = false;
            jump.Reset();
            animator.SetBool("isRunning", false);
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        private void Update()
        {
            if (SceneTravel.Loading || GameManager.instance.currentGameState != GameManager.GameState.GAME)
            {
                horizontal = 0f;
                jumpHeld = false;
                jump.ClearBuffer();
                return;
            }

            if (reaction != Reaction.None)
                UpdateReaction();
            if (IsMovementLocked || pendingReturn != null)
                return;

            bool right = Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D);
            bool left = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A);
            horizontal = (right ? 1f : 0f) - (left ? 1f : 0f);
            jumpHeld = Input.GetKey(KeyCode.Space);
            if (Input.GetKeyDown(KeyCode.Space))
                jump.Queue(jumpBufferTime);

            if (horizontal != 0f)
                sprite.flipX = horizontal < 0f;
            animator.SetBool("isRunning", horizontal != 0f);
        }

        private void FixedUpdate()
        {
            if (SceneTravel.Loading || GameManager.instance.currentGameState != GameManager.GameState.GAME)
                return;

            // Trigger callbacks run after this step, including the final auto-walk step.
            EnteringScene = firstArrivalStep || entryTime > 0f;
            firstArrivalStep = false;
            float vy = body.linearVelocity.y;
            bool grounded = vy <= 0.01f && HasGroundBelow();
            if (entryTime > 0f)
            {
                body.linearVelocity = new Vector2(entryVelocity, vy);
                entryTime = Mathf.Max(0f, entryTime - Time.fixedDeltaTime);
                if (entryTime < 0.00001f)
                {
                    entryTime = 0f;
                    animator.SetBool("isRunning", false);
                }
            }
            else if (!IsMovementLocked)
            {
                vy = jump.Step(vy, grounded, jumpHeld, Time.fixedDeltaTime,
                    coyoteTime, jumpForce, jumpCut);
                // Preserve sideways jets across the controller's velocity writes.
                body.linearVelocity = new Vector2(horizontal * moveSpeed + waterVelocityX, vy);
                waterVelocityX = Mathf.MoveTowards(waterVelocityX, 0f, 36f * Time.fixedDeltaTime);
            }
            // Physics applies gravity after FixedUpdate, even when input is locked.
            float gravityStep = Physics2D.gravity.y * body.gravityScale * Time.fixedDeltaTime;
            float minVelocity = Mathf.Min(0f, -maxFallSpeed - gravityStep);
            if (body.linearVelocityY < minVelocity)
                body.linearVelocityY = minVelocity;

            IsGrounded = grounded && vy <= 0.01f;
            if (grounded && animator.GetBool("isPanicking"))
            {
                animator.SetBool("isPanicking", false);
                // A buffered jump can launch on contact without a grounded animation frame.
                if (!IsGrounded)
                    animator.Play("Base Layer.Jump", 0, 0f);
            }
            // Hold the launch pose during ascent, then let the non-looping clip finish.
            animator.SetFloat("jumpPlayback", vy > 0f ? 0f : 1f);
            animator.SetBool("isGrounded", IsGrounded);

            // Only ride the solid platform under our feet, never a side trigger.
            Transform platform = IsGrounded && groundHits[0].CompareTag("MovingPlatform")
                ? groundHits[0].transform : null;
            if (transform.parent != platform && (platform != null ||
                (transform.parent != null && transform.parent.CompareTag("MovingPlatform"))))
                transform.SetParent(platform);
        }

        private bool HasGroundBelow()
        {
            Bounds bounds = hitbox.bounds;
            Vector2 size = new Vector2(bounds.size.x * 0.95f, groundCheckDepth);
            Vector2 center = new Vector2(bounds.center.x, bounds.min.y - size.y * 0.5f);
            return Physics2D.OverlapBox(center, size, 0f, groundFilter, groundHits) > 0;
        }

        public void SetRespawnPoint(Transform marker)
        {
            if (marker)
                respawnPoint = new ReturnPoint(marker, marker.position, true);
        }

        public void SetDamageResetPoint(Transform marker)
        {
            if (marker && marker.gameObject.scene == gameObject.scene)
                damageResetPoint = new ReturnPoint(marker, marker.position, true);
        }

        public void SetRespawnPointFromTrigger(GameObject trigger)
        {
            if (TryGetGroundPoint(trigger, out ReturnPoint point))
                respawnPoint = point;
        }

        public void SetDamageResetPointFromTrigger(GameObject trigger)
        {
            if (TryGetGroundPoint(trigger, out ReturnPoint point))
                damageResetPoint = point;
        }

        private bool TryGetGroundPoint(GameObject trigger, out ReturnPoint point)
        {
            point = null;
            if (!trigger || trigger.scene != gameObject.scene)
                return false;

            Vector2 origin = trigger.transform.position;
            int count = Physics2D.Raycast(origin, Vector2.down, groundFilter, checkpointHits, Mathf.Infinity);
            if (count == 0 || checkpointHits[0].fraction == 0f)
            {
                Debug.LogWarning($"Place {trigger.name} above a solid Ground collider. Ground snapping skipped.", trigger);
                return false;
            }

            RaycastHit2D hit = checkpointHits[0];
            float feetOffset = body.position.y - hitbox.bounds.min.y;
            Vector2 position = new Vector2(origin.x, hit.point.y + feetOffset);
            // Follow the ground even when the one-shot trigger destroys itself.
            point = new ReturnPoint(hit.collider.transform, position, true);
            return true;
        }

        public void SaveCurrentRespawnPoint() => respawnPoint = new ReturnPoint(transform, body.position);
        public void SaveCurrentDamageResetPoint() => damageResetPoint = new ReturnPoint(transform, body.position);

        public void TakeDamage() => ApplyDamage(false);
        public void TakeDamageWithReset() => ApplyDamage(true);

        private void ApplyDamage(bool resetPosition)
        {
            GameManager game = GameManager.instance;
            if (returning || SceneTravel.Loading || pendingReturn != null || game.currentGameState != GameManager.GameState.GAME)
                return;

            // Falling during a hit must still return the player to safe ground.
            if (reaction == Reaction.Hurt)
            {
                if (resetPosition) StartCoroutine(DamageReturn(false));
                return;
            }
            if (reaction == Reaction.StandUp)
                return;

            bool died = !game.LoseLife();
            BeginReaction(Reaction.Hurt);
            if (resetPosition || died) StartCoroutine(DamageReturn(died));
        }

        private IEnumerator DamageReturn(bool died)
        {
            returning = true;
            var curtain = SceneTravel.CreateCurtain();
            float previousSpeed = animator.speed;
            try
            {
                // Stretch the two-frame Hurt clip over the fade without slowing ordinary hits.
                if (reaction == Reaction.Hurt) animator.speed = 0.25f;
                yield return SceneTravel.Fade(curtain, 0f, 1f, 0.8f, true);
                animator.speed = previousSpeed;
                if (died)
                {
                    var game = GameManager.instance;
                    game.GameOver();
                    curtain.gameObject.SetActive(false);
                    while (game.currentGameState == GameManager.GameState.GAME_OVER)
                        yield return null;
                    if (SceneTravel.Loading || game.currentGameState != GameManager.GameState.GAME)
                        yield break;
                    curtain.gameObject.SetActive(true);
                    TravelTo(respawnPoint, true);
                    if (pendingReturn != null) yield break;
                }
                else RestoreDamagePosition();
                // Hold the first pose until the curtain is half transparent.
                animator.speed = 0f;
                if (Camera.main && Camera.main.TryGetComponent(out CameraFollow follow))
                    follow.SnapToPlayer();
                yield return new WaitForSeconds(0.3f);
                var reveal = SceneTravel.Fade(curtain, 1f, 0f, 0.4f, true);
                while (reveal.MoveNext())
                {
                    if (curtain.color.a <= 0.5f) animator.speed = previousSpeed;
                    yield return reveal.Current;
                }
            }
            finally
            {
                returning = false;
                if (animator) animator.speed = previousSpeed;
                if (curtain) Destroy(curtain.transform.parent.gameObject);
            }
        }

        private void BeginReaction(Reaction next)
        {
            reaction = next;
            StopInput();
            animator.SetBool("isPanicking", false);
            animator.Play(next == Reaction.Hurt ? HurtState : StandUpState, 0, 0f);
        }

        private void UpdateReaction()
        {
            if (returning) return;
            // Use clip progress so pausing and editing the clips keep input in sync.
            AnimatorStateInfo state = animator.GetCurrentAnimatorStateInfo(0);
            int expected = reaction == Reaction.Hurt ? HurtState : StandUpState;
            if (state.fullPathHash != expected || state.normalizedTime < 1f)
                return;

            reaction = Reaction.None;
            animator.Play(IsGrounded ? "Base Layer.Idle" : "Base Layer.Jump", 0, 0f);
        }

        public void ReturnToDamagePoint()
        {
            if (returning || SceneTravel.Loading || pendingReturn != null) return;
            StopInput();
            StartCoroutine(DamageReturn(false));
        }

        private void RestoreDamagePosition()
        {
            ReturnTo((damageResetPoint ?? sceneStart).Position);
            Returned?.Invoke(false);
            BeginReaction(Reaction.StandUp);
        }

        public void Respawn() => TravelTo(respawnPoint);

        private void TravelTo(ReturnPoint point, bool fromBlack = false)
        {
            if (pendingReturn != null)
                return;

            if (point.ScenePath == gameObject.scene.path)
            {
                ReturnTo(point.Position);
                Returned?.Invoke(true);
                SaveCurrentDamageResetPoint();
                BeginReaction(Reaction.StandUp);
                return;
            }

            if (SceneTravel.Load(System.IO.Path.ChangeExtension(point.ScenePath, null), fromBlack: fromBlack))
            {
                pendingReturn = point;
                return;
            }

            ReturnTo(sceneStart.Position);
            BeginReaction(Reaction.StandUp);
        }

        internal void PlaceAtCamp(Vector2 position)
        {
            ReturnTo(position);
            SaveCurrentDamageResetPoint();
            SaveCurrentRespawnPoint();
        }

        internal void FinishRest()
        {
            EnableMovement();
            BeginReaction(Reaction.StandUp);
        }

        private void ReturnTo(Vector2 position)
        {
            waterVelocityX = 0f;
            transform.SetParent(null);
            body.linearVelocity = Vector2.zero;
            // Make the destination visible before the first interpolated physics frame.
            transform.position = new Vector3(position.x, position.y, transform.position.z);
            body.position = position;
            IsGrounded = false;
            jump.Reset();
            horizontal = 0f;
            jumpHeld = false;
        }
    }
}
