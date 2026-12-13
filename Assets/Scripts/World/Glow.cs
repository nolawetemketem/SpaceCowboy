using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Makes a ring (or anything) glow: a flat color bright enough to bloom, and a point light that lights up what's around it.</summary>
    [RequireComponent(typeof(Renderer))]
    public class Glow : MonoBehaviour
    {
        [Tooltip("The glow's color.")]
        public Color color = new Color(1f, 0.5411765f, 0.12156863f); // Palette.Amber
        [Tooltip("Over 1 blooms; much higher washes the color out toward white.")]
        public float brightness = 1.4f;
        [Tooltip("How far its light reaches (m); 0 = no light, just the glow.")]
        public float lightRange = 110f;
        [Tooltip("How bright its light is.")]
        public float lightIntensity = 3f;

        Material look;

        /// <summary>Add a glow to something built in code.</summary>
        public static Glow On(GameObject thing, Color color, float lightRange, float lightIntensity)
        {
            var glow = thing.AddComponent<Glow>();
            glow.color = color;
            glow.lightRange = lightRange;
            glow.lightIntensity = lightIntensity;
            glow.Apply();
            return glow;
        }

        void Start()
        {
            if (!look) Apply();
        }

        /// <summary>Put on the glowing look and the light.</summary>
        public void Apply()
        {
            if (look) Destroy(look);
            look = Palette.Unlit(new Color(color.r * brightness, color.g * brightness, color.b * brightness, 1f));
            var shape = GetComponent<Renderer>();
            shape.sharedMaterial = look;
            shape.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (lightRange <= 0f) return;
            if (!TryGetComponent(out Light light)) light = gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = lightRange;
            light.intensity = lightIntensity;
            light.shadows = LightShadows.None;
        }

        void OnDestroy()
        {
            if (look) Destroy(look);
        }
    }
}
