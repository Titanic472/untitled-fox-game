using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game031
{
    [RequireComponent(typeof(Button))]
    public sealed class IslandButton : MonoBehaviour, IPointerEnterHandler
    {
        [SerializeField] private bool first;
        private Button button;

        private void Awake() => button = GetComponent<Button>();

        private void OnEnable()
        {
            if (first) StartCoroutine(SelectFirst());
        }

        private IEnumerator SelectFirst()
        {
            yield return null;
            if (EventSystem.current) button.Select();
        }

        public void OnPointerEnter(PointerEventData eventData) => button.Select();

        private void Update()
        {
            bool selected = EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject;
            float size = Mathf.MoveTowards(transform.localScale.x, selected ? 1.055f : 1f, Time.unscaledDeltaTime * .45f);
            transform.localScale = Vector3.one * size;
        }
    }
}
