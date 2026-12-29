using UnityEngine;

namespace Game031
{
    [RequireComponent(typeof(Camera))]
    [DefaultExecutionOrder(100)]
    public sealed class CameraShake : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float duration = 0.3f;
        private float startTime;
        private float amplitude;
        private Vector3 offset;

        public void Shake(float strength)
        {
            startTime = Time.time;
            amplitude = strength;
        }

        // Remove the previous offset before CameraFollow runs in LateUpdate.
        private void Update() => ClearOffset();

        private void OnDisable() => ClearOffset();

        private void ClearOffset()
        {
            if (offset == Vector3.zero)
                return;

            transform.position -= offset;
            offset = Vector3.zero;
        }

        private void LateUpdate()
        {
            float elapsed = Time.time - startTime;
            if (amplitude == 0f || elapsed >= duration)
                return;

            float strength = amplitude * (1f - elapsed / duration);
            offset = new Vector3(Mathf.Sin(elapsed * 83f), Mathf.Cos(elapsed * 107f), 0f) * strength;
            transform.position += offset;
        }
    }
}
