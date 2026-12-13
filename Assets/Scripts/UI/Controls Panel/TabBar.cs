using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>The row of tab names: left and right, Enter, or a click on a name switches tabs.</summary>
    public class TabBar : Selectable, ISubmitHandler, IPointerClickHandler
    {
        [SerializeField] TMP_Text[] labels;
        [SerializeField] Graphic[] underlines;
        [SerializeField] Color focusedColor = Palette.Crt, openColor = Palette.Yellow, closedColor = Palette.AmberDim, underlineColor = Palette.Amber;
        [Tooltip("The open tab's name glows while the bar isn't selected.")]
        [SerializeField] Material openGlow, plain;

        /// <summary>A tab was asked for (its index).</summary>
        public event Action<int> Switched;
        public int Count => labels.Length;

        int open;
        bool focused;

        public void Show(int tab)
        {
            open = tab;
            Paint();
        }

        public override void OnMove(AxisEventData data)
        {
            if (data.moveDir == MoveDirection.Left) Switched?.Invoke((open + Count - 1) % Count);
            else if (data.moveDir == MoveDirection.Right) Switched?.Invoke((open + 1) % Count);
            else base.OnMove(data);
        }

        public void OnSubmit(BaseEventData data) => Switched?.Invoke((open + 1) % Count);

        public void OnPointerClick(PointerEventData data)
        {
            for (int i = 0; i < labels.Length; i++)
                if (RectTransformUtility.RectangleContainsScreenPoint(labels[i].rectTransform, data.position, data.pressEventCamera))
                    Switched?.Invoke(i);
        }

        public override void OnSelect(BaseEventData data)
        {
            base.OnSelect(data);
            focused = true;
            Paint();
        }

        public override void OnDeselect(BaseEventData data)
        {
            base.OnDeselect(data);
            focused = false;
            Paint();
        }

        void Paint()
        {
            for (int i = 0; i < labels.Length; i++)
            {
                bool isOpen = i == open;
                labels[i].color = focused ? focusedColor : isOpen ? openColor : closedColor;
                if (openGlow && plain) labels[i].fontSharedMaterial = isOpen && !focused ? openGlow : plain;
                if (i < underlines.Length)
                {
                    underlines[i].enabled = isOpen;
                    underlines[i].color = focused ? focusedColor : underlineColor;
                }
            }
        }
    }
}
