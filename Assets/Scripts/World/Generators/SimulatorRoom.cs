using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>
    /// The training simulator: a huge white box with a grid on every surface, as if you're practising in your
    /// ship's simulator rather than on a real planet. White blocks, pillars and rings stand around the floor
    /// to fly around and through. Built from a few numbers, centred on this object (see GeneratedShape).
    /// </summary>
    public class SimulatorRoom : GeneratedShape
    {
        public Vector3 size = new(2000f, 560f, 2000f);
        [Tooltip("How far apart the grid lines are.")]
        public float gridSpacing = 40f;
        public int blocks = 26;
        public int seed = 5;

        protected override void Build(Transform root)
        {
            var grid = GridTexture();
            Material Surface(float across, float up)
            {
                var m = Keep(Palette.Toon(Color.white, grid));
                m.SetTextureScale("_BaseMap", new Vector2(across / gridSpacing, up / gridSpacing));
                return m;
            }
            var floorMaterial = Surface(size.x, size.z);
            var wallMaterial = Surface(size.x, size.y);
            var block = Keep(Palette.Toon(Palette.Hex("#f2f2f4")));
            var accent = Keep(Palette.Unlit(Palette.TealGlow));

            float hx = size.x / 2f, hy = size.y / 2f, hz = size.z / 2f;
            // The floor, ceiling and four walls. Only the floor catches shadows; the lid and walls never cast any,
            // or the sun would leave the whole room in shade.
            Panel(root, "Floor", new Vector3(0f, -hy, 0f), new Vector3(size.x, 2f, size.z), floorMaterial, castsShadow: false);
            Panel(root, "Ceiling", new Vector3(0f, hy, 0f), new Vector3(size.x, 2f, size.z), floorMaterial, castsShadow: false);
            Panel(root, "Wall North", new Vector3(0f, 0f, hz), new Vector3(size.x, size.y, 2f), wallMaterial, castsShadow: false);
            Panel(root, "Wall South", new Vector3(0f, 0f, -hz), new Vector3(size.x, size.y, 2f), wallMaterial, castsShadow: false);
            Panel(root, "Wall East", new Vector3(hx, 0f, 0f), new Vector3(2f, size.y, size.z), wallMaterial, castsShadow: false);
            Panel(root, "Wall West", new Vector3(-hx, 0f, 0f), new Vector3(2f, size.y, size.z), wallMaterial, castsShadow: false);

            // A glowing teal line around the floor's edge: the simulator's bounds.
            Panel(root, "Edge North", new Vector3(0f, -hy + 1.5f, hz - 2f), new Vector3(size.x, 1f, 2f), accent, castsShadow: false);
            Panel(root, "Edge South", new Vector3(0f, -hy + 1.5f, -hz + 2f), new Vector3(size.x, 1f, 2f), accent, castsShadow: false);
            Panel(root, "Edge East", new Vector3(hx - 2f, -hy + 1.5f, 0f), new Vector3(2f, 1f, size.z), accent, castsShadow: false);
            Panel(root, "Edge West", new Vector3(-hx + 2f, -hy + 1.5f, 0f), new Vector3(2f, 1f, size.z), accent, castsShadow: false);

            // Obstacles: blocks and pillars to weave between, and rings to fly through. Kept clear of the middle start.
            var random = new System.Random(seed);
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < blocks; i++)
            {
                Vector3 at = new((Next() - 0.5f) * size.x * 0.85f, 0f, (Next() - 0.5f) * size.z * 0.85f);
                if (Mathf.Abs(at.x) < 150f && at.z < -500f) continue; // the start lane
                if (i % 3 == 0)
                {
                    float tall = size.y * Mathf.Lerp(0.4f, 0.95f, Next());
                    Panel(root, "Pillar", new Vector3(at.x, -hy + tall / 2f, at.z), new Vector3(40f, tall, 40f), block, castsShadow: true);
                }
                else if (i % 3 == 1)
                {
                    var s = new Vector3(Mathf.Lerp(60f, 180f, Next()), Mathf.Lerp(40f, 160f, Next()), Mathf.Lerp(60f, 180f, Next()));
                    Panel(root, "Block", new Vector3(at.x, -hy + s.y / 2f, at.z), s, block, castsShadow: true);
                }
                else
                {
                    var ring = new GameObject("Ring");
                    ring.transform.SetParent(root, false);
                    ring.transform.localPosition = new Vector3(at.x, -hy + Mathf.Lerp(80f, size.y * 0.7f, Next()), at.z);
                    ring.transform.localRotation = Quaternion.Euler(0f, Next() * 180f, 0f);
                    ring.AddComponent<MeshFilter>().sharedMesh = Keep(CaptureTheFlag.Ring(45f, 6f));
                    ring.AddComponent<MeshRenderer>().sharedMaterial = block;
                    ring.AddComponent<MeshCollider>();
                }
            }
        }

        static void Panel(Transform root, string name, Vector3 at, Vector3 scale, Material material, bool castsShadow)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(root, false);
            go.transform.localPosition = at;
            go.transform.localScale = scale;
            var look = go.GetComponent<Renderer>();
            look.sharedMaterial = material;
            look.shadowCastingMode = castsShadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>White with thin pale-grey lines along two edges: tiled, it makes the grid.</summary>
        Texture2D GridTexture()
        {
            var p = new TexturePainter(64, 64, Color.white);
            var line = Palette.Hex("#c9ccd4");
            p.FillRect(new UnityEngine.Rect(0f, 0f, 64f, 2f), line);
            p.FillRect(new UnityEngine.Rect(0f, 0f, 2f, 64f), line);
            var texture = Keep(p.ToTexture());
            texture.wrapMode = TextureWrapMode.Repeat;
            return texture;
        }
    }
}
