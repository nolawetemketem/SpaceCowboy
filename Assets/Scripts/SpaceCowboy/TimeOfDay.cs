using System;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>
    /// Day and night (ported from the web game's palette.ts): the sun by day, a dim, cool moon by night.
    /// It follows the player's clock, live: day from 6:00 to 18:00. (Not a player setting; maps may choose later.)
    /// The sky's colors are Palette.DaySky and Palette.NightSky.
    /// The haze, bloom and glare that go with each are the Atmosphere's (on the same object).
    /// </summary>
    public class TimeOfDay : MonoBehaviour
    {
        [Tooltip("The key light: the sun by day, the moon by night.")]
        public Light sun;

        [Header("Day")]
        [Tooltip("Light the day like the web game: its sun's direction and warm white color. Off = your scene's own sun.")]
        public bool webDaySun = true;
        public Color webSunColor = Palette.Hex("#fff0d8");
        [Tooltip("2 = the toon shader shows colors exactly as they are.")]
        public float webSunIntensity = 2f;
        [Tooltip("The way the web game's sunlight travels (from the sky toward the ground).")]
        public Vector3 webSunDirection = new Vector3(25f, -50f, 15f);

        [Header("Night")]
        public Color moonColor = Palette.Hex("#aab4e6");
        public float moonIntensity = 0.65f;
        [Tooltip("The way the moonlight travels (from the sky toward the ground).")]
        public Vector3 moonDirection = new Vector3(-20f, -40f, -25f);

        const int DayStart = 6, DayEnd = 18;
        const float ClockCheckSeconds = 30f;

        public bool IsNight { get; private set; }

        /// <summary>
        /// The web game's sun and moon directions are given relative to the field (its +Z points at goal A).
        /// The game sets this to the Training Arena, so the light falls on the field the same way here.
        /// </summary>
        public Transform field;

        // The day look, as the scene was built.
        Quaternion dayRotation;
        Color dayColor;
        float dayIntensity;
        bool dayUsesTemperature;
        Material sky;
        float untilClockCheck;
        Atmosphere atmosphere;

        void Awake()
        {
            atmosphere = GetComponent<Atmosphere>();
            if (!atmosphere) atmosphere = gameObject.AddComponent<Atmosphere>();
            if (!sun) sun = RenderSettings.sun;
            if (sun)
            {
                dayRotation = sun.transform.rotation;
                dayColor = webDaySun ? webSunColor : sun.color;
                dayIntensity = webDaySun ? webSunIntensity : sun.intensity;
                dayUsesTemperature = !webDaySun && sun.useColorTemperature;
            }
            // Work on a copy of the sky material, so switching to night never changes the asset itself.
            if (RenderSettings.skybox && RenderSettings.skybox.HasProperty("_Top"))
            {
                sky = new Material(RenderSettings.skybox);
                RenderSettings.skybox = sky;
            }
            PlayerPrefs.DeleteKey("SpaceCowboy.TimeOfDay"); // the old Settings choice, now gone
            untilClockCheck = ClockCheckSeconds;
            clockNight = ClockSaysNight();
            Apply();
        }

        void OnDestroy()
        {
            Shader.SetGlobalFloat("_ToonNight", 0f); // leave the editor looking like day
        }

        /// <summary>Light the field the way the web game does, turned to match where the field sits.</summary>
        public void UseField(Transform arena)
        {
            field = arena;
            Apply();
        }

        void Update()
        {
            // Follow the player's clock: switch to night at 18:00 and back at 6:00.
            untilClockCheck -= Time.unscaledDeltaTime;
            if (untilClockCheck > 0f) return;
            untilClockCheck = ClockCheckSeconds;
            if (ClockSaysNight() == clockNight) return;
            clockNight = !clockNight;
            Apply();
        }

        static bool ClockSaysNight()
        {
            int hour = DateTime.Now.Hour;
            return hour < DayStart || hour >= DayEnd;
        }

        bool clockNight, alwaysDay, indoors;
        /// <summary>Indoors, the light comes from overhead (a little off straight down, so things still have a shape).</summary>
        static readonly Vector3 CeilingLight = new(0.06f, -1f, 0.04f);

        /// <summary>No night here, whatever the clock says: space (the bunker), where the sun always shines.</summary>
        public bool AlwaysDay
        {
            set { alwaysDay = value; Apply(); }
        }

        /// <summary>An indoor map (the simulator): lit from overhead like a bright room, soft shading, never night.</summary>
        public bool Indoors
        {
            set { indoors = value; Apply(); }
        }

        void Apply()
        {
            bool night = clockNight && !alwaysDay && !indoors;
            IsNight = night;
            // Every toon material slides its shadows toward its night shadow color.
            Shader.SetGlobalFloat("_ToonNight", night ? 1f : 0f);
            if (sun)
            {
                Quaternion turn = field ? Quaternion.Euler(0f, field.eulerAngles.y, 0f) : Quaternion.identity;
                if (indoors) sun.transform.rotation = Quaternion.LookRotation(CeilingLight.normalized);
                else if (night) sun.transform.rotation = Quaternion.LookRotation(turn * moonDirection.normalized);
                else sun.transform.rotation = webDaySun ? Quaternion.LookRotation(turn * webSunDirection.normalized) : dayRotation;
                sun.useColorTemperature = !night && dayUsesTemperature;
                sun.color = night ? moonColor : dayColor;
                sun.intensity = night ? moonIntensity : dayIntensity;
            }
            atmosphere.Indoors = indoors;
            atmosphere.Apply(night, sky); // the sky's colors, the haze and the fog
        }
    }
}
