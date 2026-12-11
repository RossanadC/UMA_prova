using UnityEngine;
using UnityEngine.EventSystems;

namespace UMA
{
    public class DNASliderInteraction : MonoBehaviour,
        IPointerDownHandler, IPointerUpHandler
    {
        public DNAEffector effector;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (effector != null)
                effector.OnPointerDown(eventData);
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (effector != null)
                effector.OnPointerUp(eventData);
        }
    }
}