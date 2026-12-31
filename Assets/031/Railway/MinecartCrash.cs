using System.Collections;
using UnityEngine;
using UnityStandardAssets._2D;

namespace Game031
{
    [DefaultExecutionOrder(40)]
    public sealed class MinecartCrash : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] Transform cart;
        [SerializeField] Transform[] wheels;
        [SerializeField] SpriteRenderer passenger;
        [SerializeField] Sprite[] poses;
        [SerializeField] Transform fence;
        [SerializeField] Transform landing;
        [SerializeField, Min(1)] float speed = 8.5f;

        IEnumerator Start()
        {
            var body = player.GetComponent<Rigidbody2D>();
            var fox = player.GetComponent<SpriteRenderer>();
            var animator = player.GetComponent<Animator>();
            var camera = Camera.main.GetComponent<CameraFollow>();
            // A return to the lower ledge must not replay the crash.
            if (body.position.x < fence.position.x)
            {
                cart.position = fence.position + Vector3.right * .95f - Vector3.up * .32f;
                foreach (var wheel in wheels) wheel.gameObject.SetActive(false);
                yield break;
            }
            player.LockMovement();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;
            passenger.enabled = true;
            passenger.flipX = true;
            fox.forceRenderingOff = true;
            camera.LookAhead = -3;
            camera.SnapToPlayer();
            var step = new WaitForFixedUpdate();
            Vector3 origin = cart.position;
            const float touchdown = 11.5f;
            float x = touchdown;
            float stop = fence.position.x + .95f;
            while (SceneTravel.Loading) yield return null;
            // The crater rim hides the cart until it clears the opening.
            for (float elapsed = 0; elapsed < .94f; elapsed += Time.fixedDeltaTime)
            {
                float t = elapsed / .94f;
                float px = Mathf.Lerp(origin.x, touchdown, t * t);
                float py = Mathf.Lerp(origin.y, Height(touchdown), t) + 18 * t * (1 - t);
                float pitch = Mathf.Lerp(-16, 45, Mathf.SmoothStep(0, 1, t));
                cart.SetPositionAndRotation(new Vector3(px, py), Quaternion.Euler(0, 0, pitch));
                body.MovePosition(new Vector2(px, Mathf.Max(9, py + 1)));
                yield return step;
            }
            while (x > stop)
            {
                x = Mathf.MoveTowards(x, stop, speed * Time.fixedDeltaTime);
                float y = Height(x) + Hop(x, 10.7f, 8.6f, .52f) + Hop(x, 7.8f, 5.7f, .34f);
                float angle = Mathf.Atan(Height(x + .5f) - Height(x - .5f)) * Mathf.Rad2Deg;
                cart.SetPositionAndRotation(new Vector3(x, y), Quaternion.Euler(0, 0, angle));
                foreach (var wheel in wheels) wheel.Rotate(0, 0, speed * Time.fixedDeltaTime * Mathf.Rad2Deg / .25f);
                body.MovePosition(new Vector2(x, y + 1));
                yield return step;
            }

            passenger.enabled = false;
            animator.enabled = false;
            fox.flipX = true;
            fox.forceRenderingOff = false;
            if (camera.TryGetComponent(out CameraShake shake)) shake.Shake(.19f);
            foreach (var wheel in wheels) StartCoroutine(ThrowWheel(wheel));
            Vector3 impact = cart.position;
            Vector2 start = cart.position + Vector3.up * 1.88f;
            Vector2 end = landing.position;
            for (float elapsed = 0; elapsed < .96f; elapsed += Time.fixedDeltaTime)
            {
                float t = elapsed / .96f;
                camera.LookAhead = -3 * (1 - t);
                fox.sprite = poses[t < .35f ? 0 : 1];
                body.MovePosition(Vector2.Lerp(start, end, t) + Vector2.up * (10 * t * (1 - t)));
                cart.rotation = Quaternion.Euler(0, 0, 18 * Mathf.Sin(t * 19) * Mathf.Exp(-6 * t));
                cart.position = impact - Vector3.up * (.32f * Mathf.Clamp01(elapsed * 7));
                yield return step;
            }
            camera.LookAhead = 0;
            cart.rotation = Quaternion.identity;
            body.bodyType = RigidbodyType2D.Dynamic;
            animator.enabled = true;
            player.PlaceAtCamp(end);
            player.FinishRest();
        }

        static float Height(float x) => 2 + Mathf.Clamp(x - 6, 0, 6);

        static float Hop(float x, float from, float to, float height)
        {
            float t = Mathf.InverseLerp(from, to, x);
            return 4 * height * t * (1 - t);
        }

        IEnumerator ThrowWheel(Transform wheel)
        {
            bool left = wheel.localPosition.x < 0;
            wheel.SetParent(null, true);
            var sprite = wheel.GetComponent<SpriteRenderer>();
            sprite.sortingLayerName = "Foreground";
            sprite.sortingOrder = 7;
            float floor = (left ? landing.position.y - .99f : fence.position.y) + .22f;
            float vx = left ? -6.7f : 1.25f;
            float vy = left ? 10 : 8;
            while (true)
            {
                float dt = Time.deltaTime;
                vy -= 26 * dt;
                Vector3 p = wheel.position + new Vector3(vx, vy) * dt;
                if (p.y <= floor && vy < 0)
                {
                    p.y = floor;
                    vy *= -.33f;
                    vx *= .45f;
                    if (vy < .7f) { wheel.position = p; yield break; }
                }
                wheel.position = p;
                wheel.Rotate(0, 0, -vx * dt * Mathf.Rad2Deg / .22f);
                yield return null;
            }
        }
    }
}
