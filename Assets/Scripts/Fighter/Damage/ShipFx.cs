using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>One shared particle system for ship effects: explosion sparks, laser impacts and holographic motes.</summary>
    public static class ShipFx
    {
        static ParticleSystem system;

        /// <summary>Saturated fire-orange for sparks, from deep to hot.</summary>
        public static readonly Color SparkDeep = new Color(1f, 0.28f, 0.02f);
        public static readonly Color SparkHot = new Color(1f, 0.55f, 0.08f);

        /// <summary>A random spark color between deep and hot orange.</summary>
        public static Color Spark() => Color.Lerp(SparkDeep, SparkHot, Random.value);

        /// <summary>Make the particle system now, while the game loads, so the first explosion doesn't have to.</summary>
        public static void Prewarm()
        {
            if (!system) system = Build();
        }

        public static void Emit(Vector3 position, Vector3 velocity, float size, float seconds, Color color)
        {
            if (!system) system = Build();
            if (!system) return;
            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = velocity,
                startSize = size,
                startLifetime = seconds,
                startColor = color,
            };
            system.Emit(particle, 1);
        }

        /// <summary>The Ship FX prefab, from a Resources folder.</summary>
        static ParticleSystem Build()
        {
            var prefab = Resources.Load<ParticleSystem>("Ship FX");
            if (!prefab)
            {
                Debug.LogError("No Ship FX prefab in a Resources folder: no sparks.");
                return null;
            }
            return Object.Instantiate(prefab);
        }
    }
}
