using System.Collections;
using UnityEngine;

namespace Game031
{
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class CeilingDrip : MonoBehaviour
    {
        [SerializeField, Min(0)] private float initialDelay;
        [Tooltip("Seconds between the beginnings of consecutive drops.")]
        [SerializeField, Min(0.1f)] private float interval = 4f;
        [SerializeField, Min(0.05f)] private float gatherTime = 1.1f;
        [SerializeField, Min(1)] private float maxFallDistance = 32f;
        [SerializeField] private LayerMask ground = 1 << 6;
        [SerializeField] private AudioClip impact;
        [SerializeField, Range(0, 1)] private float volume = 0.65f;

        private SpriteRenderer drop;
        private readonly SpriteRenderer[] splash = new SpriteRenderer[5];
        private readonly RaycastHit2D[] hits = new RaycastHit2D[1];
        private AudioSource sound;

        private void Awake()
        {
            var preview = GetComponent<SpriteRenderer>();
            preview.enabled = false;
            drop = CreateSprite(preview);
            for (int i = 0; i < splash.Length; i++) splash[i] = CreateSprite(preview);
            sound = new GameObject("Drip sound").AddComponent<AudioSource>();
            sound.transform.SetParent(transform, false);
            sound.playOnAwake = false;
        }

        private SpriteRenderer CreateSprite(SpriteRenderer preview)
        {
            var part = new GameObject("Droplet").AddComponent<SpriteRenderer>();
            part.transform.SetParent(transform, false);
            part.sprite = preview.sprite;
            part.sharedMaterial = preview.sharedMaterial;
            part.sortingLayerID = preview.sortingLayerID;
            part.sortingOrder = preview.sortingOrder;
            part.enabled = false;
            return part;
        }

        private void OnEnable() => StartCoroutine(Drip());

        private void OnDisable()
        {
            StopAllCoroutines();
            drop.enabled = false;
            foreach (var part in splash) part.enabled = false;
            sound.Stop();
        }

        private IEnumerator Drip()
        {
            if (initialDelay > 0) yield return new WaitForSeconds(initialDelay);
            while (true)
            {
                float start = Time.time;
                drop.enabled = true;
                for (float t = 0; t < gatherTime; t += Time.deltaTime)
                {
                    float progress = t / gatherTime;
                    float size = Mathf.SmoothStep(0.18f, 1f, progress);
                    float stretch = 1f + 0.5f * Mathf.Pow(progress, 6);
                    drop.transform.localPosition = Vector3.zero;
                    drop.transform.localScale = new Vector3(size / stretch, size * stretch, 1);
                    yield return null;
                }
                yield return Fall();
                float remaining = interval - (Time.time - start);
                if (remaining > 0) yield return new WaitForSeconds(remaining);
                else yield return null;
            }
        }

        private IEnumerator Fall()
        {
            var filter = new ContactFilter2D();
            filter.SetLayerMask(ground);
            filter.useTriggers = false;
            drop.transform.localScale = new Vector3(0.8f, 1.15f, 1);
            Vector3 tip = transform.position + Vector3.down * drop.bounds.size.y;
            float speed = 0;
            float remaining = maxFallDistance;
            while (remaining > 0)
            {
                speed += 15f * Time.deltaTime;
                float step = Mathf.Min(remaining, speed * Time.deltaTime);
                // Sweep the entire distance travelled this frame, including thin platforms.
                if (step > 0 && Physics2D.Raycast(tip, Vector2.down, filter, hits, step) > 0)
                {
                    drop.enabled = false;
                    yield return Splash(hits[0].point);
                    yield break;
                }
                tip += Vector3.down * step;
                drop.transform.position = tip + Vector3.up * drop.bounds.size.y;
                remaining -= step;
                yield return null;
            }
            drop.enabled = false;
        }

        private IEnumerator Splash(Vector2 point)
        {
            sound.transform.position = point;
            var camera = Camera.main;
            float distance = camera ? Vector2.Distance(point, camera.transform.position) : 0f;
            float gain = 1f - Mathf.InverseLerp(4f, 18f, distance);
            float sfx = GameManager.instance ? GameManager.instance.globalSFXVolume : 1f;
            if (impact && gain > 0)
            {
                sound.pitch = Random.Range(0.93f, 1.08f);
                sound.PlayOneShot(impact, volume * gain * sfx);
            }

            for (float t = 0; t < 0.3f; t += Time.deltaTime)
            {
                for (int i = 0; i < splash.Length; i++)
                {
                    var part = splash[i];
                    float x = i - 2;
                    float y = t * (2.5f - Mathf.Abs(x) * 0.45f - 9f * t);
                    part.enabled = y >= 0;
                    part.transform.position = point + new Vector2(x * t, y + 0.1f);
                    part.transform.localScale = Vector3.one * (0.32f - t * 0.7f);
                }
                yield return null;
            }
            foreach (var part in splash) part.enabled = false;
        }
    }
}
