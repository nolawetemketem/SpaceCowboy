using UnityEngine;
using UnityEngine.InputSystem;

namespace SpaceCowboy
{
    /// <summary>The player's flight input this frame, read from the Flight map in Controls.</summary>
    public class CraftInput : MonoBehaviour
    {
        /// <summary>-1 (brake/reverse) to 1 (accelerate).</summary>
        public float Throttle { get; private set; }
        /// <summary>Negative is left.</summary>
        public float Steer { get; private set; }
        /// <summary>Positive is nose up.</summary>
        public float Pitch { get; private set; }
        /// <summary>Continuous roll (right stick): negative is left.</summary>
        public float Roll { get; private set; }
        public bool FireHeld { get; private set; }
        public bool SpecialHeld => special != null && special.IsPressed();

        // The stick flicks past FlickOn and must drop under FlickOff before it can flick again.
        const float FlickOn = 0.6f, FlickOff = 0.3f;
        bool flipPressed, stickFlicked;
        Vector2Int flipPress, stickDirection;

        // One-shot presses wait here until FixedUpdate uses them.
        bool resetPressed, specialPressed;

        InputAction noseUp, noseDown, turnLeft, turnRight, rollLeft, rollRight, accelerate, brake, fire, special, reset;
        (InputAction action, Vector2Int way)[] flips;

        InputActionMap own; // a split-screen player's copy, read only from their devices

        void Awake() => Bind(Controls.Flight);

        /// <summary>Read only these devices from now on (split screen).</summary>
        public void UseOnly(InputDevice[] devices)
        {
            DropOwn();
            own = Controls.MapFor("Flight", devices);
            Bind(own);
        }

        void OnDestroy() => DropOwn();

        void DropOwn()
        {
            if (own != null) Destroy(own.asset);
            own = null;
        }

        void Bind(InputActionMap map)
        {
            enabled = map != null;
            if (map == null) return;
            noseUp = map["Nose Up"]; noseDown = map["Nose Down"];
            turnLeft = map["Turn Left"]; turnRight = map["Turn Right"];
            rollLeft = map["Roll Left"]; rollRight = map["Roll Right"];
            accelerate = map["Accelerate"]; brake = map["Brake"];
            fire = map["Fire"]; special = map["Special"]; reset = map["Reset Ship"];
            flips = new[]
            {
                (map["Flip Up"], Vector2Int.up), (map["Flip Down"], Vector2Int.down),
                (map["Flip Left"], Vector2Int.left), (map["Flip Right"], Vector2Int.right),
            };
        }

        void Update()
        {
            Pitch = (Controls.Strength(noseUp) - Controls.Strength(noseDown)) * GameSettings.UpDown.Multiplier;
            Steer = (Controls.Strength(turnRight) - Controls.Strength(turnLeft)) * GameSettings.LeftRight.Multiplier;
            Roll = Controls.Strength(rollRight) - Controls.Strength(rollLeft);
            Throttle = Mathf.Clamp01(Controls.Strength(accelerate) * GameSettings.Thrust.Multiplier)
                     - Mathf.Clamp01(Controls.Strength(brake) * GameSettings.Brake.Multiplier);
            FireHeld = fire.IsPressed();
            ReadFlips();

            specialPressed |= special.WasPressedThisFrame();
            resetPressed |= reset.WasPressedThisFrame();
        }

        /// <summary>True once per press: reading it uses it up.</summary>
        public bool TakeResetCraft() => Take(ref resetPressed);
        public bool TakeSpecial() => Take(ref specialPressed);

        /// <summary>A flip waiting to start or extend: true once per press, with its direction.</summary>
        public bool TakeFlip(out Vector2Int direction)
        {
            direction = flipPress;
            return Take(ref flipPressed);
        }

        public bool IsFlipHeld(Vector2Int direction)
        {
            if (stickFlicked && stickDirection == direction) return true;
            foreach (var (action, way) in flips)
                if (way == direction) return Controls.KeyHeld(action);
            return false;
        }

        void ReadFlips()
        {
            float strongest = 0f;
            Vector2Int direction = default;
            foreach (var (action, way) in flips)
            {
                if (Controls.KeyPressed(action)) PressFlip(way);
                float pad = Controls.Strength(action, Controls.Gamepad);
                if (pad <= strongest) continue;
                strongest = pad;
                direction = way;
            }

            if (stickFlicked)
            {
                if (strongest < FlickOff) stickFlicked = false;
                return;
            }
            if (strongest < FlickOn) return;
            stickDirection = direction;
            stickFlicked = true;
            PressFlip(direction);
        }

        void PressFlip(Vector2Int direction)
        {
            flipPress = direction;
            flipPressed = true;
        }

        /// <summary>Drop presses made on a menu.</summary>
        public void Clear() => specialPressed = resetPressed = flipPressed = false;

        static bool Take(ref bool pressed)
        {
            bool was = pressed;
            pressed = false;
            return was;
        }
    }
}
