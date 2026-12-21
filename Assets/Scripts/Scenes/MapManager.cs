using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace SpaceCowboy
{
    /// <summary>Runs a map scene (part of the Map Rig prefab): sets up the chosen mode, flies you in, counts down, and handles the in-game menu, results and the trip home. Each player who joined in the LOCAL lobby gets their own part of the screen.</summary>
    [DefaultExecutionOrder(-200)] // copies the player rig before anything on it wakes up
    public class MapManager : MonoBehaviour
    {
        enum State { Arriving, Playing, Results, Leaving }

        /// <summary>One local player: their ship, camera, HUD and input.</summary>
        class Player
        {
            public int index;
            public FighterMovement craft;
            public FollowCamera follow;
            public Camera cam;
            public Hud hud;
            public CraftInput input;
            public Rigidbody body;
            public ShipDestruction destruction;
            public SpecialSlot special;
            public Pose spawn;
        }

        [Header("Required")]
        [Tooltip("Player 1's ship, camera and HUD; copied for each extra player.")]
        [SerializeField] FighterMovement craft;
        [SerializeField] FollowCamera follow;
        [SerializeField] Hud hud;

        [Header("Optional")]
        [Tooltip("Empty: the ArenaMap in this scene.")]
        [SerializeField] ArenaMap map;
        [Tooltip("Seats, teams and spawns; without it, every mode runs with just you.")]
        [SerializeField] Roster roster;
        [Tooltip("The in-game menu.")]
        [SerializeField] FloatingTv floatingTv;
        [SerializeField] TimeOfDay timeOfDay;
        [Tooltip("Made once and kept across scenes (Prefabs/UI/Wipe).")]
        [SerializeField] Wipe wipePrefab;

        [Header("Tuning")]
        [Tooltip("The title card stays up at least this long, even if the map loads faster.")]
        [SerializeField] float leastCardSeconds = 1.4f;
        [Tooltip("Seconds for your ship to fly in to its start spot.")]
        [SerializeField] float arrivalSeconds = 2.6f;
        [Tooltip("Seconds of countdown before play (3-2-1).")]
        [SerializeField] int countdown = 3;
        [Tooltip("Side by side spacing of extra players at the map's start spot (Training).")]
        [SerializeField] float playerSpacing = 30f;
        [Tooltip("Orange boost rings built in a loop round the map in Training, besides the map's own glowing rings.")]
        [SerializeField] int trainingRings = 8;
        [Tooltip("Yellow targets in Training: two hits destroy one and give the shooter nitro.")]
        [SerializeField] int trainingTargets = 8;

        State state;
        MatchSetup setup;
        Wipe wipe;
        readonly List<Player> players = new();
        readonly List<FighterMovement> crafts = new();
        readonly List<Hud> huds = new();
        List<InputDevice[]> devices;
        readonly List<FloatingTv> tvCopies = new(); // the results for the other players' views (they only look; player 1 chooses)
        CaptureTheFlag flagGame;
        Match match;
        Race race;
        Practice practice;
        bool holding; // counting down: everyone waits

        /// <summary>Where a player starts and comes back: their seat's spawn in a match, beside the map's start spot otherwise.</summary>
        Pose SpawnOf(Player p) =>
            race ? race.SpawnOf(p.index) : match ? match.SpawnOf(p.index)
            : new Pose(map.PlayerStartPosition + map.PlayerStartRotation * Vector3.right * (p.index * playerSpacing), map.PlayerStartRotation);

        void Awake()
        {
            if (!map) map = ArenaMap.In(gameObject.scene);
            if (!map)
            {
                Debug.LogError("MapManager: this scene has no ArenaMap, so the ship starts at the scene's center.", this);
                map = new GameObject("Arena (added by MapManager)").AddComponent<ArenaMap>();
            }
            setup = MatchSetup.Current ?? new MatchSetup { mode = GameMode.Training };
            MatchSetup.Current = null;
            devices = setup.mode == GameMode.Training ? null : setup.devices; // the players who joined in the lobby; Training is always one player
            AddPlayers(Mathf.Clamp(devices?.Count ?? 1, 1, Mathf.Min(MatchSetup.MaxPlayers, setup.Seats)));
        }

        /// <summary>Player 1 uses the rig's ship, camera and HUD; each extra player gets copies, and everyone gets a part of the screen.</summary>
        void AddPlayers(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var ship = i == 0 ? craft : Instantiate(craft, craft.transform.parent);
                var view = i == 0 ? follow : Instantiate(follow, follow.transform.parent);
                var overlay = i == 0 ? hud : Instantiate(hud, hud.transform.parent);
                if (i > 0)
                {
                    ship.name = $"{craft.name} {i + 1}";
                    view.name = $"{follow.name} {i + 1}";
                    overlay.name = $"{hud.name} {i + 1}";
                    view.target = ship;
                    if (view.TryGetComponent(out AudioListener ears)) Destroy(ears);
                }
                players.Add(new Player
                {
                    index = i, craft = ship, follow = view, cam = view.GetComponent<Camera>(), hud = overlay,
                    input = ship.GetComponent<CraftInput>(), body = ship.GetComponent<Rigidbody>(), destruction = ship.GetComponent<ShipDestruction>(),
                });
                crafts.Add(ship);
                huds.Add(overlay);
            }
            if (count == 1) return; // one player: the whole screen
            foreach (var p in players)
            {
                p.cam.rect = Part(p.index, count);
                p.hud.FitTo(p.cam.rect);
            }
        }

        /// <summary>One view per player: 2 side by side, 3 with player 1 across the top, 4 in quarters.</summary>
        static Rect Part(int i, int count) => count switch
        {
            2 => new Rect(i * 0.5f, 0f, 0.5f, 1f),
            3 => i == 0 ? new Rect(0f, 0.5f, 1f, 0.5f) : new Rect((i - 1) * 0.5f, 0f, 0.5f, 0.5f),
            _ => new Rect(i % 2 * 0.5f, i < 2 ? 0.5f : 0f, 0.5f, 0.5f),
        };

        IEnumerator Start()
        {
            wipe = Wipe.Ensure(wipePrefab);
            setup.map = gameObject.scene.name;
            setup.fighter ??= Fighters.Chosen;

            foreach (var p in players)
            {
                if (players.Count > 1 && p.input) p.input.UseOnly(devices[p.index]);
                p.hud.ShowAim(p.craft.GetComponent<ShipWeapon>(), p.cam);
                p.hud.TrackHealth(p.craft.GetComponent<Damageable>());
                if (p.destruction) MakeDestructible(p);
                var owner = p;
                p.special = SpecialSlot.Attach(p.craft, setup.FighterOf(p.index), p.hud, () => map, () => Enemies(owner));
            }
            if (floatingTv)
            {
                floatingTv.Results.PlayAgain += PlayAgain;
                floatingTv.Results.MainMenu += GoHome;
                floatingTv.Resumed += ClearInputs; // presses made in the menu don't reach the ships
                floatingTv.MainMenuChosen += GoHome;
                foreach (var p in players.Skip(1))
                {
                    var copy = Instantiate(floatingTv, floatingTv.transform.parent);
                    copy.name = $"{floatingTv.name} {p.index + 1}";
                    copy.HoldBy(p.cam);
                    copy.gameObject.SetActive(true); // wakes it, and it hides itself
                    tvCopies.Add(copy);
                }
            }
            if (timeOfDay)
            {
                timeOfDay.Indoors = map.indoors;
                timeOfDay.UseField(map.transform);
                if (timeOfDay.TryGetComponent(out Atmosphere air)) air.UseMap(map);
            }

            SetUpMode();
            if (wipe && wipe.Covered)
            {
                HoldBots(true);
                while (Time.unscaledTime - wipe.CoveredAt < leastCardSeconds) yield return null;
                yield return Arrive();
            }
            else
            {
                foreach (var p in players) p.spawn = SpawnOf(p);
                BeginPlay(); // Play pressed in this scene: straight in
            }
        }

        /// <summary>The ships a player is up against: the other team in a match, the other racers, the bots in Training (for the Spy).</summary>
        IEnumerable<Transform> Enemies(Player p)
        {
            if (race) return race.RivalsOf(p.craft.transform);
            return roster ? roster.EnemiesOf(p.craft.transform) : Enumerable.Empty<Transform>();
        }

        void ClearInputs()
        {
            foreach (var p in players) if (p.input) p.input.Clear();
        }

        // --- The ships -----------------------------------------------------------------------------

        /// <summary>Hold a ship still at a pose, out of the physics and with the controls off (arrival, countdown).</summary>
        static void Park(Player p, Pose pose)
        {
            p.craft.controlsEnabled = false;
            p.craft.enabled = false;
            p.body.isKinematic = true;
            p.body.interpolation = RigidbodyInterpolation.None; // placed by hand; smoothing would fight that
            Place(p, pose);
        }

        /// <summary>Hand a parked ship back to the physics and its player.</summary>
        static void Release(Player p)
        {
            p.body.isKinematic = false;
            p.body.interpolation = RigidbodyInterpolation.Interpolate;
            p.body.linearVelocity = Vector3.zero;
            p.body.angularVelocity = Vector3.zero;
            p.craft.enabled = true;
        }

        static void Place(Player p, Pose pose)
        {
            p.craft.transform.SetPositionAndRotation(pose.position, pose.rotation);
            p.body.position = pose.position;
            p.body.rotation = pose.rotation;
        }

        void GoToSpawn(Player p)
        {
            p.spawn = SpawnOf(p);
            p.craft.ResetTo(p.spawn.position, p.spawn.rotation);
        }

        /// <summary>Players' ships can be destroyed too: one blows apart, then is projected back at its spawn.</summary>
        void MakeDestructible(Player p)
        {
            p.destruction.Setup(p.craft.transform.Find("BankPivot"));
            p.destruction.WreckGone += () =>
            {
                if (state == State.Playing)
                {
                    GoToSpawn(p);
                    p.follow.Glide();
                }
                p.destruction.Materialize();
            };
        }

        // --- Arriving and counting down ----------------------------------------------------------

        /// <summary>The wipe opens on the map, each camera waiting behind its start spot, and each ship flies in on a curve that swings past its camera and settles on the spot.</summary>
        IEnumerator Arrive()
        {
            state = State.Arriving;
            int n = players.Count;
            var eye = new Vector3[n];
            var lookAt = new Vector3[n];
            var from = new Vector3[n];
            var swing = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                var p = players[i];
                Pose spawn = p.spawn = SpawnOf(p);

                // Where the camera will sit once play starts: put the ship there and let the camera settle on it.
                Place(p, spawn);
                p.follow.enabled = true;
                p.follow.Snap();
                p.follow.enabled = false;
                eye[i] = p.cam.transform.position;
                lookAt[i] = eye[i] + p.cam.transform.forward * 100f;

                Vector3 forward = spawn.rotation * Vector3.forward, right = spawn.rotation * Vector3.right, up = Vector3.up;
                from[i] = spawn.position + forward * 700f + up * 260f + right * 240f;
                swing[i] = spawn.position - forward * 10f - right * 60f + up * 25f;
                Park(p, new Pose(from[i], Quaternion.LookRotation(swing[i] - from[i])));
            }

            StartCoroutine(wipe.Reveal());
            for (float t = 0f; t < arrivalSeconds; t += Time.deltaTime)
            {
                float x = t / arrivalSeconds;
                float f = 1f - (1f - x) * (1f - x) * (1f - x); // fast in, settling at the end
                for (int i = 0; i < n; i++)
                {
                    var p = players[i];
                    Vector3 at = Bezier(from[i], swing[i], p.spawn.position, f);
                    Vector3 ahead = Bezier(from[i], swing[i], p.spawn.position, Mathf.Min(1f, f + 0.02f)) - at;
                    var heading = ahead.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(ahead) : p.spawn.rotation;
                    Place(p, new Pose(at, Quaternion.Slerp(heading, p.spawn.rotation, Mathf.SmoothStep(0f, 1f, (x - 0.6f) / 0.4f))));
                    p.cam.transform.rotation = Quaternion.LookRotation(Vector3.Lerp(at, lookAt[i], Mathf.SmoothStep(0f, 1f, x)) - eye[i]);
                }
                yield return null;
            }
            BeginPlay();
        }

        static Vector3 Bezier(Vector3 a, Vector3 b, Vector3 c, float t) => (1f - t) * (1f - t) * a + 2f * (1f - t) * t * b + t * t * c;

        /// <summary>Count down with the ships held still on their spots, then hand them over on GO. A race counts down itself.</summary>
        void BeginPlay()
        {
            foreach (var p in players)
            {
                Park(p, p.spawn);
                if (p.input) p.input.Clear();
                p.follow.enabled = true;
                p.follow.Snap();
                p.hud.Show(true);
            }
            state = State.Playing;
            if (race) return; // the race's own 3-2-1 starts now (see Race.waitFor)
            StartCoroutine(Countdown());
        }

        void ShowBigText(string text)
        {
            foreach (var h in huds) h.ShowBigText(text);
        }

        IEnumerator Countdown()
        {
            holding = true;
            HoldBots(true);
            for (int n = countdown; n > 0; n--)
            {
                ShowBigText(n.ToString());
                yield return new WaitForSeconds(1f);
            }
            ShowBigText("GO!");
            holding = false;
            HoldBots(false);
            yield return new WaitForSeconds(0.6f);
            ShowBigText("");
        }

        void HoldBots(bool hold)
        {
            if (!race && roster) roster.Hold(hold);
        }

        // --- The mode ------------------------------------------------------------------------------

        /// <summary>Bots and any flags in Training, the bots and clock in a match, flags in capture the flag, the course and racers in a race. Flags are carried by player 1 only.</summary>
        void SetUpMode()
        {
            TearDownMode();
            foreach (var p in players) p.special.SetFighter(setup.FighterOf(p.index));
            bool flags = map.flagA && map.flagB && (setup.mode == GameMode.CaptureTheFlag || setup.mode == GameMode.Training);
            if (setup.mode == GameMode.Training && map.trainingBots && roster)
            {
                roster.Fill(map, crafts, setup.fighter, roster.trainingBots + 1, seat => seat, teamColors: false);
                roster.SpawnBots();
            }
            if (setup.mode == GameMode.Training) practice = Practice.Create(map, crafts, huds, roster, trainingRings, trainingTargets);
            if (flags) flagGame = CaptureTheFlag.Create(map, craft, hud);
            if (setup.mode == GameMode.Race)
            {
                race = Race.Create(setup, map, crafts, huds, roster);
                race.Ended += ShowResults;
                race.waitFor = () => state != State.Playing; // its 3-2-1 starts once you've arrived
            }
            else if (setup.mode != GameMode.Training)
            {
                match = Match.Create(setup, map, crafts, huds, flagGame, roster);
                match.Ended += ShowResults;
            }
        }

        void TearDownMode()
        {
            if (roster) roster.Clear();
            if (flagGame) Destroy(flagGame.gameObject);
            if (match) Destroy(match.gameObject);
            if (race) Destroy(race.gameObject);
            if (practice) Destroy(practice.gameObject);
            flagGame = null;
            practice = null;
            match = null;
            race = null;
            foreach (var h in huds) h.HideMatch();
            ShowBigText("");
        }

        /// <summary>The results go on the floating TV in front of player 1; every HUD steps aside.</summary>
        void ShowResults(string heading, ResultsPanel.Table results)
        {
            state = State.Results;
            foreach (var p in players)
            {
                p.craft.controlsEnabled = false;
                p.hud.SetMarkers(null, Color.white);
                p.hud.Show(false);
            }
            if (flagGame) flagGame.enabled = false;
            string line = setup.Title + " · " + Maps.Label(setup.map);
            if (floatingTv) floatingTv.ShowResults(heading, line, results);
            foreach (var tv in tvCopies)
            {
                tv.ShowResults(heading, line + " · P1 CHOOSES", results);
                tv.Lock();
            }
            if (players.Count > 1) Controls.MenuOnly(devices[0]); // player 1 chooses: play again or home
        }

        void HideResults()
        {
            Controls.MenuOnly(null);
            foreach (var tv in tvCopies) tv.FlyOut();
        }

        /// <summary>The same match again, straight away.</summary>
        void PlayAgain()
        {
            if (state != State.Results) return;
            if (floatingTv) floatingTv.FlyOut();
            HideResults();
            SetUpMode();
            foreach (var p in players) GoToSpawn(p);
            BeginPlay();
        }

        /// <summary>MAIN MENU (in-game menu or results): wipe, and back to the bunker.</summary>
        void GoHome()
        {
            if (state != State.Playing && state != State.Results) return;
            StartCoroutine(ReturnHome());
        }

        IEnumerator ReturnHome()
        {
            state = State.Leaving;
            HideResults();
            holding = false;
            foreach (var p in players) p.craft.controlsEnabled = false;
            ClearInputs();
            if (wipe) yield return wipe.Cover("HOME", "BACK TO THE BUNKER");
            TearDownMode();
            SceneManager.LoadScene(Maps.HomeScene);
        }

        // --- Playing -------------------------------------------------------------------------------

        void Update()
        {
            if (state != State.Playing) return; // the results screen is run by the EventSystem

            bool counting = holding || (race && race.Holding);
            bool menuUp = floatingTv && floatingTv.IsUp;
            foreach (var p in players)
            {
                bool wrecked = p.destruction && p.destruction.Wrecked;
                bool blownUp = wrecked && !p.destruction.Returning; // once the hologram starts drawing in, you fly
                if (!counting && p.body.isKinematic) Release(p); // GO!
                p.craft.controlsEnabled = !menuUp && !blownUp && !counting;
            }
            if (menuUp) return; // it reads its own input
            if (floatingTv && Controls.Pressed("Menu/Pause"))
            {
                floatingTv.FlyIn();
                return;
            }

            foreach (var p in players)
            {
                bool wrecked = p.destruction && p.destruction.Wrecked;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                // Testing only: K blows up player 1's ship.
                if (p.index == 0 && p.destruction && !wrecked && Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
                    p.destruction.DestroyForTest();
#endif
                // Training safety valve.
                if (p.input && p.input.TakeResetCraft() && !wrecked)
                {
                    if (flagGame && p.index == 0) flagGame.PlayerReset();
                    GoToSpawn(p);
                    p.follow.Snap();
                }
            }
        }
    }
}
