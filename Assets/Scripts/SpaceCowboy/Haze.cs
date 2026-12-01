using System.Collections.Generic;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>
    /// Haze clouds: cartoon banks of dust drifting low over the ground. Each is one lumpy, living shape drawn with
    /// the toon shader (flat light bands, ink outlines), in a pale haze color, so it matches the rest of the game.
    ///   Shape:  a ball pushed out into a few big bulges (lobes) plus some slow noise, with a flattish bottom.
    ///           The lobes roll around and the noise churns, so the outline keeps changing.
    ///   Motion: clouds drift on the wind and follow the ground's height. At the map's edge a cloud shrinks
    ///           away and puffs up again somewhere else on the map.
    ///   Bouncy: they're solid. A ship that flies into one bounces off (Bounce) and the cloud wobbles like jelly;
    ///           it's a bump, not a crash. Bots steer around them like walls, and a fighter behind one is hidden
    ///           from bots (Hides). The Atmosphere makes this, scatters clouds over each map (Scatter) and
    /// colors them for day or night.
    /// </summary>
    public class Haze : MonoBehaviour
    {
        [Tooltip("How many clouds drift over a map.")]
        public int clouds = 22;
        [Tooltip("A cloud's size (half-width, half-height, half-depth): smallest and biggest.")]
        public Vector3 smallest = new(70f, 50f, 55f), biggest = new(150f, 95f, 115f);
        [Tooltip("The highest a cloud floats above the ground. Most stay low.")]
        public float top = 160f;
        [Tooltip("Which way, and how fast, the clouds drift (units per second).")]
        public Vector3 wind = new(14f, 0f, 6f);
        [Tooltip("How fast the shapes churn (1 = normal).")]
        public float churn = 1f;

        const int Lobes = 9, ReshapeEvery = 3; // frames between reshapes (staggered), to keep it cheap
        const float GrowSeconds = 4f, EdgeMargin = 120f;
        const float ColliderSeconds = 0.5f; // how often a cloud's collider catches up with its changing shape
        const float Springiness = 0.9f, LeastBounce = 35f; // share of the speed into the cloud sent back out, and the least
        const float WobbleSize = 0.12f, WobbleSpeed = 16f, WobbleFade = 3f;

        class Cloud
        {
            public Transform transform;
            public Mesh mesh;
            public Vector3[] points;
            public Vector3 size, velocity;
            public Vector3[] lobeDirections = new Vector3[Lobes];
            public float[] lobeStrengths = new float[Lobes], lobeSpins = new float[Lobes];
            public float seed, altitude, grown, radius;
            public bool leaving, built;
            public MeshCollider shape;
            public Mesh hull; // a much simpler copy of the shape for the collider (Unity's limit is 256 faces)
            public Vector3[] hullPoints;
            public float colliderAge, wobble;
        }

        static readonly Dictionary<Collider, Cloud> byCollider = new();
        static PhysicsMaterial springy;

        static readonly List<Cloud> all = new();
        static Vector3[] sphere; // a round, seamless ball's directions (icosphere); every cloud is shaped from it
        static int[] triangles;
        static Vector3[] rough;  // the same, with far fewer points, for the colliders
        static int[] roughTriangles;
        Material material;
        ArenaMap map;

        /// <summary>The clouds' color (the toon shader adds the light and shadow bands).</summary>
        public Color Color { set { Material.SetColor("_BaseColor", value); } }

        Material Material
        {
            get
            {
                if (material) return material;
                material = Palette.Toon(Color.white);
                // Soft shading: the shadow side is a light lavender, not the scenery's dark shadow.
                material.SetColor("_ShadowColor", Palette.Hex("#c4b6cc"));
                material.SetColor("_NightShadowColor", Palette.Hex("#7d6a8a"));
                return material;
            }
        }

        /// <summary>Clear the old map's clouds and scatter new ones over this map's ground.</summary>
        public void Scatter(ArenaMap newMap)
        {
            foreach (var c in all) if (c.transform) { Destroy(c.mesh); Destroy(c.hull); Destroy(c.transform.gameObject); }
            all.Clear();
            byCollider.Clear();
            map = newMap;
            if (!map) return;
            if (sphere == null)
            {
                (sphere, triangles) = MakeSphere(4);
                (rough, roughTriangles) = MakeSphere(1);
            }
            for (int i = 0; i < clouds; i++)
            {
                var cloud = Make();
                if (!PlaceSomewhere(cloud)) { byCollider.Remove(cloud.shape); Destroy(cloud.mesh); Destroy(cloud.transform.gameObject); continue; }
                cloud.grown = 1f; // already there when the map opens
                all.Add(cloud);
            }
        }

        Cloud Make()
        {
            var c = new Cloud();
            c.transform = new GameObject("Haze Cloud").transform;
            c.transform.SetParent(transform, false);
            c.mesh = new Mesh { name = "Haze Cloud" };
            c.mesh.MarkDynamic();
            c.points = new Vector3[sphere.Length];
            c.transform.gameObject.AddComponent<MeshFilter>().sharedMesh = c.mesh;
            var look = c.transform.gameObject.AddComponent<MeshRenderer>();
            look.sharedMaterial = Material;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // haze doesn't cast hard shadows

            // Solid: a collider shaped like the cloud (its rounded outer hull), moved along with it.
            var body = c.transform.gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            springy ??= new PhysicsMaterial("Haze Cloud")
            {
                bounciness = Springiness, bounceCombine = PhysicsMaterialCombine.Maximum,
                dynamicFriction = 0f, staticFriction = 0f, frictionCombine = PhysicsMaterialCombine.Minimum,
            };
            c.hull = new Mesh { name = "Haze Cloud Hull" };
            c.hullPoints = new Vector3[rough.Length];
            c.shape = c.transform.gameObject.AddComponent<MeshCollider>();
            c.shape.convex = true;
            c.shape.sharedMaterial = springy;
            byCollider[c.shape] = c;
            c.colliderAge = Random.Range(0f, ColliderSeconds); // spread the updates out
            Reshape(c);
            return c;
        }

        /// <summary>A fresh shape and drift for a cloud.</summary>
        void Reshape(Cloud c)
        {
            c.size = Vector3.Lerp(smallest, biggest, Random.value);
            c.radius = Mathf.Max(c.size.x, c.size.z) * 1.2f;
            c.seed = Random.Range(0f, 1000f);
            for (int i = 0; i < Lobes; i++)
            {
                // Bulges mostly on top and around the sides, like a cumulus.
                float around = Random.Range(0f, Mathf.PI * 2f), up = Random.Range(0.05f, 1.1f);
                c.lobeDirections[i] = new Vector3(Mathf.Cos(around), up, Mathf.Sin(around)).normalized;
                c.lobeStrengths[i] = Random.Range(0.35f, 0.8f);
                c.lobeSpins[i] = Random.Range(-0.12f, 0.12f);
            }
            c.velocity = Quaternion.Euler(0f, Random.Range(-20f, 20f), 0f) * wind * Random.Range(0.7f, 1.3f);
            c.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        }

        /// <summary>Put a cloud low over the ground somewhere in the map. False if no spot was found.</summary>
        bool PlaceSomewhere(Cloud c)
        {
            Vector3 size = map.playAreaSize;
            for (int tries = 0; tries < 30; tries++)
            {
                Vector3 spot = map.transform.TransformPoint(new Vector3(
                    Random.Range(-0.45f, 0.45f) * size.x, Random.Range(-0.5f, 0.5f) * size.y, Random.Range(-0.45f, 0.45f) * size.z));
                Vector3 ground = ArenaMap.GroundBelow(spot);
                if (ground.y < spot.y - 1500f) continue; // nothing below: no ground for haze to hang over
                float low = Random.value;
                c.altitude = c.size.y * 0.6f + top * low * low;
                spot = ground + Vector3.up * c.altitude;
                if (!map.Contains(spot)) continue;
                c.transform.position = spot;
                return true;
            }
            return false;
        }

        void Update()
        {
            if (!map) return;
            float dt = Time.deltaTime, t = Time.time * churn;
            foreach (var c in all)
            {
                if (!c.transform) continue;

                // Drift, and keep a steady height over the ground below.
                Vector3 p = c.transform.position + c.velocity * dt;
                Vector3 ground = ArenaMap.GroundBelow(p);
                if (ground.y > p.y - 1500f) p.y = Mathf.Lerp(p.y, ground.y + c.altitude, 1f - Mathf.Exp(-0.5f * dt));
                c.transform.position = p;

                // Near the map's edge (or out of it), shrink away; then re-form somewhere else.
                if (!c.leaving && NearEdge(p)) c.leaving = true;
                c.grown = Mathf.MoveTowards(c.grown, c.leaving ? 0f : 1f, dt / GrowSeconds);
                if (c.leaving && c.grown <= 0f)
                {
                    Reshape(c);
                    c.leaving = !PlaceSomewhere(c);
                }
                // Grow in and out, plus a jelly wobble after something bounces off it (squash one way, stretch the other).
                float g = c.grown * c.grown * (3f - 2f * c.grown);
                c.wobble *= Mathf.Exp(-WobbleFade * dt);
                float w = c.wobble * WobbleSize * Mathf.Sin(Time.time * WobbleSpeed);
                c.transform.localScale = new Vector3(1f + w, 1f - w, 1f + w) * Mathf.Max(g, 0.001f);

                if ((Time.frameCount + all.IndexOf(c)) % ReshapeEvery == 0 || !c.built) Shape(c, t);
                c.colliderAge += dt;
                if (c.colliderAge >= ColliderSeconds && c.built)
                {
                    c.colliderAge = 0f;
                    c.shape.sharedMesh = null; // re-reading the mesh rebuilds the collider's shape
                    for (int v = 0; v < rough.Length; v++) c.hullPoints[v] = Point(c, rough[v], t);
                    c.hull.vertices = c.hullPoints;
                    if (c.hull.GetIndexCount(0) == 0) c.hull.triangles = roughTriangles;
                    c.hull.RecalculateBounds();
                    c.shape.sharedMesh = c.hull;
                }
                c.shape.enabled = g > 0.3f; // a cloud that's only just forming (or fading) is still soft
            }
        }

        bool NearEdge(Vector3 p)
        {
            if (!map.Contains(p)) return true;
            Vector3 local = map.transform.InverseTransformPoint(p), half = map.playAreaSize * 0.5f;
            return Mathf.Abs(local.x) > half.x - EdgeMargin || Mathf.Abs(local.z) > half.z - EdgeMargin;
        }

        /// <summary>Push the ball out into rolling lobes and churning noise: the cloud's shape this frame.</summary>
        void Shape(Cloud c, float t)
        {
            for (int i = 0; i < Lobes; i++)
                c.lobeDirections[i] = Quaternion.Euler(0f, c.lobeSpins[i] * 60f * Time.deltaTime * ReshapeEvery * churn, 0f) * c.lobeDirections[i];
            for (int v = 0; v < sphere.Length; v++) c.points[v] = Point(c, sphere[v], t);
            c.mesh.vertices = c.points;
            if (!c.built) { c.mesh.triangles = triangles; c.built = true; }
            c.mesh.RecalculateNormals();
            c.mesh.RecalculateBounds();
        }

        /// <summary>Where the cloud's surface is in direction d (from its middle) right now.</summary>
        static Vector3 Point(Cloud c, Vector3 d, float t)
        {
            // Round bumps: each lobe swells the part of the ball facing it, tightly, so they read as separate puffs.
            float r = 0.55f;
            for (int i = 0; i < Lobes; i++)
            {
                float toward = Mathf.Max(0f, Vector3.Dot(d, c.lobeDirections[i]));
                toward *= toward; toward *= toward; // ^4
                r = Mathf.Max(r, 0.55f + c.lobeStrengths[i] * toward * 1.1f) + c.lobeStrengths[i] * toward * 0.15f;
            }
            r += (Noise(d * 1.7f, c.seed + t * 0.12f) - 0.5f) * 0.3f;
            Vector3 point = new Vector3(d.x * c.size.x, d.y * c.size.y, d.z * c.size.z) * r;
            point.y = Mathf.Max(point.y, -c.size.y * 0.3f); // a flattish bottom, like a cloud sitting on air
            return point;
        }

        /// <summary>Smooth noise in 3D (0..1), from three 2D slices.</summary>
        static float Noise(Vector3 p, float offset) =>
            (Mathf.PerlinNoise(p.x + offset, p.y) + Mathf.PerlinNoise(p.y, p.z + offset) + Mathf.PerlinNoise(p.z + offset * 0.7f, p.x)) / 3f;

        /// <summary>An icosphere: a ball with evenly spread points and no seams, so the bands and outlines stay clean.</summary>
        static (Vector3[], int[]) MakeSphere(int subdivisions)
        {
            float g = (1f + Mathf.Sqrt(5f)) / 2f;
            var points = new List<Vector3>
            {
                new(-1, g, 0), new(1, g, 0), new(-1, -g, 0), new(1, -g, 0),
                new(0, -1, g), new(0, 1, g), new(0, -1, -g), new(0, 1, -g),
                new(g, 0, -1), new(g, 0, 1), new(-g, 0, -1), new(-g, 0, 1),
            };
            for (int i = 0; i < points.Count; i++) points[i] = points[i].normalized;
            var faces = new List<int>
            {
                0,11,5, 0,5,1, 0,1,7, 0,7,10, 0,10,11, 1,5,9, 5,11,4, 11,10,2, 10,7,6, 7,1,8,
                3,9,4, 3,4,2, 3,2,6, 3,6,8, 3,8,9, 4,9,5, 2,4,11, 6,2,10, 8,6,7, 9,8,1,
            };
            for (int s = 0; s < subdivisions; s++)
            {
                var middles = new Dictionary<long, int>();
                int Middle(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (middles.TryGetValue(key, out int found)) return found;
                    points.Add(((points[a] + points[b]) * 0.5f).normalized);
                    return middles[key] = points.Count - 1;
                }
                var finer = new List<int>();
                for (int f = 0; f < faces.Count; f += 3)
                {
                    int a = faces[f], b = faces[f + 1], c = faces[f + 2];
                    int ab = Middle(a, b), bc = Middle(b, c), ca = Middle(c, a);
                    finer.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                faces = finer;
            }
            return (points.ToArray(), faces.ToArray());
        }

        /// <summary>Is this one of the haze clouds?</summary>
        public static bool IsCloud(Collider collider) => collider && byCollider.ContainsKey(collider);

        /// <summary>
        /// A ship hit something: if it was a haze cloud, spring it back out (at least LeastBounce fast, however
        /// slowly it came in), set the cloud wobbling, and return true (a bump, not a crash).
        /// </summary>
        public static bool Bounce(Collision hit, Rigidbody ship)
        {
            if (!byCollider.TryGetValue(hit.collider, out var cloud)) return false;
            Vector3 normal = hit.contactCount > 0 ? hit.GetContact(0).normal : (ship.position - cloud.transform.position).normalized;
            Vector3 v = ship.linearVelocity;
            // Physics has usually stopped the ship by now, so use how fast it hit (into the cloud's surface).
            float into = Mathf.Max(-Vector3.Dot(v, normal), Mathf.Abs(Vector3.Dot(hit.relativeVelocity, normal)));
            ship.linearVelocity = Vector3.ProjectOnPlane(v, normal) + normal * Mathf.Max(into * Springiness, LeastBounce);
            cloud.wobble = Mathf.Clamp01(cloud.wobble + into / 60f);
            return true;
        }

        /// <summary>True when a haze cloud hides 'target' from 'eye': the target is inside one, or one is in the way.</summary>
        public static bool Hides(Vector3 eye, Vector3 target)
        {
            Vector3 line = target - eye;
            float length = line.magnitude;
            if (length < 1f) return false;
            Vector3 along = line / length;
            foreach (var c in all)
            {
                if (!c.transform || c.grown < 0.5f) continue;
                Vector3 centre = c.transform.position;
                float r = c.radius * 0.7f * c.grown; // the solid-looking middle
                if ((target - centre).sqrMagnitude < r * r) return true;
                float t = Mathf.Clamp(Vector3.Dot(centre - eye, along), 0f, length);
                if ((eye + along * t - centre).sqrMagnitude < r * r && (eye - centre).sqrMagnitude > r * r) return true;
            }
            return false;
        }

        void OnDestroy()
        {
            foreach (var c in all) { if (c.mesh) Destroy(c.mesh); if (c.hull) Destroy(c.hull); }
            all.Clear();
            byCollider.Clear();
            if (material) Destroy(material);
        }
    }
}
