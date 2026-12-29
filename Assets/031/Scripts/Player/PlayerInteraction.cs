using UnityEngine;

namespace Game031
{
    public sealed class PlayerInteraction : MonoBehaviour
    {
        private PlayerController player;

        private void Awake() => player = GetComponent<PlayerController>();

        private void OnTriggerEnter2D(Collider2D other)
        {
            GameManager game = GameManager.instance;
            if (game.currentGameState != GameManager.GameState.GAME)
                return;

            if (other.CompareTag("LevelFall"))
            {
                player.TakeDamageWithReset();
            }
            else if (other.CompareTag("LevelExit"))
            {
                if (player.EnteringScene) return;
                if (game.keysCompleted)
                    game.LevelCompleted();
                else
                    Debug.Log("You need to collect all keys before leaving the level!");
            }
            else if (other.CompareTag("Key"))
            {
                other.gameObject.SetActive(false);
                game.AddKeys();
            }
            else if (other.CompareTag("Heart") && game.Health < game.FullHealth)
            {
                other.gameObject.SetActive(false);
                game.AddLives(1);
            }
        }
    }
}
