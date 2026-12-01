using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;

namespace SpaceCowboy
{
    /// <summary>
    /// Runs the game. You're a space cowboy: you live in a bunker in space and fly your jet to planets (maps)
    /// to compete. This scene holds the ship, camera, sun, HUD, the bunker and the menu; each planet is a map,
    /// a separate scene from Assets/Maps loaded on top of this one (see ArenaMap).
    ///   Home:       in the bunker (Bunker). The menu is on the left, your ship on its pad on the right.
    ///   Travelling: TRAIN or a match was chosen. The ship launches out of the bay into deep space, a wipe
    ///               covers the screen with the planet's title card while it loads, then a second wipe opens on
    ///               the planet and your ship flies in to its start spot. Then 3-2-1.
    ///   Playing:    Training (the simulator), a match (see Match) or a race (see Race). R resets the craft.
    ///               Esc or the controller's Menu button opens the in-game menu (MAIN MENU goes home).
    ///   Results:    a match has ended; its results are on screen (PLAY AGAIN or MAIN MENU).
    /// Your fighter (picked in CUSTOM) and its special (SpecialSlot) come with you everywhere.
    /// </summary>
    public class SpaceCowboyGame : MonoBehaviour
    {
        enum State { Home, Travelling, Playing, Results }

        public HoverCraft craft;
        public CraftInput input;
        public FollowCamera follow;
        public TimeOfDay timeOfDay;

        [Header("Maps")]
        [Tooltip("Where TRAIN takes you: the simulator (a scene name in Assets/Maps). It isn't up for the vote.")]
        public string trainingMap = "Simulator";
        [Tooltip("Testing: go straight into Training on this map (a scene name in Assets/Maps). Empty = start at home.")]
        public string testMap = "";

        /// <summary>Set when Play is pressed inside a map scene: go straight into Training on that map.</summary>
        public static string MapToTest;

        [Header("Look")]
        [Tooltip("Paint the Fighter: bold red hull, gunmetal engines.")]
        public bool webFighterColors = true;
        public float fieldOfView = 65f;

        [Header("Travel")]
        [Tooltip("The title card stays up at least this long, even if the planet loads faster.")]
        public float leastCardSeconds = 1.4f;
        [Tooltip("Seconds for your ship to fly in to its start spot on arrival.")]
        public float arrivalSeconds = 2.6f;
        [Tooltip("Seconds of countdown before play (3-2-1).")]
        public int countdown = 3;

        State state;
        Camera cam;
        Hud hud;
        StartMenu menu, pause; // the home menu in the bunker; the floating in-game menu
        Bunker bunker;
        Wipe wipe;
        ShipDestruction destruction;
        ShipWeapon weapon;
        Rigidbody body;

        ArenaMap map;
        string mapScene;
        TrainingBots trainingBots;
        CaptureTheFlag flagGame;
        Match match;
        Race race;
        MatchSetup setup;
        SpecialSlot special;
        bool holding; // counting down: everyone waits

        /// <summary>Where you start and come back: your team's spawn in a match, the map's start spot otherwise.</summary>
        Pose YourSpawn => race ? race.YourSpawn : match ? match.YourSpawn : new Pose(map.PlayerStartPosition, map.PlayerStartRotation);

        void GoToSpawn()
        {
            var pose = YourSpawn;
            craft.ResetTo(pose.position, pose.rotation);
        }

