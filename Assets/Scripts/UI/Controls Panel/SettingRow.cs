using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>One sensitivity setting: its name, a slider and the number.</summary>
    public class SettingRow : MonoBehaviour
    {
        [SerializeField] TMP_Text label, value;
        [SerializeField] Slider slider;

        GameSettings.Setting setting;
        public Slider Slider => slider;

        public void Bind(GameSettings.Setting to)
        {
            setting = to;
            label.text = to.label;
            slider.minValue = 0f;
            slider.maxValue = (GameSettings.Setting.Max - GameSettings.Setting.Min) / GameSettings.Setting.Step;
            slider.wholeNumbers = true; // one step per press
            slider.onValueChanged.AddListener(step =>
            {
                setting.Value = GameSettings.Setting.Min + step * GameSettings.Setting.Step;
                Refresh();
            });
            Refresh();
        }

        public void Refresh()
        {
            slider.SetValueWithoutNotify((setting.Value - GameSettings.Setting.Min) / GameSettings.Setting.Step);
            value.text = setting.Value.ToString("0.#");
        }
    }
}
