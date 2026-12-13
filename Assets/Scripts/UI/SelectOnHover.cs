using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>The mouse selects a button by hovering, the same as the arrow keys or d-pad would.</summary>
    public class SelectOnHover : MonoBehaviour, IPointerEnterHandler
    {
        [Tooltip("What to select; empty means this object.")]
        [SerializeField] Selectable target;

        public void OnPointerEnter(PointerEventData data)
        {
            var events = EventSystem.current;
            var what = target ? target.gameObject : gameObject;
            if (events && what.activeInHierarchy) events.SetSelectedGameObject(what);
        }
    }
}
