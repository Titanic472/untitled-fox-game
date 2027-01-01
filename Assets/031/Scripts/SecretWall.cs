using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityStandardAssets._2D;

namespace Game031
{
    [RequireComponent(typeof(Collider2D))]
    public sealed class SecretWall : MonoBehaviour
    {
        [SerializeField] private Tilemap wall;
        [SerializeField] private Transform roomFocus;
        [SerializeField] private float focusMinY;
        [SerializeField] private SpriteRenderer[] glows;
        private CameraFollow follow;
        [SerializeField, Min(.01f)] private float fadeSeconds = .45f;
        private readonly HashSet<Collider2D> visitors = new();
        private Color original;
        private float reveal;

        private void Awake()
        {
            original = wall.color;
            SetGlow(0f);
        }

        private void SetGlow(float alpha)
        {
            if (glows == null) return;
            foreach (var glow in glows)
            {
                if (!glow) continue;
                Color color = glow.color;
                color.a = alpha;
                glow.color = color;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            visitors.Add(other);
        }

        private void OnTriggerExit2D(Collider2D other) => visitors.Remove(other);

        private void Update()
        {
            if (visitors.Count > 0) visitors.RemoveWhere(c => !c || !c.isActiveAndEnabled);
            float target = visitors.Count == 0 ? 0f : 1f;
            if (roomFocus)
            {
                bool inside = false;
                foreach (var visitor in visitors)
                {
                    if (visitor.bounds.center.y < focusMinY) continue;
                    inside = true;
                    break;
                }
                if (!inside) ReleaseFocus();
                else if (!follow && Camera.main && Camera.main.TryGetComponent(out follow))
                    follow.RoomFocus = roomFocus;
            }
            if (reveal == target) return;
            reveal = Mathf.MoveTowards(reveal, target, Time.deltaTime / fadeSeconds);
            Color tint = original;
            float amount = Mathf.SmoothStep(0f, 1f, reveal);
            tint.a *= 1f - amount;
            SetGlow(amount);
            wall.color = tint;
        }

        private void ReleaseFocus()
        {
            if (follow && follow.RoomFocus == roomFocus) follow.RoomFocus = null;
            follow = null;
        }

        private void OnDisable()
        {
            ReleaseFocus();
            visitors.Clear();
            reveal = 0;
            SetGlow(0f);
            if (wall) wall.color = original;
        }
    }
}
