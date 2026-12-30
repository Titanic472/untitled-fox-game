using UnityEngine;

namespace Game031
{
    [System.Serializable]
    public struct DialogueLine
    {
        public DialogueSpeaker speaker;
        [TextArea(2, 6)] public string text;
    }

    public sealed class DialogueTrigger : MonoBehaviour
    {
        [Tooltip("Enable for an E prompt. Requires a 2D trigger collider on this object.")]
        [SerializeField] private bool interactWithE;
        [Tooltip("World-space offset from the top of the trigger. Positive X moves the prompt right, even on a mirrored character.")]
        [SerializeField] private Vector2 promptOffset;
        internal Vector2 PromptOffset => promptOffset;
        [SerializeField] private DialogueLine[] lines;
        internal event System.Action Interacted;

        public void StartDialogue()
        {
            if (Interacted != null)
            {
                Interacted();
                return;
            }
            if (GameManager.instance)
                GameManager.instance.GetComponent<DialogueManager>().Play(lines);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (interactWithE && other.CompareTag("Player"))
                GameManager.instance.GetComponent<DialogueManager>().Offer(this, GetComponent<Collider2D>());
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.CompareTag("Player"))
                Withdraw();
        }

        private void OnDisable() => Withdraw();

        private void Withdraw()
        {
            if (interactWithE && GameManager.instance)
                GameManager.instance.GetComponent<DialogueManager>()?.Withdraw(this);
        }
    }
}
