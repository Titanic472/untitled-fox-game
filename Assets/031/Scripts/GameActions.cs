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
    }
}
