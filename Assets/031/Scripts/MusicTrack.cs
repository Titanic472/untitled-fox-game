using UnityEngine;

namespace Game031
{
    [CreateAssetMenu(menuName = "Game031/Music Track", fileName = "MusicTrack")]
    public sealed class MusicTrack : ScriptableObject
    {
        public AudioClip clip;
        [Tooltip("Seconds. The part before this point plays only once.")]
        [Min(0)] public float loopStartSeconds;
        [Tooltip("Seconds. Zero means the end of the clip.")]
        [Min(0)] public float loopEndSeconds;

        public bool TryGetLoop(out int start, out int end)
        {
            start = end = 0;
            if (!clip) return false;
            start = Mathf.RoundToInt(loopStartSeconds * clip.frequency);
            end = loopEndSeconds == 0 ? clip.samples : Mathf.RoundToInt(loopEndSeconds * clip.frequency);
            return start >= 0 && end <= clip.samples && end > start;
        }
    }
}
