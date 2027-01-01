using TMPro;
using UnityEngine;

namespace Game031
{
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private Canvas gameCanvas;
        [SerializeField] private Canvas pauseMenuCanvas;
        [SerializeField] private TMP_Text pauseTime;
        [SerializeField] private Canvas levelCompletedCanvas;
        [SerializeField] private Canvas gameOverCanvas;
        [SerializeField] private TMP_Text completionTime;
        private bool inGame;
        private bool hudHidden;

        internal void SetHudHidden(bool hidden)
        {
            hudHidden = hidden;
            RefreshHud();
        }

        private void RefreshHud() => gameCanvas.gameObject.SetActive(inGame && !hudHidden);

        internal void Show(GameManager.GameState state)
        {
            inGame = state == GameManager.GameState.GAME;
            RefreshHud();
            pauseMenuCanvas.gameObject.SetActive(state == GameManager.GameState.PAUSE_MENU);
            levelCompletedCanvas.gameObject.SetActive(state == GameManager.GameState.LEVEL_COMPLETED);
            gameOverCanvas.gameObject.SetActive(state == GameManager.GameState.GAME_OVER);
        }

        private static string FormatTime(int seconds) =>
            $"{seconds / 3600:00}:{seconds / 60 % 60:00}:{seconds % 60:00}";

        internal void SetPauseTime(int seconds) => pauseTime.text = FormatTime(seconds);
        internal void SetCompletionTime(int seconds) => completionTime.text = FormatTime(seconds);
    }
}
