using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace SpaceCowboy
{
    /// <summary>
    /// The air between the camera and everything else: how the weather looks. On a bright day, heat and humidity
    /// scatter the light, so the picture is hazy and sun-bleached, shadows are filled in, the sun glares and
    /// bright things bloom, like an old animated film shot through warm air.
    ///   Haze:    dust hangs low over the ground and thins out with height; things fade into the horizon color by
    ///            how much dust lies between them and you. The ground is hazy, the sky up high is clear.
    ///   Bleach:  everything that isn't tech loses some of its color (ships and gadgets keep theirs, so they read).
    ///   Glare:   the sun has a glowing halo; bloom spreads anything brighter than white, with lens flares off the sun.
    ///   Film:    a warm (day) or cool (night) cast, a light vignette and film grain. Contrast stays full: close
    ///            things keep deep shadows and dark lines; only the haze fades things, with distance.
    /// The colors (sky, horizon haze, cast) are Palette.DaySky and Palette.NightSky. TimeOfDay owns the sun and
    /// moon, and calls Apply whenever it switches. The numbers are fields here, so they can be tuned in the
    /// Inspector (changes show on the next switch).
    /// </summary>
    public class Atmosphere : MonoBehaviour
    {
        [System.Serializable]
        public class Weather
        {
            [Header("Haze")]
            [Tooltip("Nothing closer than this is hazed. At ground level, things this far away have almost faded into the horizon color.")]
            public float hazeStart, hazeEnd;
            [Tooltip("How high the dust reaches (world units): it thins out above the ground, so a few times this high the air is clear.")]
            public float dustHeight;
            [Range(0f, 1f), Tooltip("How much color non-tech things lose (0 = full color, 1 = grey).")]
            public float bleach;
            [Range(0f, 1f), Tooltip("How much the haze fills in shadows (0 = the toon shader's own, full-depth shadows).")]
            public float shadowLift;

            [Header("Glare")]
            [Tooltip("The glow around the sun (or moon) in the sky. 0 = no sun drawn.")]
            public float sunGlow;
            [Tooltip("The sun's disc, in degrees across.")]
            public float sunSize;
            [Tooltip("Bloom: how bright a thing must be to glow, and how strong the glow is.")]
            public float bloomThreshold, bloomIntensity;
            [Tooltip("Lens flares off the brightest spots (the sun).")]
            public float flare;

            [Header("Film")]
            [Range(-100f, 100f)] public float contrast;
            [Range(-100f, 100f)] public float saturation;
            [Range(0f, 1f)] public float vignette;
            [Range(0f, 1f)] public float grain;
        }

        public Weather brightDay = new()
        {
            hazeStart = 40f, hazeEnd = 1000f, dustHeight = 300f, bleach = 0.35f, shadowLift = 0f,
            sunGlow = 1.3f, sunSize = 3f, bloomThreshold = 0.92f, bloomIntensity = 0.85f, flare = 0.4f,
            contrast = 0f, saturation = 0f, vignette = 0.2f, grain = 0.22f,
        };

        public Weather night = new()
        {
            hazeStart = 120f, hazeEnd = 1500f, dustHeight = 300f, bleach = 0.25f, shadowLift = 0f,
            sunGlow = 0.6f, sunSize = 2f, bloomThreshold = 0.85f, bloomIntensity = 0.55f, flare = 0.12f,
            contrast = 0f, saturation = -8f, vignette = 0.28f, grain = 0.28f,
        };

        static readonly int WorldMuteId = Shader.PropertyToID("_WorldMute");
        static readonly int ShadowLiftId = Shader.PropertyToID("_ShadowLift");
        /// <summary>Indoors, light bounces around the room and fills the shadows in this much.</summary>
        const float IndoorShadowLift = 0.8f;

        /// <summary>An indoor map: soft, filled-in shadows (TimeOfDay sets it).</summary>
        public bool Indoors { get; set; }
        static readonly int HazeColorId = Shader.PropertyToID("_HazeColor");
        static readonly int HazeDensityId = Shader.PropertyToID("_HazeDensity");
        static readonly int HazeHeightId = Shader.PropertyToID("_HazeHeight");
        static readonly int HazeStartId = Shader.PropertyToID("_HazeStart");
        static readonly int HazeBaseId = Shader.PropertyToID("_HazeBase");

        Haze haze;
        bool clearAir; // no haze here (space, the simulator)
        Weather current;

        /// <summary>Home in space: no ground, so no haze and no haze clouds.</summary>
        public void UseSpace()
        {
            clearAir = true;
            ApplyHaze();
            if (!haze) haze = gameObject.AddComponent<Haze>();
            haze.Scatter(null);
        }

        /// <summary>
        /// A map has loaded: the haze is thickest at its ground (under the start spot, or at the start inside a
        /// tube), and haze clouds are scattered over it.
        /// </summary>
        public void UseMap(ArenaMap map)
        {
            Vector3 start = map.PlayerStartPosition;
            float ground = Mathf.Min(ArenaMap.GroundBelow(start).y, start.y);
            Shader.SetGlobalFloat(HazeBaseId, ground < start.y - 1500f ? start.y - 50f : ground);
            clearAir = !map.hazy;
            ApplyHaze();
            if (!haze) haze = gameObject.AddComponent<Haze>();
            haze.Scatter(map.hazy ? map : null);
        }

        VolumeProfile profile;
        Bloom bloom;
        ScreenSpaceLensFlare flare;
        ColorAdjustments grade;
        Vignette vignette;
        FilmGrain grain;

        /// <summary>Set the air for day or night, and paint the sky material (if there is one).</summary>
        public void Apply(bool isNight, Material sky)
        {
            var w = isNight ? night : brightDay;
            var colors = isNight ? Palette.NightSky : Palette.DaySky;
            if (!profile) BuildVolume();
            if (!haze) haze = gameObject.AddComponent<Haze>();
            haze.Color = Color.Lerp(colors.horizon, Color.white, 0.45f); // paler than the haze around it, so the banks read

            Shader.SetGlobalFloat(WorldMuteId, w.bleach);
            Shader.SetGlobalFloat(ShadowLiftId, Indoors ? IndoorShadowLift : w.shadowLift);

            RenderSettings.fog = false; // the toon shader does its own, height-based
            Shader.SetGlobalColor(HazeColorId, colors.horizon);
            current = w;
            ApplyHaze();

            if (sky)
            {
                sky.SetColor("_Top", colors.top);
                sky.SetColor("_Mid", colors.mid);
                sky.SetColor("_Horizon", colors.horizon);
                sky.SetFloat("_SunGlow", w.sunGlow);
                sky.SetFloat("_SunSize", w.sunSize);
            }

            bloom.threshold.value = w.bloomThreshold;
            bloom.intensity.value = w.bloomIntensity;
            bloom.tint.value = colors.cast;
            flare.intensity.value = w.flare;
            flare.tintColor.value = colors.cast;
            grade.contrast.value = w.contrast;
            grade.saturation.value = w.saturation;
            grade.colorFilter.value = colors.cast;
            vignette.intensity.value = w.vignette;
            grain.intensity.value = w.grain;
        }

        /// <summary>The haze for the current weather, or none in clear air. About 90% faded at hazeEnd, along the ground (ln 10 ≈ 2.3).</summary>
        void ApplyHaze()
        {
            if (current == null) current = brightDay;
            Shader.SetGlobalFloat(HazeDensityId, clearAir ? 0f : 2.3f / Mathf.Max(current.hazeEnd - current.hazeStart, 1f));
            Shader.SetGlobalFloat(HazeHeightId, current.dustHeight);
            Shader.SetGlobalFloat(HazeStartId, current.hazeStart);
        }

        /// <summary>A global post-processing volume, made in code, that the weather drives.</summary>
        void BuildVolume()
        {
            var go = new GameObject("Atmosphere (post-processing)");
            go.transform.SetParent(transform, false);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.name = "Atmosphere";
            volume.sharedProfile = profile;

            bloom = profile.Add<Bloom>(true);
            bloom.scatter.value = 0.8f;        // wide, soft glow: light spreading through humid air
            flare = profile.Add<ScreenSpaceLensFlare>(true);
            grade = profile.Add<ColorAdjustments>(true);
            grade.postExposure.value = 0f;
            grade.hueShift.value = 0f;
            vignette = profile.Add<Vignette>(true);
            vignette.smoothness.value = 0.45f;
            vignette.color.value = Color.black;
            grain = profile.Add<FilmGrain>(true);
            grain.type.value = FilmGrainLookup.Thin1;
            grain.response.value = 0.8f;
        }

        void OnDestroy()
        {
            // Leave the editor looking as the scene was built.
            Shader.SetGlobalFloat(WorldMuteId, 0f);
            Shader.SetGlobalFloat(ShadowLiftId, 0f);
            Shader.SetGlobalFloat(HazeDensityId, 0f);
            if (profile) Destroy(profile);
        }
    }
}
