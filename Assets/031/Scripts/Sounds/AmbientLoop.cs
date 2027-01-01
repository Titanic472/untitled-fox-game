using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game031
{
    // One voice per scene and clip. Nearby vents share it rather than stacking identical loops.
    public sealed class AmbientLoop : MonoBehaviour
    {
        private AudioSource source;
        private float requestedVolume;
        private bool started;

        internal static AmbientLoop ForScene(Scene scene, AudioClip clip)
        {
            foreach (var loop in FindObjectsByType<AmbientLoop>(FindObjectsSortMode.None))
                if (loop.gameObject.scene == scene && loop.source && loop.source.clip == clip)
                    return loop;

            var host = new GameObject(clip.name);
            SceneManager.MoveGameObjectToScene(host, scene);
            var result = host.AddComponent<AmbientLoop>();
            var audio = host.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.loop = true;
            audio.clip = clip;
            audio.volume = 0f;
            result.source = audio;
            return result;
        }

        internal void RequestVolume(float volume)
        {
            requestedVolume = Mathf.Max(requestedVolume, volume);
        }

        private void LateUpdate()
        {
            float target = SceneTravel.Loading || Time.timeScale == 0f ? 0f : requestedVolume;
            requestedVolume = 0f;
            if (target > 0 && !source.isPlaying)
            {
                if (started) source.UnPause();
                else source.Play();
                started = true;
            }
            source.volume = Mathf.MoveTowards(source.volume, target, 10f * Time.unscaledDeltaTime);
            if (source.volume == 0f && source.isPlaying) source.Pause();
        }
    }
}

