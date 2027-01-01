using UnityEngine;

namespace Game031
{
    // Scene-local targets for persistent UnityEvents on level triggers.
    public sealed class GameActions : MonoBehaviour
    {
        public void AddPoints(int points) => GameManager.instance.AddPoints(points);
        public void LoadSceneAt(string destination) => GameManager.instance.LoadSceneAt(destination);
        public void LevelCompleted() => GameManager.instance.LevelCompleted();
        public void PauseMenu() => GameManager.instance.PauseMenu();
        public void InGame() => GameManager.instance.InGame();
        public void ChangeMusic(MusicTrack track) => GameManager.instance.Music.ChangeMusic(track);
        public void PlayMusic() => GameManager.instance.Music.PlayMusic();
        public void PauseMusic() => GameManager.instance.Music.PauseMusic();
        public void ResumeMusic() => GameManager.instance.Music.ResumeMusic();
        public void StopMusic() => GameManager.instance.Music.StopMusic();
        public void SetMusicFadeSeconds(float seconds) => GameManager.instance.Music.SetMusicFadeSeconds(seconds);
        public void SetMusicVolume(float volume) => GameManager.instance.Music.SetMusicVolume(volume);
    }
}
