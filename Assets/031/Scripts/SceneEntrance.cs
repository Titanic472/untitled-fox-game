using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game031
{
    // The GameObject name is the entrance ID, unique within this scene.
    [DisallowMultipleComponent]
    public sealed class SceneEntrance : MonoBehaviour
    {
        public enum EntryMode { Stationary, WalkLeft, WalkRight, Fall }
        public enum FallAnimation { OneShot = 0, Panic = 1 }

        [SerializeField] private EntryMode mode = EntryMode.Stationary;
        [Tooltip("Use this entrance when the scene starts without a named destination.")]
        [SerializeField] private bool defaultEntrance;
        [Tooltip("Fall only. One Shot changes pose once. Panic loops the paw movement until landing.")]
        [SerializeField] private FallAnimation fallAnimation = FallAnimation.OneShot;
        [Tooltip("Place feet on the first solid ground below this marker. Ignored for Fall.")]
        [SerializeField] private bool snapToGround = true;
        [SerializeField, Min(0.05f)] private float walkDuration = 0.4f;
        [SerializeField, Min(0.1f)] private float walkSpeed = 4f;

        public EntryMode Mode => mode;
        public FallAnimation FallStyle => fallAnimation;
        public bool SnapToGround => snapToGround && mode != EntryMode.Fall;
        public float WalkDuration => walkDuration;
        public float WalkVelocity => mode == EntryMode.WalkLeft ? -walkSpeed :
            mode == EntryMode.WalkRight ? walkSpeed : 0f;

        internal static bool TryFind(Scene scene, string id, out SceneEntrance point)
        {
            point = null;
            SceneEntrance match = null;
            // PlayerController.Awake can run before the entrance receives OnEnable.
            foreach (var entrance in FindObjectsByType<SceneEntrance>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (entrance.gameObject.scene != scene || !entrance.enabled || !entrance.gameObject.activeInHierarchy)
                    continue;
                if (id == null ? !entrance.defaultEntrance : entrance.name != id)
                    continue;
                if (match)
                {
                    Debug.LogError($"Duplicate entrance '{id ?? "default"}' in {scene.name}. Using default spawn.", entrance);
                    return false;
                }
                match = entrance;
            }
            if (!match)
            {
                if (id != null)
                    Debug.LogError($"Missing entrance '{id}' in {scene.name}. Using default spawn.");
                return false;
            }
            point = match;
            return true;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, 0.18f);
            Vector3 direction = WalkVelocity == 0f ? Vector3.down : Vector3.right * Mathf.Sign(WalkVelocity);
            Vector3 end = transform.position + direction * (WalkVelocity == 0f ? 1f : walkSpeed * walkDuration);
            Gizmos.DrawLine(transform.position, end);
            if (mode != EntryMode.Stationary)
            {
                Vector3 side = Vector3.Cross(direction, Vector3.forward) * 0.12f;
                Gizmos.DrawLine(end, end - direction * 0.2f + side);
                Gizmos.DrawLine(end, end - direction * 0.2f - side);
            }
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + Vector3.up * 0.25f, $"{name} ({mode})");
#endif
        }
    }
}
