using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceCowboy.EditorTools
{
    /// <summary>Space Cowboy ▸ Maps in the menu bar: New Map… makes a playable map scene in Assets/Maps.</summary>
    public static class MapTools
    {
        const string HomeScenePath = "Assets/Scenes/" + Maps.HomeScene + ".unity";
        const string MapRigPath = "Assets/Prefabs/Map Rig.prefab";
        const string SkyPath = "Assets/Shaders/Materials/GradientSky.mat";

        [MenuItem("Space Cowboy/Maps/New Map…", priority = 1)]
        static void NewMap()
        {
            Directory.CreateDirectory(Maps.Folder);
            string path = EditorUtility.SaveFilePanelInProject("New map", "New Map", "unity", "Name the map. It's saved in Assets/Maps.", Maps.Folder);
            if (string.IsNullOrEmpty(path)) return;
            if (!path.StartsWith(Maps.Folder))
            {
                EditorUtility.DisplayDialog("New map", "Maps need to be saved in Assets/Maps, so the game can find them.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            CreateMap(path);
        }

        /// <summary>Make, save and open a new map scene: the Map Rig, a ground, an ArenaMap and its markers.</summary>
        public static void CreateMap(string path)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var rig = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MapRigPath), scene);
            RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            RenderSettings.fog = false;
            RenderSettings.sun = rig.GetComponentInChildren<Light>();

            // A big flat ground to start from.
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(2600f, 2f, 2600f);
            ground.transform.position = new Vector3(0f, -1f, 0f);
            ground.GetComponent<Renderer>().sharedMaterial = GroundMaterial();

            var arena = new GameObject("Arena");
            var map = arena.AddComponent<ArenaMap>();
            map.trainingBots = false;
            Teams(map, flagZ: 1000f, flagY: 120f, spawnZ: 1150f, spawnY: 100f);
            map.playAreaSize = new Vector3(2600f, 1200f, 2600f);
            var manager = new SerializedObject(rig.GetComponentInChildren<MapManager>());
            manager.FindProperty("map").objectReferenceValue = map;
            manager.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, path);
            UpdateBuildList();
            Debug.Log($"New map saved: {path}. Press Play in this scene to fly it in Training.");
        }

        /// <summary>A sandy toon material for new maps' ground, made once and shared (Assets/Maps/Materials/Ground.mat).</summary>
        static Material GroundMaterial()
        {
            const string path = Maps.Folder + "Materials/Ground.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material) return material;
            Directory.CreateDirectory(Maps.Folder + "Materials");
            material = new Material(Shader.Find("SpaceCowboy/Toon"));
            material.SetColor("_BaseColor", new Color(0.85f, 0.62f, 0.4f));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        /// <summary>Flag spots, team spawns and the start spot, facing each other along Z.</summary>
        static void Teams(ArenaMap map, float flagZ, float flagY, float spawnZ, float spawnY)
        {
            map.flagA = Marker("Flag A", map.transform, new Vector3(0f, flagY, -flagZ), 0f);
            map.flagB = Marker("Flag B", map.transform, new Vector3(0f, flagY, flagZ), 180f);
            map.teamASpawns = new[] { -40f, 0f, 40f }.Select((x, i) => Marker($"Team A Spawn {i + 1}", map.transform, new Vector3(x, spawnY, -spawnZ), 0f)).ToArray();
            map.teamBSpawns = new[] { -40f, 0f, 40f }.Select((x, i) => Marker($"Team B Spawn {i + 1}", map.transform, new Vector3(x, spawnY, spawnZ), 180f)).ToArray();
            map.playerStart = Marker("Player Start", map.transform, new Vector3(0f, spawnY, -spawnZ), 0f);
        }

        static Transform Marker(string name, Transform parent, Vector3 position, float facing)
        {
            var marker = new GameObject(name).transform;
            marker.SetParent(parent, false);
            marker.localPosition = position;
            marker.localRotation = Quaternion.Euler(0f, facing, 0f);
            return marker;
        }

        // --- The build list ------------------------------------------------------------------------

        /// <summary>Put Home and every map in Assets/Maps in the build list.</summary>
        [MenuItem("Space Cowboy/Maps/Update Build List", priority = 40)]
        public static void UpdateBuildList()
        {
            var scenes = new List<EditorBuildSettingsScene>();
            if (File.Exists(HomeScenePath)) scenes.Add(new EditorBuildSettingsScene(HomeScenePath, true));
            if (Directory.Exists(Maps.Folder))
                foreach (var path in Directory.GetFiles(Maps.Folder, "*.unity").OrderBy(p => p))
                    scenes.Add(new EditorBuildSettingsScene(path.Replace('\\', '/'), true));

            // Keep any other scenes someone added by hand, after ours.
            foreach (var existing in EditorBuildSettings.scenes)
                if (!scenes.Any(s => s.path == existing.path) && File.Exists(existing.path) && !existing.path.StartsWith(Maps.Folder))
                    scenes.Add(existing);

            if (!scenes.Select(s => s.path).SequenceEqual(EditorBuildSettings.scenes.Select(s => s.path)))
                EditorBuildSettings.scenes = scenes.ToArray();
            WriteMapList();
            AssetDatabase.SaveAssets(); // write the list to ProjectSettings now, not just when the project is next saved
            Debug.Log("Build list updated: " + string.Join(", ", scenes.Select(s => Path.GetFileNameWithoutExtension(s.path))));
        }

        const string MapListPath = "Assets/Scripts/World/MapFlags.cs";

        /// <summary>Note which maps have both flag spots in MapFlags (so the menu can offer them for capture the flag before loading them).</summary>
        static void WriteMapList()
        {
            if (!Directory.Exists(Maps.Folder)) return;
            var names = new List<string>();
            foreach (var path in Directory.GetFiles(Maps.Folder, "*.unity").OrderBy(p => p))
            {
                string text = File.ReadAllText(path);
                bool HasSpot(string field)
                {
                    var match = System.Text.RegularExpressions.Regex.Match(text, field + @": \{fileID: (-?\d+)");
                    return match.Success && match.Groups[1].Value != "0";
                }
                if (HasSpot("flagA") && HasSpot("flagB")) names.Add("\"" + Path.GetFileNameWithoutExtension(path) + "\"");
            }
            string code = "namespace SpaceCowboy\n{\n" +
                          "    /// <summary>Maps with both flag spots. Written by MapTools whenever a map scene changes; don't edit by hand.</summary>\n" +
                          "    public static class MapFlags\n    {\n" +
                          "        public static readonly string[] WithFlags = { " + string.Join(", ", names) + " };\n" +
                          "    }\n}\n";
            if (File.Exists(MapListPath) && File.ReadAllText(MapListPath) == code) return;
            File.WriteAllText(MapListPath, code);
            AssetDatabase.ImportAsset(MapListPath);
        }

        /// <summary>Whenever a scene in Assets/Maps is saved, added, moved or deleted, update the build list.</summary>
        class WatchMaps : AssetPostprocessor
        {
            static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
            {
                bool touched = imported.Concat(deleted).Concat(moved).Concat(movedFrom)
                    .Any(p => p.EndsWith(".unity") && (p.StartsWith(Maps.Folder) || p == HomeScenePath));
                if (touched) EditorApplication.delayCall += UpdateBuildList;
            }
        }
    }
}