        IEnumerator Start()
        {
            cam = follow.GetComponent<Camera>();
            cam.fieldOfView = fieldOfView;
            cam.farClipPlane = Mathf.Max(cam.farClipPlane, 9000f); // see across the biggest maps, and the bunker's starfield
            body = craft.GetComponent<Rigidbody>();
            EnsureEventSystem();
            if (webFighterColors) PaintFighter();

            hud = Hud.Create();

            // Any ship can carry a ShipWeapon. If the Fighter doesn't have one in the scene, give it the default.
            weapon = craft.GetComponent<ShipWeapon>();
            if (!weapon) weapon = craft.gameObject.AddComponent<ShipWeapon>();
            hud.ShowAim(weapon, cam);
            MakeDestructible();
            var yourHealth = craft.GetComponent<Damageable>();
            yourHealth.regenPerSecond = 12f; // back to full a while after the shooting stops
            hud.TrackHealth(yourHealth);

            special = SpecialSlot.Attach(craft, Fighters.Chosen, hud, () => map, Enemies);
            hud.Results.PlayAgain += PlayAgain;
            hud.Results.MainMenu += GoHomeFromPlay;

            bunker = Bunker.Build(craft.transform);
            wipe = Wipe.Create();
            menu = StartMenu.CreateHome();
            menu.TrainingMap = trainingMap;
            menu.FighterPicture = FighterPortrait.Take(craft.transform.Find("BankPivot"));
            menu.TrainingChosen += () => StartCoroutine(Travel(new MatchSetup { mode = GameMode.Training, map = trainingMap, fighter = Fighters.Chosen }));
            menu.MatchChosen += chosen => StartCoroutine(Travel(chosen));
            menu.FighterChosen += fighter => special.SetFighter(fighter);
            pause = StartMenu.Create(cam);
            pause.Resumed += input.Clear; // presses made in the menu don't reach the ship
            pause.MainMenuChosen += GoHomeFromPlay;

            // A map scene's Play button, or the Testing field, goes straight into Training there.
            string straightTo = !string.IsNullOrEmpty(MapToTest) ? MapToTest : !string.IsNullOrEmpty(testMap) ? testMap : null;
            MapToTest = null;
            if (straightTo == null)
            {
                GoHome();
                yield break;
            }
            menu.Show(false);
            yield return LoadMap(straightTo);
            if (!map) yield break;
            SetUpMode(new MatchSetup { mode = GameMode.Training, map = mapScene, fighter = Fighters.Chosen });
            GoToSpawn();
            BeginPlay();
        }

        /// <summary>The ships you're up against: the other team in a match, the other racers, the bots in Training (for the Spy).</summary>
        IEnumerable<Transform> Enemies()
        {
            if (match) return match.EnemiesOfYou;
            if (race) return race.RivalsOfYou;
            if (trainingBots) return trainingBots.Ships;
            return Enumerable.Empty<Transform>();
        }

        // --- Home -----------------------------------------------------------------------------------

        /// <summary>In the bunker: your ship parked on its pad, the camera on it, the menu up.</summary>
        void GoHome()
        {
            state = State.Home;
            hud.Show(false);
            follow.enabled = false;
            Park(bunker.ShipPose);
            var view = bunker.HomeCamera(cam);
            cam.transform.SetPositionAndRotation(view.position, view.rotation);
            if (timeOfDay)
            {
                timeOfDay.AlwaysDay = true;
                timeOfDay.Indoors = false;
                timeOfDay.GetComponent<Atmosphere>().UseSpace();
            }
            menu.Show(true);
            menu.Unlock();
        }

        /// <summary>Hold the ship still at a pose, out of the physics and with the controls off (home, launch, arrival).</summary>
        void Park(Pose pose)
        {
            craft.controlsEnabled = false;
            craft.enabled = false;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None; // it's placed by hand; smoothing would fight that
            Place(pose);
        }

        /// <summary>Hand a parked ship back to the physics and the player (once the countdown's done).</summary>
        void Release()
        {
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            craft.enabled = true;
        }

        void Place(Pose pose)
        {
            craft.transform.SetPositionAndRotation(pose.position, pose.rotation);
            body.position = pose.position;
            body.rotation = pose.rotation;
        }

        /// <summary>MAIN MENU (in-game menu or results): wipe, leave the planet, and come home.</summary>
        void GoHomeFromPlay()
        {
            if (state != State.Playing && state != State.Results) return;
            StartCoroutine(ReturnHome());
        }

        IEnumerator ReturnHome()
        {
            state = State.Travelling;
            holding = false;
            craft.controlsEnabled = false;
            input.Clear();
            yield return wipe.Cover("HOME", "BACK TO THE BUNKER");
            hud.Results.Hide();
            TearDownMode();
            yield return UnloadMap();
            GoHome();
            yield return wipe.Reveal();
        }

