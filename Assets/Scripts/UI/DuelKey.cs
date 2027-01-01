using UnityEngine;
using UnityEngine.EventSystems;

namespace CartoonRacer
{
    // A finger stays assigned to its original side until release, even over the divider.
    public sealed class DuelKey : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        int? owner;
        internal bool Held => owner.HasValue;
        public void OnPointerDown(PointerEventData e) { if(owner==null) owner=e.pointerId; }
        public void OnPointerUp(PointerEventData e) { if(owner==e.pointerId) owner=null; }
        internal void Release() => owner=null;
        void OnDisable() => Release();
    }
}
