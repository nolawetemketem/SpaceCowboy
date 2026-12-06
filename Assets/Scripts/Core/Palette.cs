using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>Bebop-style colors, the same as the web game's palette.ts, plus helpers for toon materials.</summary>
    public static class Palette
    {
        public static readonly Color Amber = Hex("#ff8a1f");
        public static readonly Color AmberDim = Hex("#a8521a");
        public static readonly Color Teal = Hex("#3e8f90");
        public static readonly Color TealGlow = Hex("#8fe3dc");
        public static readonly Color Yellow = Hex("#f7d51d"); // emoticon yellow
        public static readonly Color Red = Hex("#d9261c");
        public static readonly Color Blush = Hex("#e8423a");
        public static readonly Color Crt = Hex("#0b0907");    // CRT black
        public static readonly Color LEDGreen = Hex("#5fe704");  // LED phosphor

        /// <summary>Your ship: a bold red hull, the strongest color on screen, with gunmetal engines.</summary>
        public static readonly Color Craft = Hex("#c63a2b");
        public static readonly Color CraftAccent = Hex("#4d5359");

        // Ed's gear (the floating menu screen): beige case, grey metal.
        public static readonly Color Case = Hex("#d9c7a0");
        public static readonly Color Lid = Hex("#9da3a4");
        public static readonly Color Hinge = Hex("#6d7375");

        public static readonly Color HologramBlue = Hex("#56e6ff");

        /// <summary>
        /// The sky by day and by night: the clear sky overhead (top) and just above the horizon (mid), and the
        /// dust/haze color (horizon), which hangs low over the ground and is what distant things fade into.
        /// Cast tints the whole picture (warm by day, cool by night). Atmosphere paints these; change them here.
        /// </summary>
        public readonly struct Sky
        {
            public readonly Color top, mid, horizon, cast;
            public Sky(string top, string mid, string horizon, string cast)
            {
                this.top = Hex(top); this.mid = Hex(mid); this.horizon = Hex(horizon); this.cast = Hex(cast);
            }
        }

        /// <summary>A hot, hazy day: blue overhead, cyan lower down, and dusty peach haze near the ground.</summary>
        public static readonly Sky DaySky = new("#2f8fc4", "#5cb8de", "#eacbaf", "#fff6e6");
        /// <summary>Deep dark purple, fading to a dusky glow at the horizon.</summary>
        public static readonly Sky NightSky = new("#35283c", "#5c4862", "#6b4a5e", "#e4ebff");

        /// <summary>"#rrggbb" to a Color. Plain C#, so it's safe in field initializers.</summary>
        public static Color Hex(string hex)
        {
            int rgb = System.Convert.ToInt32(hex.TrimStart('#'), 16);
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        static Shader toonShader, hologramShader;

        /// <summary>A new material with the SpaceCowboy/Hologram shader: see-through light with scanlines.</summary>
        public static Material Hologram(Color color)
        {
            if (!hologramShader) hologramShader = Shader.Find("SpaceCowboy/Hologram");
            var m = new Material(hologramShader);
            m.SetColor("_HoloColor", color);
            return m;
        }

        /// <summary>A new material with the SpaceCowboy/Toon shader: flat light bands, colored shadows, ink outlines.</summary>
        public static Material Toon(Color color, Texture texture = null)
        {
            if (!toonShader) toonShader = Shader.Find("SpaceCowboy/Toon");
            var m = new Material(toonShader);
            m.SetColor("_BaseColor", color);
            if (texture) m.SetTexture("_BaseMap", texture);
            return m;
        }

        /// <summary>
        /// A toon material for tech (ships, gadgets): it keeps its full color when the weather bleaches the world,
        /// so it stands out against the scenery.
        /// </summary>
        public static Material TechToon(Color color, Texture texture = null)
        {
            var m = Toon(color, texture);
            m.SetFloat("_Tech", 1f);
            return m;
        }

        /// <summary>A flat, unlit color (screens, glowing jets). Can be see-through.</summary>
        public static Material Unlit(Color color, Texture texture = null)
        {
            var m = new Material(Shader.Find("Sprites/Default")) { color = color };
            if (texture) m.mainTexture = texture;
            return m;
        }

        /// <summary>A basic shape with a toon material and no collider (for decoration).</summary>
        public static GameObject Shape(PrimitiveType type, string name, Transform parent, Vector3 localPosition, Vector3 scale, Material material, bool keepCollider = false)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            if (!keepCollider) Object.Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go;
        }
    }
}