        // --- Travelling ----------------------------------------------------------------------------

        /// <summary>TRAIN or a match: launch out of the bay, wipe to the planet's card while it loads, then arrive.</summary>
        IEnumerator Travel(MatchSetup chosen)
        {
            if (state != State.Home) yield break;
            state = State.Travelling;
            menu.Lock();
            menu.Show(false);

            // Launch: the ship lifts off and rockets out of the bay; the camera turns a little to watch it go.
            Quaternion homeView = cam.transform.rotation;
            for (float t = 0f; t < bunker.LaunchDuration; t += Time.deltaTime)
            {
                var pose = bunker.LaunchPose(t);
                Place(pose);
                var watch = Quaternion.LookRotation(pose.position - cam.transform.position);
                cam.transform.rotation = Quaternion.Slerp(homeView, watch, 0.35f * Mathf.SmoothStep(0f, 1f, t / 1.2f));
                yield return null;
            }

            // Travel: the title card covers the screen while the planet loads.
            yield return wipe.Cover(Maps.Label(chosen.map), chosen.Title);
            float coveredAt = Time.unscaledTime;
            yield return LoadMap(chosen.map);
            if (!map) yield break;
            SetUpMode(chosen);
            HoldBots(true);
            while (Time.unscaledTime - coveredAt < leastCardSeconds) yield return null;

            yield return Arrive();
        }

