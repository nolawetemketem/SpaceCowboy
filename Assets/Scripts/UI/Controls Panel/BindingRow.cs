using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>One flight action: its keyboard and controller inputs. Choosing it changes one.</summary>
    public class BindingRow : MonoBehaviour
    {
        [SerializeField] TMP_Text label, keys, controller;
        [SerializeField] Button button;

        public InputAction Action { get; private set; }
        public Button Button => button;

        public void Bind(InputAction action)
        {
            Action = action;
            label.text = action.name.ToUpperInvariant();
            Refresh();
        }

        public void Refresh()
        {
            keys.text = Controls.NameOf(Action, Controls.Keyboard);
            controller.text = Controls.NameOf(Action, Controls.Gamepad);
        }
    }
}
