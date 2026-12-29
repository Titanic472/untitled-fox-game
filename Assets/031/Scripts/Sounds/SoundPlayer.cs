using UnityEngine;

namespace Game031{
    public class SoundPlayer : MonoBehaviour
    {
        private AudioSource source;

        public void PlaySound(AudioClip sound)
        {
            if (!sound)
                return;

            if (!source)
                source = gameObject.AddComponent<AudioSource>();

            source.PlayOneShot(sound, GameManager.instance.globalSFXVolume);
        }
    }
}