        /// <summary>
        /// Arrival: the wipe opens on the planet, the camera waiting behind your start spot, and your ship flies in
        /// from far off (top right) on a curve that swings past the camera and settles on the spot. Then the countdown.
        /// </summary>
        IEnumerator Arrive()
        {
            Pose spawn = YourSpawn;

            // Where the camera will sit once play starts: put the ship there for a moment and let the camera settle on it.
            Place(spawn);
            follow.enabled = true;
            follow.Snap();
            follow.enabled = false;
            Vector3 eye = cam.transform.position;
            Vector3 lookAt = eye + cam.transform.forward * 100f;

            Vector3 forward = spawn.rotation * Vector3.forward, right = spawn.rotation * Vector3.right, up = Vector3.up;
            Vector3 from = spawn.position + forward * 700f + up * 260f + right * 240f;
            Vector3 swing = spawn.position - forward * 10f - right * 60f + up * 25f;
            Place(new Pose(from, Quaternion.LookRotation(swing - from)));

            StartCoroutine(wipe.Reveal());
            for (float t = 0f; t < arrivalSeconds; t += Time.deltaTime)
            {
                float x = t / arrivalSeconds;
                float f = 1f - (1f - x) * (1f - x) * (1f - x); // fast in, settling at the end
                Vector3 at = Bezier(from, swing, spawn.position, f);
                Vector3 ahead = Bezier(from, swing, spawn.position, Mathf.Min(1f, f + 0.02f)) - at;
                var heading = ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead) : spawn.rotation;
                Place(new Pose(at, Quaternion.Slerp(heading, spawn.rotation, Mathf.SmoothStep(0f, 1f, (x - 0.6f) / 0.4f))));
                // The camera stays put and watches the ship come in, ending on the usual view.
                cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(at, lookAt, Mathf.SmoothStep(0f, 1f, x)) - eye);
                yield return null;
            }
            BeginPlay();
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) => (1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c;

        /// <summary>
        /// Count down with the ship held perfectly still on its spot (so it doesn't bob, and the camera holds steady),
        /// then hand it to the player on GO. A race counts down itself.
        /// </summary>
        void BeginPlay()
        {
            Park(YourSpawn);
            input.Clear(); // drop presses made in the menu
            follow.enabled = true;
            follow.Snap();
            hud.Show(true);
            state = State.Playing;
            if (race) return; // the race's own 3-2-1, which starts now (see Race.waitFor)
            StartCoroutine(Countdown());
        }

        IEnumerator Countdown()
        {
            holding = true;
            HoldBots(true);
            for (int n = countdown; n > 0; n--)
            {
                hud.ShowBigText(n.ToString());
                yield return new WaitForSeconds(1f);
            }
            hud.ShowBigText("GO!");
            holding = false;
            HoldBots(false);
            yield return new WaitForSeconds(0.6f);
            hud.ShowBigText("");
        }

        /// <summary>Keep the bots still (while travelling and counting down), or let them go. A race handles its own.</summary>
        void HoldBots(bool hold)
        {
            if (race) return;
            foreach (var bot in FindObjectsByType<BotPilot>(FindObjectsSortMode.None)) bot.enabled = !hold;
        }

        // --- Modes and maps ------------------------------------------------------------------------

        /// <summary>
        /// Set up what this mode needs on the loaded map: bots and any flags in Training,
        /// the bots and clock in a match, flags in capture the flag, the course and racers in a race.
        /// </summary>
        void SetUpMode(MatchSetup chosen)
        {
            TearDownMode();
            setup = chosen;
            special.SetFighter(chosen.fighter);
            bool flags = map.flagA && map.flagB && (chosen.mode == GameMode.CaptureTheFlag || chosen.mode == GameMode.Training);
            if (chosen.mode == GameMode.Training && map.trainingBots)
                trainingBots = TrainingBots.Create(map, craft, chosen.fighter);
            if (flags) flagGame = CaptureTheFlag.Create(map, craft, hud);
            if (chosen.mode == GameMode.Race)
            {
                race = Race.Create(chosen, map, craft, hud);
                race.Ended += ShowResults;
                race.waitFor = () => state != State.Playing; // its 3-2-1 starts once you've arrived
            }
            else if (chosen.mode != GameMode.Training)
            {
                match = Match.Create(chosen, map, craft, hud, flagGame);
                match.Ended += ShowResults;
            }
        }

        void TearDownMode()
        {
            if (trainingBots) Destroy(trainingBots.gameObject);
            if (flagGame) Destroy(flagGame.gameObject);
            if (match) Destroy(match.gameObject);
            if (race) Destroy(race.gameObject);
            trainingBots = null;
            flagGame = null;
            match = null;
            race = null;
            hud.HideMatch();
            hud.ShowBigText("");
        }

        void ShowResults(string heading, ResultsPanel.Table results)
        {
            state = State.Results;
            craft.controlsEnabled = false;
            if (flagGame) flagGame.enabled = false;
            pause.FlyOut();
            hud.SetMarkers(null, Color.white);
            hud.Results.Show(heading, setup.Title + " · " + Maps.Label(mapScene), results);
        }

        /// <summary>The same match again, straight away, on the same map.</summary>
        void PlayAgain()
        {
            if (state != State.Results) return;
            hud.Results.Hide();
            SetUpMode(setup);
            GoToSpawn();
            BeginPlay();
        }

        /// <summary>
        /// Make this map the one you're on: unload the old map's scene and load the new one on top of this scene.
        /// Does nothing if it's already loaded.
        /// </summary>
        IEnumerator LoadMap(string sceneName)
        {
            if (map && mapScene == sceneName) yield break;
            if (!Maps.All().Contains(sceneName))
            {
                Debug.LogError($"There's no map called \"{sceneName}\" in {Maps.Folder} (or it isn't in the build list: " +
                               "Space Cowboy ▸ Maps ▸ Update Build List).", this);
                var maps = Maps.All();
                if (maps.Count == 0) yield break;
                sceneName = maps[0];
            }

            TearDownMode();
            yield return UnloadMap();
            yield return SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);

            mapScene = sceneName;
            map = ArenaMap.In(SceneManager.GetSceneByName(sceneName));
            if (!map)
            {
                // Still playable: a map without an ArenaMap gets one at its origin.
                Debug.LogWarning($"The map \"{sceneName}\" has no ArenaMap, so the ship starts at its center. " +
                                 "Add one (see Space Cowboy ▸ Maps ▸ New Map for an example).", this);
                var holder = new GameObject("Arena (added by the game)");
                SceneManager.MoveGameObjectToScene(holder, SceneManager.GetSceneByName(sceneName));
                map = holder.AddComponent<ArenaMap>();
            }
            if (timeOfDay)
            {
                timeOfDay.AlwaysDay = false;
                timeOfDay.Indoors = map.indoors;
                timeOfDay.UseField(map.transform);
                timeOfDay.GetComponent<Atmosphere>().UseMap(map);
            }
        }

        /// <summary>Leave the planet you're on (if any).</summary>
        IEnumerator UnloadMap()
        {
            if (!string.IsNullOrEmpty(mapScene) && SceneManager.GetSceneByName(mapScene).isLoaded)
                yield return SceneManager.UnloadSceneAsync(mapScene);
            map = null;
            mapScene = null;
        }

        // --- Playing -------------------------------------------------------------------------------

        void Update()
        {
            if (state == State.Results)
            {
                hud.Results.Tick();
                return;
            }
            if (state != State.Playing) return;

            // The floating in-game menu comes up over the game without pausing it. The ship coasts while it's up.
            bool wrecked = destruction && destruction.Wrecked;
            bool blownUp = wrecked && !destruction.Returning; // once the hologram starts drawing in, you fly
            bool counting = holding || (race && race.Holding);
            if (!counting && body.isKinematic) Release(); // GO!
            craft.controlsEnabled = !pause.IsUp && !blownUp && !counting;
            if (pause.IsUp) return; // it reads its own input
            if (MenuPressed())
            {
                pause.FlyIn();
                return;
            }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
            // Testing only: K blows up your ship. (Using the Inspector's menu for this pauses the game while the menu is open.)
            if (destruction && !wrecked && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
                destruction.DestroyForTest();
#endif

            // Training safety valve. A destroyed ship is already on its way back.
            if (input.TakeResetCraft() && !wrecked)
            {
                if (flagGame) flagGame.PlayerReset();
                GoToSpawn();
                follow.Snap();
            }
        }

        void LateUpdate()
        {
            if (state != State.Home) return;
            // A slow drift of the home camera, so the bunker feels alive.
            var view = bunker.HomeCamera(cam);
            float t = Time.time;
            cam.transform.SetPositionAndRotation(view.position + new Vector3(Mathf.Sin(t * 0.3f), Mathf.Sin(t * 0.23f) * 0.5f, 0f) * 0.12f,
                view.rotation * Quaternion.Euler(Mathf.Sin(t * 0.17f) * 0.4f, Mathf.Sin(t * 0.21f) * 0.6f, 0f));
        }

        /// <summary>The Menu button on a controller (above the right stick), or Esc.</summary>
        static bool MenuPressed()
        {
            var keys = Keyboard.current;
            var pad = Gamepad.current;
            return (keys != null && keys.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame);
        }

        /// <summary>The player's ship can be destroyed too: it blows apart, then is projected back at the start spot.</summary>
        void MakeDestructible()
        {
            if (!craft.GetComponent<Damageable>()) craft.gameObject.AddComponent<Damageable>();
            destruction = craft.GetComponent<ShipDestruction>();
            if (!destruction) destruction = craft.gameObject.AddComponent<ShipDestruction>();
            destruction.Setup(craft.transform.Find("BankPivot"));
            destruction.WreckGone += () =>
            {
                GoToSpawn(); // your team's spawn point in a match
                follow.Snap();
                destruction.Materialize();
            };
        }

        /// <summary>Bold red hull, gunmetal engines. Only while playing; the assets stay as they are.</summary>
        void PaintFighter()
        {
            var hull = Palette.TechToon(Palette.Craft);
            var accent = Palette.TechToon(Palette.CraftAccent);
            var animator = craft.GetComponent<FighterAnimator>();
            foreach (var r in craft.GetComponentsInChildren<Renderer>(true))
            {
                bool engine = animator && ((animator.topEngine && r.transform.IsChildOf(animator.topEngine)) ||
                                           (animator.bottomEngine && r.transform.IsChildOf(animator.bottomEngine)));
                var materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = engine ? accent : hull;
                r.sharedMaterials = materials;
            }
        }

        /// <summary>The menu needs an EventSystem for the mouse; add one if the scene has none.</summary>
        static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>()) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            go.transform.SetParent(null);
        }
    }
}
