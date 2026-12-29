using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using System.Collections;

namespace Game031{
    // Struktura widoczna w Inspektorze jako para [Klucz, Wartość]
    [System.Serializable]
    public struct DelayedEvent{
        [Tooltip("Delay in seconds before executing the event")]
        public float delayBeforeRun;
        public UnityEvent onExecute;
    }

    public class UniversalTrigger : MonoBehaviour
    {
        [Header("Trigger Parameters")]
        [SerializeField] private bool triggerOnce = true;

        [Header("Events to Execute")]
        [SerializeField] private List<DelayedEvent> eventsToRun = new List<DelayedEvent>();

        // [Header("GameManager Variables")]
        // [SerializeField] private List<VariableChange> variablesToSet = new List<VariableChange>();
        // [SerializeField] private List<VariableChange> variablesToModify = new List<VariableChange>();

        [Header("Debug")]
        [SerializeField] private bool drawGizmo = true;

        private bool isRunning;

        private void OnTriggerEnter2D(Collider2D other){
            if (!isRunning && other.CompareTag("Player")){
                // Skip the entire exit before scheduling delays or consuming triggerOnce.
                // Physics will send another Enter only after the player leaves and returns.
                if (other.TryGetComponent(out PlayerController player) && player.EnteringScene && IsSceneExit())
                    return;
                isRunning = true;
                StartCoroutine(ProcessTriggerRoutine(eventsToRun));
            }
        }

        private bool IsSceneExit()
        {
            foreach (var item in eventsToRun)
            {
                var action = item.onExecute;
                if (action == null) continue;
                for (int i = 0; i < action.GetPersistentEventCount(); i++)
                {
                    if (action.GetPersistentMethodName(i) == nameof(GameActions.LoadSceneAt) &&
                        (action.GetPersistentTarget(i) is GameActions || action.GetPersistentTarget(i) is GameManager))
                        return true;
                }
            }
            return false;
        }

        // Uniwersalna metoda przetwarzająca wszystkie akcje po kolei
        private IEnumerator ProcessTriggerRoutine(List<DelayedEvent> eventsList){
            // Type typeGameManager = GameManager.instance.GetType();

            // if (setList != null){
            //     for (int i = 0; i < setList.Count; i++){
            //         FieldInfo variableField = typeGameManager.GetField(setList[i].variableName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            //         if (variableField != null)
            //         {
            //             variableField.SetValue(GameManager.instance, setList[i].value);
            //         }
            //     }
            // }

            // if (modifyList != null)
            // {
            //     for (int i = 0; i < modifyList.Count; i++)
            //     {
            //         FieldInfo variableField = typeGameManager.GetField(modifyList[i].variableName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static);
            //         if (variableField != null)
            //         {
            //             variableField.SetValue(GameManager.instance, (float)variableField.GetValue(GameManager.instance) + modifyList[i].value);
            //         }
            //     }
            // }

            if (eventsList != null)
            {
                for (int i = 0; i < eventsList.Count; i++)
                {
                    if (eventsList[i].delayBeforeRun > 0f)
                    {
                        yield return new WaitForSeconds(eventsList[i].delayBeforeRun);
                    }

                    eventsList[i].onExecute?.Invoke();
                }
            }

            if (triggerOnce)
            {
                Destroy(gameObject);
            }
            else
            {
                isRunning = false;
            }
        }


        private void OnDrawGizmos()
    {
        if (!drawGizmo)
            return;

        Collider2D col = GetComponent<Collider2D>();
        if (col == null || !col.enabled)
            return;

        Gizmos.matrix = transform.localToWorldMatrix;

        Color fillColor = new Color(0f, 0f, 0f, 0f);
        Color wireColor = new Color(0f, 1f, 0f, 0.9f);

        if (col is BoxCollider2D box)
        {
            // W 2D używamy 'offset' zamiast 'center', a grubość Z ustawiamy na minimalną (np. 0.01f)
            Vector3 center = new Vector3(box.offset.x, box.offset.y, 0f);
            Vector3 size = new Vector3(box.size.x, box.size.y, 0.01f);

            Gizmos.color = fillColor;
            Gizmos.DrawCube(center, size);
            Gizmos.color = wireColor;
            Gizmos.DrawWireCube(center, size);
        }
        else if (col is CircleCollider2D circle)
        {
            Vector3 center = new Vector3(circle.offset.x, circle.offset.y, 0f);

            Gizmos.color = fillColor;
            Gizmos.DrawSphere(center, circle.radius);
            Gizmos.color = wireColor;
            Gizmos.DrawWireSphere(center, circle.radius);
        }
    }
    }
}
