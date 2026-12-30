using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Game031
{
    // Place the root at the landing point, even when the ceiling is off screen.
    public sealed class RailRockfall : MonoBehaviour
    {
        [SerializeField] RailObstacle rock;
        [SerializeField, Range(1, 8)] int pebbleCount = 4;
        [SerializeField, Min(0)] float initialDelay = 1;
        [SerializeField, Min(.4f)] float cooldown = 3;
        [SerializeField, Min(0)] float warningTime = .8f;
        [SerializeField, Min(1)] float height = 6;
        [SerializeField, Min(.2f)] float fallTime = .75f;

        enum Stage { Waiting, Warning, Falling, Impact }
        Stage stage;
        float time;
        Rigidbody2D body;
        SpriteRenderer art;
        readonly List<SpriteRenderer> pieces = new();

        void Start()
        {
            body = rock.GetComponent<Rigidbody2D>();
            art = rock.GetComponent<SpriteRenderer>();
            rock.CartHit += HitCart;
            ResetCycle(initialDelay);
        }

        void OnDestroy()
        {
            if (rock) rock.CartHit -= HitCart;
        }

        void OnEnable()
        {
            if (body) ResetCycle(initialDelay);
        }

        void OnDisable()
        {
            StopAllCoroutines();
            foreach (var piece in pieces)
                if (piece) piece.enabled = false;
            if (body && rock) ResetCycle(initialDelay);
        }

        void ResetCycle(float delay)
        {
            rock.Show(false);
            stage = Stage.Waiting;
            time = delay;
        }

        public void Drop()
        {
            if (!isActiveAndEnabled || !body || stage != Stage.Waiting) return;
            stage = Stage.Warning;
            time = warningTime;
            if (warningTime > 0)
                for (int i = 0; i < pebbleCount; i++)
                    StartCoroutine(Pebble(i));
        }

        void HitCart()
        {
            rock.Shatter();
            ResetCycle(cooldown);
        }

        Vector2 Position(float progress) =>
            transform.TransformPoint(0, .5f + height * (1 - progress * progress), 0);

        void FixedUpdate()
        {
            time -= Time.fixedDeltaTime;
            switch (stage)
            {
                case Stage.Waiting:
                    if (time <= 0) Drop();
                    break;
                case Stage.Warning:
                    if (time > 0) return;
                    body.position = Position(0);
                    body.rotation = 0;
                    rock.Show(true);
                    stage = Stage.Falling;
                    time = fallTime;
                    break;
                case Stage.Falling:
                    float t = Mathf.Clamp01(1 - time / fallTime);
                    body.MovePosition(Position(t));
                    body.MoveRotation(t * 210);
                    if (time <= 0) stage = Stage.Impact;
                    break;
                case Stage.Impact:
                    // Keep the damaging collider on the descent only. A visual copy
                    // can pass through the bridge without delaying the next cycle.
                    ResetCycle(cooldown);
                    var missed = Piece(art.sprite, 1);
                    StartCoroutine(Bounce(missed, 0, .5f, .65f, true));
                    break;
            }
        }

        SpriteRenderer Piece(Sprite sprite, float scale)
        {
            SpriteRenderer piece = null;
            foreach (var item in pieces)
                if (!item.enabled) { piece = item; break; }
            if (!piece)
            {
                piece = new GameObject("Rock fragment").AddComponent<SpriteRenderer>();
                piece.transform.SetParent(transform, false);
                piece.sortingLayerID = art.sortingLayerID;
                pieces.Add(piece);
            }
            piece.enabled = true;
            piece.sprite = sprite;
            piece.color = Color.white;
            piece.sortingOrder = art.sortingOrder + 1;
            piece.transform.localScale = Vector3.one * scale;
            return piece;
        }

        IEnumerator Pebble(int index)
        {
            float delay = warningTime * .56f * index / Mathf.Max(1, pebbleCount - 1);
            if (delay > 0) yield return new WaitForSeconds(delay);
            float duration = Mathf.Min(.46f, warningTime * .44f) * Random.Range(.87f, 1f);
            float x = Random.Range(-.34f, .34f);
            float drift = Random.Range(.65f, 1.65f) * (index % 2 == 0 ? 1 : -1);
            float scale = Random.Range(.65f, 1.24f);
            var piece = Piece(rock.Chip, scale);
            float radius = scale * .15625f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                float u = t / duration;
                piece.transform.localPosition = new Vector3(x, radius + height * (1 - u * u));
                piece.transform.localRotation = Quaternion.Euler(0, 0, drift * 180 * u);
                yield return null;
            }
            yield return Bounce(piece, x, radius, drift, false);
        }

        IEnumerator Bounce(SpriteRenderer piece, float x, float radius, float drift, bool large)
        {
            int count = large ? 7 : 3;
            for (int i = 0; i < count; i++)
                StartCoroutine(Spark(x, large));
            float speed = large ? 2.8f : Random.Range(2.4f, 3.8f);
            float angle = large ? 210 : drift * 180;
            for (float t = 0; t < 1.25f; t += Time.deltaTime)
            {
                float y = radius + speed * t - 14 * t * t;
                piece.transform.localPosition = new Vector3(x + drift * t, y);
                piece.transform.localRotation = Quaternion.Euler(0, 0, angle + drift * 290 * t);
                yield return null;
            }
            piece.enabled = false;
        }

        IEnumerator Spark(float x, bool large)
        {
            float scale = Random.Range(.35f, .58f) * (large ? 1.4f : 1);
            var chip = Piece(rock.Chip, scale);
            chip.color = new Color(1.85f, 1.7f, 1.55f);
            float life = Random.Range(.26f, .38f);
            float dx = Random.Range(2.2f, 5f) * (Random.value < .5f ? -1 : 1);
            float dy = Random.Range(2.3f, 5.2f);
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                chip.transform.localPosition = new Vector3(x + t * dx, .06f + dy * t - 16 * t * t);
                chip.transform.localRotation = Quaternion.Euler(0, 0, dx * 220 * t);
                chip.transform.localScale = Vector3.one * (scale * (1 - t / life));
                yield return null;
            }
            chip.enabled = false;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, .52f, .15f);
            Gizmos.DrawLine(Position(0), Position(1));
            Gizmos.DrawWireSphere(Position(0), .5f);
            Gizmos.DrawWireSphere(Position(1), .5f);
        }
    }
}
