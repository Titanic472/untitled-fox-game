using System.Collections;
using UnityEngine;

namespace Game031
{
    [RequireComponent(typeof(SpriteRenderer), typeof(Collider2D))]
    public sealed class RailObstacle : MonoBehaviour
    {
        [SerializeField] bool breakFromAbove;
        [SerializeField, Min(0)] float rebuildDelay = 2;
        [SerializeField] Sprite chip;
        SpriteRenderer art;
        Collider2D hitbox;
        SpriteRenderer[] debris;
        internal event System.Action CartHit;
        internal Sprite Chip => chip;

        void Awake()
        {
            art = GetComponent<SpriteRenderer>();
            hitbox = GetComponent<Collider2D>();
        }

        public void Show(bool visible)
        {
            art.enabled = visible;
            hitbox.enabled = visible;
        }

        internal bool TryBreak(float previousBottom, float velocity)
        {
            if (!breakFromAbove || velocity >= 0 || previousBottom < hitbox.bounds.max.y - .16f)
            {
                CartHit?.Invoke();
                return false;
            }

            Shatter();
            StartCoroutine(Rebuild());
            return true;
        }

        IEnumerator Rebuild()
        {
            yield return new WaitForSeconds(rebuildDelay);
            Show(true);
        }

        public void Shatter()
        {
            Show(false);
            if (chip) StartCoroutine(Scatter());
        }

        IEnumerator Scatter()
        {
            if (debris == null)
            {
                debris = new SpriteRenderer[6];
                for (int i = 0; i < debris.Length; i++)
                {
                    var piece = new GameObject("Rock chip").AddComponent<SpriteRenderer>();
                    piece.transform.SetParent(transform, false);
                    piece.sprite = chip;
                    piece.sortingLayerID = art.sortingLayerID;
                    piece.sortingOrder = art.sortingOrder + 1;
                    debris[i] = piece;
                }
            }

            Vector3 origin = transform.position;
            const float duration = .38f;
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                for (int i = 0; i < debris.Length; i++)
                {
                    var piece = debris[i];
                    piece.enabled = true;
                    float dx = (i - 2.5f) * 1.8f * t;
                    float dy = (2 + i % 3 * 1.6f) * t - 18 * t * t;
                    piece.transform.SetPositionAndRotation(origin + new Vector3(dx, dy),
                        Quaternion.Euler(0, 0, dx * 280));
                    piece.transform.localScale = Vector3.one * (1 - t / duration);
                }
                yield return null;
            }
            foreach (var piece in debris) piece.enabled = false;
        }

        void OnDisable()
        {
            StopAllCoroutines();
            if (debris != null)
                foreach (var piece in debris) piece.enabled = false;
            if (breakFromAbove && art) Show(true);
        }
    }
}
