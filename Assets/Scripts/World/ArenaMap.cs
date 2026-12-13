using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceCowboy
{
    /// <summary>Marks a scene as a map, and tells the game where things go in it.</summary>
    public class ArenaMap : MonoBehaviour
    {
        [Header("Training")]
        [Tooltip("Where your ship starts and comes back.")]
        public Transform playerStart;
        [Tooltip("Put bots out to fight in Training (the same bots as a free for all).")]
        [UnityEngine.Serialization.FormerlySerializedAs("practiceTargets")] // its old name, so saved maps keep their setting
        public bool trainingBots = true;
        [Tooltip("Dusty air: distant things fade into haze and cartoon haze clouds drift over the map (off for the simulator).")]
        [UnityEngine.Serialization.FormerlySerializedAs("hazeClouds")]
        public bool hazy = true;
        [Tooltip("An indoor map, like a bright, evenly lit room: light from overhead instead of the sun's angle, " +
                 "soft shading, and never night (the simulator).")]
        public bool indoors;

        [Header("Teams (1v1, 3v3)")]
        public Transform[] teamASpawns = new Transform[0];
        public Transform[] teamBSpawns = new Transform[0];

        [Header("Capture the flag")]
        [Tooltip("Each team's flag spot. With both set, the map plays capture the flag: a ring is built at each, " +
                 "facing the way the spot faces (its blue arrow), with the flag in the middle.")]
        public Transform flagA;
        public Transform flagB;

        [Header("Play area")]
        [Tooltip("The size of the playable space, centered on this object.")]
        public Vector3 playAreaSize = new Vector3(2600f, 1200f, 2600f);

        [Header("Gravity")]
        [Tooltip("How hard ships are pulled down (m/s²), heavy on purpose: off the throttle they drop. 0 = none, like space; 60 = the arcade's full pull.")]
        public float gravity = 45f;

        /// <summary>Where your ship starts in Training.</summary>
        public Vector3 PlayerStartPosition =>
            playerStart ? playerStart.position : GroundBelow(transform.position) + Vector3.up * 6f;

        public Quaternion PlayerStartRotation =>
            playerStart ? Level(playerStart.forward) : Level(transform.forward);

        /// <summary>The middle of the map, on the ground.</summary>
        public Vector3 Centre => GroundBelow(transform.position);

        IPlayArea[] areas;

        /// <summary>Is this spot inside the map?</summary>
        public bool Contains(Vector3 spot)
        {
            if (Areas.Length > 0)
            {
                foreach (var area in Areas) if (!area.Contains(spot)) return false;
                return true;
            }
            Vector3 local = transform.InverseTransformPoint(spot);
            return Mathf.Abs(local.x) <= playAreaSize.x / 2f && Mathf.Abs(local.y) <= playAreaSize.y / 2f && Mathf.Abs(local.z) <= playAreaSize.z / 2f;
        }

        /// <summary>The safe middle of the map nearest this spot: where to head when you're getting close to its edge.</summary>
        public Vector3 Inside(Vector3 spot)
        {
            foreach (var area in Areas) if (!area.Contains(spot)) return area.Inside(spot);
            if (Areas.Length > 0) return Areas[0].Inside(spot);
            return transform.position;
        }

        IPlayArea[] Areas
        {
            get
            {
                if (areas != null) return areas;
                var found = new List<IPlayArea>();
                foreach (var root in gameObject.scene.GetRootGameObjects()) found.AddRange(root.GetComponentsInChildren<IPlayArea>());
                return areas = found.ToArray();
            }
        }

        static readonly RaycastHit[] groundHits = new RaycastHit[32]; // reused, so asking every frame makes no garbage

        /// <summary>The ground under a spot: the highest solid, unmoving surface (not ships) at or just under it, so a ceiling or a bridge overhead never counts.</summary>
        public static Vector3 GroundBelow(Vector3 spot)
        {
            const float Slack = 30f; // a surface this far above the spot still counts as the ground under it
            Vector3 above = new Vector3(spot.x, spot.y + 500f, spot.z);
            int count = Physics.RaycastNonAlloc(above, Vector3.down, groundHits, 2000f, ~0, QueryTriggerInteraction.Ignore);
            float under = float.MaxValue, top = float.MaxValue;
            Vector3 ground = new Vector3(spot.x, -100000f, spot.z); // nothing below: no ground to keep above
            Vector3 first = ground;
            for (int i = 0; i < count; i++)
            {
                var hit = groundHits[i];
                if (hit.rigidbody != null) continue;
                if (hit.collider.GetComponentInParent<CaptureTheFlag>()) continue; // goal rings float; they aren't ground
                if (hit.distance < top) { top = hit.distance; first = hit.point; }
                if (hit.point.y <= spot.y + Slack && hit.distance < under) { under = hit.distance; ground = hit.point; }
            }
            if (under == float.MaxValue) ground = first;
            return ground;
        }

        // Gravity belongs to the space: anything physics moves here (not just the ships) feels the same pull.
        void OnEnable() => Physics.gravity = Vector3.down * gravity;

        /// <summary>The map in a loaded scene, or null if the scene has none.</summary>
        public static ArenaMap In(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var map = root.GetComponentInChildren<ArenaMap>(true);
                if (map) return map;
            }
            return null;
        }

        /// <summary>Facing this way, but level: no tilt up or down (anything pointing straight up faces +Z).</summary>
        public static Quaternion Level(Vector3 forward)
        {
            forward.y = 0f;
            return Quaternion.LookRotation(forward.sqrMagnitude > 1e-4f ? forward.normalized : Vector3.forward, Vector3.up);
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 1f, 1f, 0.25f);
            Gizmos.DrawWireCube(transform.position, playAreaSize);
            if (playerStart) Marker(playerStart, Color.white);
            foreach (var spawn in teamASpawns) if (spawn) Marker(spawn, Palette.Amber);
            foreach (var spawn in teamBSpawns) if (spawn) Marker(spawn, Palette.Teal);
            if (flagA) Flag(flagA, Palette.Amber);
            if (flagB) Flag(flagB, Palette.Teal);
        }

        static void Marker(Transform spot, Color color)
        {
            Gizmos.color = color;
            Gizmos.DrawWireSphere(spot.position, 4f);
            Gizmos.DrawLine(spot.position, spot.position + spot.forward * 12f);
        }

        static void Flag(Transform spot, Color color)
        {
            Gizmos.color = color;
            Gizmos.DrawLine(spot.position, spot.position + Vector3.up * 20f);
            Gizmos.DrawCube(spot.position + Vector3.up * 17f + spot.right * 3f, new Vector3(6f, 4f, 0.5f));
        }
    }

    /// <summary>A map piece that walls in the playable space (a barrier sphere, a ring tube).</summary>
    public interface IPlayArea
    {
        bool Contains(Vector3 spot);
        /// <summary>The middle of the space nearest this spot (the tube's middle line, the sphere's center).</summary>
        Vector3 Inside(Vector3 spot);
    }

    /// <summary>Every map the game knows about: the scenes in Assets/Maps that are in the build list.</summary>
    public static class Maps
    {
        public const string Folder = "Assets/Scenes/Maps/";
        /// <summary>The home scene: the bunker and the main menu.</summary>
        public const string HomeScene = "Home";
        /// <summary>The only map races are run on for now (its ring tube is the track).</summary>
        public const string RaceMap = "The Sewer";
        /// <summary>Maps switched off for now: left out of every menu and vote.</summary>
        public static readonly string[] Off = { "Desert", "Sky Island", "Underground City" };

        /// <summary>The scene names of all maps that are switched on, in build-list order.</summary>
        public static List<string> All()
        {
            var names = new List<string>();
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                string name = System.IO.Path.GetFileNameWithoutExtension(path);
                if (path.StartsWith(Folder) && System.Array.IndexOf(Off, name) < 0) names.Add(name);
            }
            return names;
        }

        /// <summary>The name shown for a map before it's loaded: its scene name in capitals.</summary>
        public static string Label(string sceneName) => sceneName.ToUpperInvariant();

        /// <summary>Maps with both flag spots, which can play capture the flag.</summary>
        public static bool HasFlags(string sceneName) => System.Array.IndexOf(MapFlags.WithFlags, sceneName) >= 0;
    }
}
