using UnityEngine;

namespace Game031
{
    [DefaultExecutionOrder(150)]
    public sealed class MinePanorama : MonoBehaviour
    {
        [SerializeField] float startX = -4;
        [SerializeField] float endX = 64;
        [SerializeField, Min(1)] float minimumHeight = 16;
        Camera view;
        MinecartRide ride;
        Vector2 size;
        Vector2 frame;
        float travel;

        void Start()
        {
            view = Camera.main;
            ride = FindFirstObjectByType<MinecartRide>();
            size = GetComponent<SpriteRenderer>().sprite.bounds.size;
        }

        void LateUpdate()
        {
            // Both the scale and the parallax distance use the widest frame, even at the station.
            float height = 2 * (ride ? ride.WideSize : view.orthographicSize);
            Vector2 widest = new Vector2(height * view.aspect, height);
            if (frame != widest)
            {
                frame = widest;
                float scale = Mathf.Max(minimumHeight, Mathf.Max(height + 2,
                    (frame.x + 2) * size.y / size.x)) / size.y;
                transform.localScale = Vector3.one * scale;
                travel = scale * size.x - frame.x - 1;
            }
            var eye = view.transform.position;
            float x = eye.x + (.5f - Mathf.InverseLerp(startX, endX, eye.x)) * travel;
            transform.position = new Vector3(x, eye.y - Mathf.Clamp(eye.y * .2f, -.75f, .75f), 0);
        }
    }
}
