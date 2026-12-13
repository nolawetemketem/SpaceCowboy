using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>Sensitivity and controls on two tabs (the Controls Panel prefab). It copies its template rows once per setting and flight action.</summary>
    public class ControlsPanel : MonoBehaviour
    {
        const int SensitivityTab = 0;

        [Header("Required")]
        [SerializeField] TabBar tabBar;
        [Tooltip("One page per tab, in the tab bar's order.")]
        [SerializeField] GameObject[] tabPages;
        [Tooltip("Copied once per sensitivity setting, into its parent.")]
        [SerializeField] SettingRow settingTemplate;
        [Tooltip("Copied once per action in the Flight map, into its parent.")]
        [SerializeField] BindingRow bindingTemplate;
        [SerializeField] Button resetButton, backButton;
        [SerializeField] TMP_Text hint;

        [Header("Change Control")]
        [SerializeField] GameObject rebindBox;
        [SerializeField] TMP_Text rebindName, rebindPrompt, rebindWarning, rebindHint;
        [SerializeField] Button confirmButton, cancelButton;

        [Header("Tuning")]
        [SerializeField] string[] tabHints =
        {
            "UP / DOWN SELECT · LEFT / RIGHT ADJUST · TAB / LB / RB TABS · ESC / B BACK",
            "UP / DOWN SELECT · ENTER / A CHANGE · TAB / LB / RB TABS · ESC / B BACK",
        };
        [SerializeField] string pressPrompt = "PRESS THE NEW KEY OR CONTROLLER INPUT";
        [SerializeField] string waitingHint = "ESC / MENU CANCEL";
        [SerializeField] string confirmHint = "ENTER / A CONFIRM · ESC / B CANCEL";

        /// <summary>The panel has just closed.</summary>
        public event Action Closed;
        public bool IsOpen => gameObject.activeSelf;

        readonly List<SettingRow> settings = new();
        readonly List<BindingRow> bindings = new();
        int tab;
        BindingRow rebinding;
        int rebindStartedFrame, openedFrame;
        string newDevice, newPath;
        bool hasNewInput;

        void Awake()
        {
            settingTemplate.gameObject.SetActive(false);
            foreach (var setting in GameSettings.All)
            {
                var row = Instantiate(settingTemplate, settingTemplate.transform.parent);
                row.name = setting.label;
                row.gameObject.SetActive(true);
                row.Bind(setting);
                settings.Add(row);
            }

            bindingTemplate.gameObject.SetActive(false);
            if (Controls.Flight != null)
                foreach (var action in Controls.Flight)
                {
                    var row = Instantiate(bindingTemplate, bindingTemplate.transform.parent);
                    row.name = action.name;
                    row.gameObject.SetActive(true);
                    row.Bind(action);
                    row.Button.onClick.AddListener(() => StartRebind(row));
                    bindings.Add(row);
                }

            tabBar.Switched += index =>
            {
                ShowTab(index);
                Select(tabBar);
            };
            resetButton.onClick.AddListener(ResetTab);
            backButton.onClick.AddListener(Close);
            confirmButton.onClick.AddListener(ConfirmRebind);
            cancelButton.onClick.AddListener(EndRebind);
        }

        public void Open()
        {
            gameObject.SetActive(true);
            EndRebind();
            ShowTab(tab); // the tab you were on last time
            openedFrame = Time.frameCount; // its first row is selected next frame, so the press that opened it doesn't choose it
            Refresh();
        }

        public void Close()
        {
            if (!IsOpen) return;
            if (Selected && Selected.transform.IsChildOf(transform)) EventSystem.current.SetSelectedGameObject(null);
            gameObject.SetActive(false);
            GameSettings.Save();
            Closed?.Invoke();
        }

        void Update()
        {
            if (rebinding)
            {
                TickRebind();
                return;
            }
            if (Controls.Pressed("Menu/Back") || Controls.Pressed("Menu/Pause"))
            {
                Close();
                return;
            }
            if (Controls.Pressed("Menu/Previous Tab")) SwitchTab(-1);
            else if (Controls.Pressed("Menu/Next Tab")) SwitchTab(1);
            if (!Selected && Time.frameCount > openedFrame) Select(FirstRow); // also keeps a row lit after a click on empty space
        }

        // --- Tabs and rows -------------------------------------------------------------------------

        static GameObject Selected => EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;

        static void Select(Selectable what)
        {
            if (!EventSystem.current || !what) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(what.gameObject);
        }

        Selectable FirstRow => tab == SensitivityTab ? (settings.Count > 0 ? settings[0].Slider : resetButton) : (bindings.Count > 0 ? bindings[0].Button : resetButton);

        void SwitchTab(int by)
        {
            var was = Selected;
            bool shared = was == tabBar.gameObject || was == resetButton.gameObject || was == backButton.gameObject;
            ShowTab((tab + by + tabPages.Length) % tabPages.Length);
            // On a row of the old tab, go to the new tab's first row; on the bar or a button, stay put.
            if (!shared) Select(FirstRow);
        }

        void ShowTab(int index)
        {
            tab = index;
            for (int i = 0; i < tabPages.Length; i++) tabPages[i].SetActive(i == tab);
            tabBar.Show(tab);
            if (tab < tabHints.Length) hint.text = tabHints[tab];
            LinkRows();
        }

        /// <summary>Up and down go through the tab bar, this tab's rows, then the buttons, and wrap around.</summary>
        void LinkRows()
        {
            var order = new List<Selectable> { tabBar };
            if (tab == SensitivityTab) foreach (var row in settings) order.Add(row.Slider);
            else foreach (var row in bindings) order.Add(row.Button);
            order.Add(resetButton);
            order.Add(backButton);
            for (int i = 0; i < order.Count; i++)
            {
                var nav = new Navigation
                {
                    mode = Navigation.Mode.Explicit,
                    selectOnUp = order[(i - 1 + order.Count) % order.Count],
                    selectOnDown = order[(i + 1) % order.Count],
                };
                if (order[i] == resetButton) nav.selectOnLeft = nav.selectOnRight = backButton;
                if (order[i] == backButton) nav.selectOnLeft = nav.selectOnRight = resetButton;
                order[i].navigation = nav;
            }
        }

        void ResetTab()
        {
            if (tab == SensitivityTab) GameSettings.ResetAll();
            else Controls.ResetAll();
            Refresh();
        }

        void Refresh()
        {
            foreach (var row in settings) row.Refresh();
            foreach (var row in bindings) row.Refresh();
        }

        // --- Choosing a new input -----------------------------------------------------------------

        void StartRebind(BindingRow row)
        {
            rebinding = row;
            rebindStartedFrame = Time.frameCount; // the press that opened this isn't the new input
            hasNewInput = false;
            EventSystem.current.SetSelectedGameObject(null); // keys go to the rebind, not the rows
            rebindBox.SetActive(true);
            rebindName.text = Label(row.Action);
            rebindPrompt.text = pressPrompt;
            rebindWarning.text = "";
            rebindHint.text = waitingHint;
            confirmButton.gameObject.SetActive(false);
        }

        void TickRebind()
        {
            if (Time.frameCount == rebindStartedFrame) return;
            if (!hasNewInput)
            {
                if (Controls.Pressed("Menu/Pause")) EndRebind();
                else if (Controls.TryGetPressed(out newDevice, out newPath)) AskToConfirm();
                return;
            }
            if (Controls.Pressed("Menu/Submit")) ConfirmRebind();
            else if (Controls.Pressed("Menu/Back") || Controls.Pressed("Menu/Pause")) EndRebind();
        }

        void AskToConfirm()
        {
            hasNewInput = true;
            string color = ColorUtility.ToHtmlStringRGB(Palette.TealGlow);
            string name = Controls.NameOfPath(newPath);
            rebindPrompt.text = $"USE <color=#{color}>{name}</color> FOR {Label(rebinding.Action)}?";
            var other = Controls.AlsoUsedBy(rebinding.Action, newDevice, newPath);
            rebindWarning.text = other != null ? $"{name} IS ALREADY {Label(other)}. THE TWO WILL SWAP." : "";
            rebindHint.text = confirmHint;
            confirmButton.gameObject.SetActive(true);
        }

        void ConfirmRebind()
        {
            if (!rebinding || !hasNewInput) return;
            Controls.Assign(rebinding.Action, newDevice, newPath);
            EndRebind();
            Refresh();
        }

        static string Label(InputAction action) => action.name.ToUpperInvariant();

        void EndRebind()
        {
            var row = rebinding;
            rebinding = null;
            hasNewInput = false;
            rebindBox.SetActive(false);
            if (row) Select(row.Button);
        }
    }
}
