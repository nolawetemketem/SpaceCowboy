using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>
    /// Home: your bunker in space, where the game starts and the main menu lives. A greybox hangar built in code
    /// (real art comes later), far above every planet so the two never meet: a launch pad with your ship on
    /// it, walls and girders, light strips, and a launch bay open to a starfield with a couple of distant
    /// planets. The ship launches out of the bay (LaunchPose) on its way to a planet.
    /// Everything is sized from the ship, so it fits whatever model the ship has, and the hangar is kept snug
    /// around it so the jet looks big.
    /// </summary>
    public class Bunker : MonoBehaviour
    {
        /// <summary>Where the bunker floats: far above every map, so nothing from a planet is ever in view.</summary>
        public static readonly Vector3 Spot = new(0f, 30000f, 0f);
        const float LaunchSeconds = 3.2f;

        float shipLength;
        Vector3 pad;          // where the ship rests (its position)
        Vector3 bayDirection; // out of the bay, into space

        /// <summary>How long the launch takes, from lift-off until the ship is a speck.</summary>
        public float LaunchDuration => LaunchSeconds;

        /// <summary>The ship's resting pose on the pad, facing the open bay.</summary>
        public Pose ShipPose => new(pad, Quaternion.LookRotation(bayDirection));

        public static Bunker Build(Transform ship)
        {
            var bunker = new GameObject("Bunker (home)").AddComponent<Bunker>();
            bunker.transform.position = Spot;
            bunker.shipLength = ShipLength(ship);
            bunker.BuildHangar();
            return bunker;
        }

        /// <summary>The ship's size, from its drawn parts (about 10 for the Fighter).</summary>
        static float ShipLength(Transform ship)
        {
            var renderers = ship.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return 10f;
            var bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            return Mathf.Max(bounds.size.x, bounds.size.z, 4f);
        }

        /// <summary>
        /// The home camera: back in the hangar's corner, looking past the ship at the open bay, framed so the ship
        /// sits on the right of the screen (the menu is on the left) with space beyond it.
        /// </summary>
        public Pose HomeCamera(Camera camera)
        {
            float s = shipLength;
            Vector3 right = Vector3.Cross(Vector3.up, bayDirection);
            // Close in, so the jet looks big: behind and to the left of it, a little above.
            Vector3 eye = pad - bayDirection * (s * 0.85f) - right * (s * 0.65f) + Vector3.up * (s * 0.4f);
            // Aim to the ship's left and a little past it, so it lands right of centre with the bay beyond.
            Vector3 aim = pad + bayDirection * (s * 0.4f) - right * (s * 0.45f) + Vector3.up * (s * 0.02f);
            return new Pose(eye, Quaternion.LookRotation(aim - eye));
        }

        /// <summary>
        /// The ship's pose t seconds into the launch: it lifts off the pad, noses out of the bay, then rockets
        /// away into deep space (up and to one side), shrinking to a speck.
        /// </summary>
        public Pose LaunchPose(float t)
        {
            float s = shipLength;
            Vector3 right = Vector3.Cross(Vector3.up, bayDirection);
            float lift = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 0.6f)) * s * 0.35f;
            float go = Mathf.Max(0f, t - 0.5f);
            float along = go * go * s * 7f + go * s * 1.5f; // slow, then fast
            float climb = go * go * s * 1.4f;
            float drift = go * go * s * 1.1f;
            Vector3 position = pad + Vector3.up * (lift + climb) + bayDirection * along + right * drift;
            Vector3 heading = (bayDirection * (go * s * 14f + s * 1.5f) + Vector3.up * (go * s * 2.8f) + right * (go * s * 2.2f)).normalized;
            return new Pose(position, Quaternion.LookRotation(heading));
        }

        // --- The greybox ----------------------------------------------------------------------------

        void BuildHangar()
        {
            float s = shipLength;
            bayDirection = Vector3.forward;
            pad = transform.position + Vector3.up * (s * 0.15f);
            Vector3 o = transform.position;

            var wall = Palette.Toon(Palette.Hex("#8c8f96"));      // scenery: bleached a little by the weather
            var trim = Palette.TechToon(Palette.Hex("#4d5359"));  // gunmetal
            var floor = Palette.Toon(Palette.Hex("#5e6168"));
            var padTop = Palette.TechToon(Palette.Hex("#3b3e44"));
            var amber = Palette.Unlit(Palette.Amber);
            var teal = Palette.Unlit(Palette.TealGlow);

            // The hangar: tight around the ship, so the jet reads big: under 2.5 ships wide, about one tall, the front (+Z)
            // open to space. Everything in it is sized off k, half the ship's length.
            float k = s * 0.5f;
            float w = k * 4.6f, h = k * 2.2f, back = -k * 2.2f, bayZ = k * 1.4f;
            float d = bayZ - back, mid = (bayZ + back) / 2f;
            Box("Floor", new Vector3(0f, -0.5f, mid), new Vector3(w, 1f, d), floor);
            Box("Ceiling", new Vector3(0f, h + 0.5f, mid), new Vector3(w, 1f, d), wall);
            Box("Back Wall", new Vector3(0f, h / 2f, back), new Vector3(w, h, 1f), wall);
            Box("Left Wall", new Vector3(-w / 2f, h / 2f, mid), new Vector3(1f, h, d), wall);
            Box("Right Wall", new Vector3(w / 2f, h / 2f, mid), new Vector3(1f, h, d), wall);

            // The bay's frame: a thick lip around the opening, with amber hazard light along it.
            float lip = k * 0.35f;
            Box("Bay Top", new Vector3(0f, h - lip / 2f, bayZ), new Vector3(w, lip, lip), trim);
            Box("Bay Left", new Vector3(-w / 2f + lip / 2f, h / 2f, bayZ), new Vector3(lip, h, lip), trim);
            Box("Bay Right", new Vector3(w / 2f - lip / 2f, h / 2f, bayZ), new Vector3(lip, h, lip), trim);
            Box("Bay Light", new Vector3(0f, h - lip - k * 0.03f, bayZ - lip / 2f - 0.01f), new Vector3(w - lip * 2f, k * 0.04f, k * 0.02f), amber);
            Box("Bay Sill Light", new Vector3(0f, 0.05f, bayZ), new Vector3(w - lip * 2f, 0.1f, k * 0.08f), amber);

            // Girders across the ceiling and ribs down the walls.
            for (int i = 0; i < 4; i++)
            {
                float z = back + k * 0.4f + i * (d - k * 0.8f) / 3f;
                Box("Girder", new Vector3(0f, h - k * 0.1f, z), new Vector3(w, k * 0.2f, k * 0.16f), trim);
                Box("Rib Left", new Vector3(-w / 2f + k * 0.12f, h / 2f, z), new Vector3(k * 0.16f, h, k * 0.16f), trim);
                Box("Rib Right", new Vector3(w / 2f - k * 0.12f, h / 2f, z), new Vector3(k * 0.16f, h, k * 0.16f), trim);
                Box("Wall Light", new Vector3(-w / 2f + 0.6f, h * 0.7f, z + k * 0.4f), new Vector3(0.05f, k * 0.06f, k * 0.4f), teal);
            }

            // The launch pad: a low disc with a lit ring, filling most of the floor, and two guide lights at the bay.
            var disc = Palette.Shape(PrimitiveType.Cylinder, "Launch Pad", transform, Vector3.zero, new Vector3(s * 1.2f, s * 0.05f, s * 1.2f), padTop, keepCollider: true);
            disc.transform.localPosition = new Vector3(0f, s * 0.025f, 0f);
            Palette.Shape(PrimitiveType.Cylinder, "Pad Ring", transform, new Vector3(0f, s * 0.052f, 0f), new Vector3(s * 1.26f, 0.02f, s * 1.26f), amber);
            Palette.Shape(PrimitiveType.Cylinder, "Pad Centre", transform, new Vector3(0f, s * 0.055f, 0f), new Vector3(s * 1.08f, 0.02f, s * 1.08f), padTop);
            foreach (float x in new[] { -k * 0.6f, k * 0.6f })
                Box("Guide Light", new Vector3(x, 0.06f, bayZ - k * 0.2f), new Vector3(k * 0.2f, 0.12f, k * 0.1f), teal);

            // Crates and a fuel tank, so the hangar reads as a place.
            Box("Crate", new Vector3(-w * 0.38f, k * 0.22f, back + k * 0.45f), Vector3.one * k * 0.44f, trim);
            Box("Crate", new Vector3(-w * 0.38f + k * 0.5f, k * 0.15f, back + k * 0.4f), Vector3.one * k * 0.3f, wall);
            Palette.Shape(PrimitiveType.Cylinder, "Fuel Tank", transform, new Vector3(w * 0.38f, k * 0.4f, back + k * 0.45f), new Vector3(k * 0.5f, k * 0.4f, k * 0.5f), Palette.TechToon(Palette.Amber), keepCollider: true);

            // The roof would shade the whole hangar from the sun: none of the hangar casts shadows (it's lit like a studio).
            foreach (var piece in GetComponentsInChildren<Renderer>()) piece.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            BuildSpace(o + bayDirection * (s * 40f));
        }

        void Box(string name, Vector3 local, Vector3 size, Material material) =>
            Palette.Shape(PrimitiveType.Cube, name, transform, local, size, material, keepCollider: true);

        /// <summary>Outside the bay: a starfield all around and a couple of planets far away.</summary>
        void BuildSpace(Vector3 ahead)
        {
            var stars = Palette.Shape(PrimitiveType.Sphere, "Starfield", transform, Vector3.zero, Vector3.one * 8000f, Palette.Unlit(Color.white, StarTexture()));
            stars.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            float s = shipLength;
            Planet("Far Planet", ahead + new Vector3(s * 60f, s * 25f, s * 260f), s * 70f, Palette.Hex("#b5532f"));
            Planet("Moon", ahead + new Vector3(-s * 90f, s * 50f, s * 330f), s * 20f, Palette.Hex("#9aa0b5"));
        }

        void Planet(string name, Vector3 at, float radius, Color color)
        {
            var planet = Palette.Shape(PrimitiveType.Sphere, name, transform, Vector3.zero, Vector3.one * radius * 2f, Palette.TechToon(color));
            planet.transform.position = at;
            planet.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Texture2D starTexture;

        /// <summary>Deep purple-black space with scattered stars, a few bigger and tinted.</summary>
        static Texture2D StarTexture()
        {
            if (starTexture) return starTexture;
            const int w = 2048, h = 1024;
            var p = new TexturePainter(w, h, Palette.Hex("#0d0a14"));
            var random = new System.Random(7);
            for (int i = 0; i < 1600; i++)
            {
                var spot = new Vector2((float)random.NextDouble() * w, (float)random.NextDouble() * h);
                float size = random.NextDouble() < 0.08 ? 2.4f : 1.1f;
                var color = random.NextDouble() < 0.15 ? Palette.TealGlow : random.NextDouble() < 0.1 ? Palette.Amber : Color.white;
                color.a = 0.5f + (float)random.NextDouble() * 0.5f;
                p.Fill(TexturePainter.Ellipse(spot, new Vector2(size, size), 0f), color);
            }
            return starTexture = p.ToTexture();
        }
    }
}
