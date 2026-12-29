using UnityEngine;

namespace Game031
{
    [CreateAssetMenu(menuName = "031/Dialogue Speaker")]
    public sealed class DialogueSpeaker : ScriptableObject
    {
        public string displayName;
        public bool blackSquare;
        public Sprite[] frames;
        [Min(0.1f)] public float framesPerSecond = 8f;
    }
}
