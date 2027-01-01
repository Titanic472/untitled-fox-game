using System.Collections;
using UnityEngine;

namespace Game031
{
    public sealed class Homecoming : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] DialogueTrigger greeting;
        [SerializeField] BoxCollider2D conversationRange;
        [SerializeField] Transform door;

        public void MeetRabbit() => StartCoroutine(ApproachRabbit());
        public void EnterHouse() => StartCoroutine(Finish());

        IEnumerator ApproachRabbit()
        {
            yield return player.WalkLeftTo(greeting.transform.position.x + 1.45f, 3.4f);
            yield return new WaitForSeconds(.22f);
            greeting.StartDialogue();
            yield return new WaitWhile(() => GameManager.instance.currentGameState == GameManager.GameState.DIALOGUE);
            conversationRange.enabled = true;
            player.EnableMovement();
        }

        IEnumerator Finish()
        {
            var curtain = SceneTravel.CreateCurtain();
            try
            {
                var fade = StartCoroutine(SceneTravel.Fade(curtain, 0, 1, 1.45f, true));
                yield return player.WalkLeftTo(door.position.x, 2.15f);
                yield return fade;
                yield return new WaitForSeconds(.22f);
                GameManager.instance.LevelCompleted();
                yield return SceneTravel.Fade(curtain, 1, 0, .55f);
            }
            finally
            {
                if (curtain) Destroy(curtain.transform.parent.gameObject);
            }
        }
    }
}
