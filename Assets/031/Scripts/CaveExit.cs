using UnityEngine;

namespace Game031
{
    public sealed class CaveExit : MonoBehaviour
    {
        [SerializeField] private string destination;

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.TryGetComponent(out PlayerController player) || player.IsMovementLocked)
                return;
            if (string.IsNullOrWhiteSpace(destination))
                GameManager.instance.LevelCompleted();
            else
                GameManager.instance.LoadSceneAt(destination);
        }
    }
}
