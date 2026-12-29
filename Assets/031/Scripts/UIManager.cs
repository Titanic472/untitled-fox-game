using TMPro;
using UnityEngine;

namespace Game031
{
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private Canvas gameCanvas;
        [SerializeField] private Canvas pauseMenuCanvas;
        [SerializeField] private Canvas levelCompletedCanvas;
        [SerializeField] private TMP_Text scoreLabel;
        [SerializeField] private TMP_Text highScoreText;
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
        }

        internal void SetResult(int score, int best)
        {
            scoreLabel.text = $"Your score: {score}";
            highScoreText.text = $"The best score: {best}";
        }
    }
}
