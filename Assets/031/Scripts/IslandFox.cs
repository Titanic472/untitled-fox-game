using UnityEngine;
using UnityEngine.UI;

namespace Game031
{
    [RequireComponent(typeof(Image))]
    public sealed class IslandFox : MonoBehaviour
    {
        [SerializeField] Sprite[] frames;
        [SerializeField, Min(.01f)] float frameTime = .22f;
        Image icon;
        float elapsed;

        void Awake() => icon = GetComponent<Image>();

        void OnEnable()
        {
            elapsed = 0;
            icon.sprite = frames[0];
        }

        void Update()
        {
            elapsed += Time.unscaledDeltaTime;
            icon.sprite = frames[(int)(elapsed / frameTime) % frames.Length];
        }
    }
}
