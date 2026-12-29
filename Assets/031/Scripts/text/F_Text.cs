using UnityEngine;

public class F_Text : MonoBehaviour
{
    [SerializeField, Min(0f)] private float lifetime = 2f;
    [SerializeField] private float riseDistance;
    private Vector3 origin;
    private float startTime;

    private void Awake()
    {
        origin = transform.localPosition;
        startTime = Time.time;
        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (riseDistance == 0f || lifetime <= 0f)
            return;

        float t = Mathf.Clamp01((Time.time - startTime) / lifetime);
        transform.localPosition = origin + Vector3.up * (riseDistance * t * (2f - t));
    }
}
