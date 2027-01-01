using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Game031
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class SecretWall : MonoBehaviour
    {
        [SerializeField] private Tilemap wall;
        [SerializeField, Min(.01f)] private float fadeSeconds = .45f;
        private readonly HashSet<Collider2D> visitors = new();
        private Color original;
        private float reveal;

        private void Awake() => original = wall.color;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player")) visitors.Add(other);
        }

        private void OnTriggerExit2D(Collider2D other) => visitors.Remove(other);

        private void Update()
        {
            if (visitors.Count > 0) visitors.RemoveWhere(c => !c || !c.isActiveAndEnabled);
            float target = visitors.Count == 0 ? 0f : 1f;
            if (reveal == target) return;
            reveal = Mathf.MoveTowards(reveal, target, Time.deltaTime / fadeSeconds);
            Color tint = original;
            tint.a *= 1f - Mathf.SmoothStep(0f, 1f, reveal);
            wall.color = tint;
        }

        private void OnDisable()
        {
            visitors.Clear();
            reveal = 0;
            if (wall) wall.color = original;
        }
    }
}
