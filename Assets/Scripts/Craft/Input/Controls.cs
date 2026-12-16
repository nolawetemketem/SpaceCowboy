using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace SpaceCowboy
{
    /// <summary>The project-wide Controls asset (Assets/Input): reading actions, and saving the player's rebinds.</summary>
    public static class Controls
    {
        public const string Keyboard = "Keyboard", Gamepad = "Gamepad";
        const string SaveKey = "SpaceCowboy.Bindings";

        static InputActionAsset asset;

        static InputActionAsset Asset
        {
            get
            {
                if (asset) return asset;
                asset = InputSystem.actions;
                if (!asset)
                {
                    Debug.LogError("No project-wide input actions. Set Assets/Input/Controls in Project Settings > Input System Package.");
                    return null;
                }
                string saved = PlayerPrefs.GetString(SaveKey, "");
                if (saved != "") asset.LoadBindingOverridesFromJson(saved);
                asset.Enable();
                return asset;
            }
        }

        public static InputActionMap Flight => Asset?.FindActionMap("Flight", true);

        /// <summary>One entry per local player, as attached now: keyboard and mouse together, then each gamepad.</summary>
        public static List<InputDevice[]> PlayerDevices()
        {
            var players = new List<InputDevice[]>();
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null) players.Add(Mouse.current != null ? new InputDevice[] { keys, Mouse.current } : new InputDevice[] { keys });
            foreach (var pad in UnityEngine.InputSystem.Gamepad.all) players.Add(new InputDevice[] { pad });
            return players;
        }

        /// <summary>A copy of a map, like "Flight" (with your rebinds), that only reads these devices; destroy its asset when done.</summary>
        public static InputActionMap MapFor(string map, InputDevice[] devices)
        {
            if (!Asset) return null;
            var copy = Object.Instantiate(Asset);
            copy.LoadBindingOverridesFromJson(Asset.SaveBindingOverridesAsJson());
            copy.devices = devices;
            copy.Enable();
            return copy.FindActionMap(map, true);
        }

        /// <summary>The menus (and the UI's navigation) read only these devices; null: every device again.</summary>
        public static void MenuOnly(InputDevice[] devices)
        {
            if (Asset) Asset.devices = Only(devices);
            if (UnityEngine.EventSystems.EventSystem.current is { currentInputModule: UnityEngine.InputSystem.UI.InputSystemUIInputModule ui } && ui.actionsAsset)
                ui.actionsAsset.devices = Only(devices);
        }

        /// <summary>Null must stay null (every device): a null array converts to an empty list, which is no device at all.</summary>
        static UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice>? Only(InputDevice[] devices)
        {
            if (devices == null) return default;
            return new UnityEngine.InputSystem.Utilities.ReadOnlyArray<InputDevice>(devices);
        }

        /// <summary>An action by path, like "Flight/Fire" or "Menu/Submit".</summary>
        public static InputAction Action(string path) => Asset?.FindAction(path, true);

        public static bool Pressed(string path) => Action(path)?.WasPressedThisFrame() ?? false;
        public static bool Held(string path) => Action(path)?.IsPressed() ?? false;

        /// <summary>0 to 1, the strongest input on that device kind (null = any), past the dead zone.</summary>
        public static float Strength(InputAction action, string device = null)
        {
            float strongest = 0f;
            if (action == null) return 0f;
            foreach (var control in action.controls)
            {
                if (device != null && !On(control, device)) continue;
                if (control is InputControl<float> axis) strongest = Mathf.Max(strongest, DeadZone(axis.ReadValue()));
            }
            return strongest;
        }

        /// <summary>Pressed this frame on a keyboard key.</summary>
        public static bool KeyPressed(InputAction action) => KeyCheck(action, true);
        public static bool KeyHeld(InputAction action) => KeyCheck(action, false);

        static bool KeyCheck(InputAction action, bool thisFrame)
        {
            if (action == null) return false;
            foreach (var control in action.controls)
                if (control is ButtonControl button && On(control, Keyboard) && (thisFrame ? button.wasPressedThisFrame : button.isPressed)) return true;
            return false;
        }

        static bool On(InputControl control, string device) =>
            device == Keyboard ? control.device is UnityEngine.InputSystem.Keyboard : control.device is UnityEngine.InputSystem.Gamepad;

        public static float DeadZone(float value) => Mathf.Abs(value) < GameSettings.DeadZoneAmount ? 0f : value;

        // --- Rebinding -----------------------------------------------------------------------

        /// <summary>The action's single binding for a device kind, or -1.</summary>
        public static int BindingIndex(InputAction action, string device)
        {
            for (int i = 0; i < action.bindings.Count; i++)
            {
                var binding = action.bindings[i];
                if (!binding.isComposite && !binding.isPartOfComposite && binding.groups == device) return i;
            }
            return -1;
        }

        public static string PathOf(InputAction action, string device)
        {
            int i = BindingIndex(action, device);
            return i < 0 ? "" : action.bindings[i].effectivePath;
        }

        /// <summary>What the binding is called on screen, like "SPACE" or "RT".</summary>
        public static string NameOf(InputAction action, string device) => NameOfPath(PathOf(action, device));

        /// <summary>Another flight action already on this path for the same device, or null.</summary>
        public static InputAction AlsoUsedBy(InputAction action, string device, string path)
        {
            foreach (var other in Flight)
                if (other != action && PathOf(other, device) == path) return other;
            return null;
        }

        /// <summary>Give the action this input; whatever had it takes the action's old one.</summary>
        public static void Assign(InputAction action, string device, string path)
        {
            var other = AlsoUsedBy(action, device, path);
            if (other != null) other.ApplyBindingOverride(BindingIndex(other, device), PathOf(action, device));
            action.ApplyBindingOverride(BindingIndex(action, device), path);
            Save();
        }

        public static void ResetAll()
        {
            Flight.RemoveAllBindingOverrides();
            Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(SaveKey, Asset.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        /// <summary>Anything mappable pressed this frame, as a binding path.</summary>
        public static bool TryGetPressed(out string device, out string path)
        {
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null)
                foreach (var key in keys.allKeys)
                {
                    if (key == null || key == keys.escapeKey || !key.wasPressedThisFrame) continue;
                    device = Keyboard;
                    path = "<Keyboard>/" + key.name;
                    return true;
                }
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
                foreach (var (control, _) in PadNames)
                {
                    var button = pad.TryGetChildControl<ButtonControl>(control);
                    if (button == null || !button.wasPressedThisFrame) continue;
                    device = Gamepad;
                    path = "<Gamepad>/" + control;
                    return true;
                }
            device = path = null;
            return false;
        }

        static readonly (string path, string name)[] PadNames =
        {
            ("buttonSouth", "A"), ("buttonEast", "B"), ("buttonWest", "X"), ("buttonNorth", "Y"),
            ("leftShoulder", "LB"), ("rightShoulder", "RB"), ("leftTrigger", "LT"), ("rightTrigger", "RT"),
            ("select", "VIEW"), ("leftStickPress", "LEFT STICK CLICK"), ("rightStickPress", "RIGHT STICK CLICK"),
            ("dpad/up", "D-PAD UP"), ("dpad/down", "D-PAD DOWN"), ("dpad/left", "D-PAD LEFT"), ("dpad/right", "D-PAD RIGHT"),
            ("leftStick/up", "LEFT STICK UP"), ("leftStick/down", "LEFT STICK DOWN"),
            ("leftStick/left", "LEFT STICK LEFT"), ("leftStick/right", "LEFT STICK RIGHT"),
            ("rightStick/up", "RIGHT STICK UP"), ("rightStick/down", "RIGHT STICK DOWN"),
            ("rightStick/left", "RIGHT STICK LEFT"), ("rightStick/right", "RIGHT STICK RIGHT"),
        };

        public static string NameOfPath(string path)
        {
            if (path.StartsWith("<Gamepad>/"))
            {
                string control = path.Substring("<Gamepad>/".Length);
                foreach (var (p, name) in PadNames)
                    if (p == control) return name;
                return control.ToUpperInvariant();
            }
            string key = path.StartsWith("<Keyboard>/") ? path.Substring("<Keyboard>/".Length) : path;
            string shown = UnityEngine.InputSystem.Keyboard.current?.TryGetChildControl(key)?.displayName;
            return (string.IsNullOrEmpty(shown) ? key : shown).ToUpperInvariant();
        }
    }
}
