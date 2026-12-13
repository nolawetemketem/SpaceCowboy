using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>Recolors a menu row when it's selected: the band goes solid and its text goes dark.</summary>
    public class RowHighlight : MonoBehaviour, ISelectHandler, IDeselectHandler
    {
        [Serializable]
        public struct Tint
        {
            public Graphic graphic;
            public Color normal, selected;
        }

        [SerializeField] Tint[] tints;
        [Tooltip("Glowing while not selected, plain while selected.")]
        [SerializeField] TMP_Text label;
        [SerializeField] Material labelNormal, labelSelected;

        void OnEnable() => Apply(EventSystem.current && EventSystem.current.currentSelectedGameObject == gameObject);
        public void OnSelect(BaseEventData data) => Apply(true);
        public void OnDeselect(BaseEventData data) => Apply(false);

        void Apply(bool on)
        {
            foreach (var tint in tints)
                if (tint.graphic) tint.graphic.color = on ? tint.selected : tint.normal;
            if (label && labelNormal && labelSelected) label.fontSharedMaterial = on ? labelSelected : labelNormal;
        }
    }
}
