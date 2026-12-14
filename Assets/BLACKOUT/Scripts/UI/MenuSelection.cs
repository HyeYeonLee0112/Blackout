using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Blackout.UI
{
    // 마우스와 키보드가 같은 선택 위치를 사용하도록 맞춘다
    [RequireComponent(typeof(Button))]
    public sealed class MenuSelection : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler
    {
        [SerializeField] private Image marker;

        private void OnEnable()
        {
            marker.enabled = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (GetComponent<Button>().IsInteractable())
                eventData.selectedObject = gameObject;
        }

        public void OnSelect(BaseEventData eventData) => marker.enabled = true;
        public void OnDeselect(BaseEventData eventData) => marker.enabled = false;
    }
}
