using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>The home menu in the bunker (the Home Menu prefab): training, the local modes and their lobby (anyone on another device can join for split screen), and CUSTOM's fighters.</summary>
    public class HomeMenu : MenuScreen
    {
        [Header("Pages")]
        [SerializeField] MenuPage custom;
        [SerializeField] MenuPage sizes, lobby, fighters;

        [Header("Rows")]
        [Tooltip("CUSTOM's FIGHTER row: shows the chosen fighter and its special.")]
        [SerializeField] MenuRow fighterRow;
        [Tooltip("The sizes page's buttons; each mode hides the ones it can't use.")]
        [SerializeField] Button freeForAll, oneVsOne, threeVsThree;
        [Tooltip("Copied once per map up for the vote.")]
        [SerializeField] MenuRow mapTemplate;
        [Tooltip("Shown when no map fits the mode.")]
        [SerializeField] GameObject noMaps;
        [Tooltip("Copied once per fighter.")]
        [SerializeField] MenuRow cardTemplate;

        [Header("Tuning")]
        [SerializeField] Color voteColor = Palette.TealGlow;
        [SerializeField] Color yourVoteColor = Palette.Yellow;
        [SerializeField] Color selectedVoteColor = Palette.Crt;

        /// <summary>TRAIN was chosen.</summary>
        public event Action TrainingChosen;
        /// <summary>A match was set up (mode, size, the voted map, fighter) and is ready to start.</summary>
        public event Action<MatchSetup> MatchChosen;
        /// <summary>A fighter was picked in CUSTOM.</summary>
        public event Action<Fighter> FighterChosen;

        /// <summary>The training map (the simulator), left out of the votes.</summary>
        [NonSerialized] public string TrainingMap;

        /// <summary>The picture on each fighter's card (see FighterPortrait).</summary>
        public Texture FighterPicture
        {
            set
            {
                picture = value;
                foreach (var card in cards) card.Picture = value;
            }
        }

        Texture picture;
        MatchSetup pending;
        Lobby vote;
        readonly List<MenuRow> mapRows = new(), cards = new();
        /// <summary>A device other than player 1's in the lobby: its own Menu controls, and its place once it joins.</summary>
        class Guest
        {
            public InputDevice[] devices;
            public InputActionMap pad;
            public int row;
        }

        readonly List<Guest> guests = new(), joined = new();
        InputDevice[] host = new InputDevice[0]; // player 1: whoever ran the menu into the lobby
        InputDevice lastUsed;
        IDisposable listening;

        void OnEnable() => listening = InputSystem.onAnyButtonPress.Call(control => lastUsed = control.device);

        void OnDisable()
        {
            listening?.Dispose();
            EndVote();
        }

        protected override void Awake()
        {
            mapTemplate.gameObject.SetActive(false);
            cardTemplate.gameObject.SetActive(false);
            base.Awake();
        }

        /// <summary>One card per fighter, made the first time the grid shows.</summary>
        void MakeCards()
        {
            if (cards.Count > 0) return;
            foreach (var fighter in Fighters.All)
            {
                var f = fighter;
                var card = Instantiate(cardTemplate, cardTemplate.transform.parent);
                card.name = f.name;
                card.Label = f.name;
                card.hint = Hint(f);
                card.Picture = picture;
                card.gameObject.SetActive(true);
                card.Button.onClick.AddListener(() => Choose(f));
                cards.Add(card);
            }
        }

        static string Hint(Fighter f) => f.specialName + " · " + f.blurb;

        /// <summary>Show or hide it (it's only up in the bunker).</summary>
        public void Show(bool visible) => gameObject.SetActive(visible);

        public override void Unlock()
        {
            EndVote();
            base.Unlock();
        }

        protected override void Showing(MenuPage page)
        {
            if (page != lobby) EndVote();
            if (page == custom && Fighters.Chosen != null)
            {
                fighterRow.Value.text = Fighters.Chosen.name;
                fighterRow.hint = Hint(Fighters.Chosen);
            }
        }

        // --- For the buttons' On Click -------------------------------------------------------------

        public void Train() => TrainingChosen?.Invoke();

        /// <summary>A GameMode: 1 dogfight, 2 capture the flag, 3 race.</summary>
        public void ChooseMode(int mode)
        {
            pending = new MatchSetup { mode = (GameMode)mode };
            if (pending.mode == GameMode.Race) ChooseSize((int)TeamSize.FreeForAll); // one race: the local players and bots
            else ShowSizes();
        }

        /// <summary>A TeamSize: 0 free for all, 1 1v1, 2 3v3.</summary>
        public void ChooseSize(int size)
        {
            pending.size = (TeamSize)size;
            pending.fighter = Fighters.Chosen;
            StartVote();
            ShowLobby();
        }

        public void LeaveLobby()
        {
            EndVote();
            if (pending.mode == GameMode.Race) GoTo(sizes.parent ? sizes.parent : firstPage);
            else ShowSizes();
        }

        /// <summary>Player 1 (the device that ran the menu here) runs the menu alone; every other device (keyboard and mouse, each gamepad) gets its own controls to join with.</summary>
        void StartVote()
        {
            EndVote();
            var devices = Controls.PlayerDevices();
            host = devices.FirstOrDefault(d => d.Contains(lastUsed)) ?? devices.FirstOrDefault() ?? new InputDevice[0];
            pending.fighters = new List<Fighter> { Fighters.Chosen ?? Fighters.All.FirstOrDefault() };
            vote = new Lobby(pending, TrainingMap, 1);
            if (devices.Count < 2) return;
            Controls.MenuOnly(host);
            foreach (var d in devices.Where(d => d != host)) guests.Add(new Guest { devices = d, pad = Controls.MapFor("Menu", d) });
        }

        void EndVote()
        {
            vote = null;
            joined.Clear();
            if (guests.Count == 0) return;
            foreach (var g in guests) if (g.pad != null) Destroy(g.pad.asset);
            guests.Clear();
            Controls.MenuOnly(null);
        }

        int Room => Mathf.Min(MatchSetup.MaxPlayers, pending.Seats);

        public void ShowFighters()
        {
            MakeCards();
            int chosen = Array.IndexOf(Fighters.All, Fighters.Chosen);
            GoTo(fighters, chosen >= 0 && chosen < cards.Count ? cards[chosen].Button : null);
        }

        void Choose(Fighter f)
        {
            Fighters.Chosen = f;
            FighterChosen?.Invoke(f);
            GoTo(custom);
        }

        /// <summary>Free for all and 1v1 in a dogfight; 1v1 and 3v3 in capture the flag (a race has no sizes).</summary>
        void ShowSizes()
        {
            freeForAll.gameObject.SetActive(pending.mode != GameMode.CaptureTheFlag);
            sizes.Hint = ModeName(pending.mode) + " · ESC / B BACK";
            GoTo(sizes);
        }

        static string ModeName(GameMode mode) =>
            mode switch { GameMode.Dogfight => "DOGFIGHT", GameMode.CaptureTheFlag => "CAPTURE THE FLAG", _ => "RACE" };

        // --- The lobby ------------------------------------------------------------------------------

        /// <summary>The maps up for the vote (choosing one is your vote) and LEAVE.</summary>
        void ShowLobby()
        {
            foreach (var row in mapRows)
            {
                row.gameObject.SetActive(false);
                Destroy(row.gameObject);
            }
            mapRows.Clear();
            for (int i = 0; i < vote.maps.Count; i++)
            {
                int m = i;
                var row = Instantiate(mapTemplate, mapTemplate.transform.parent);
                row.transform.SetSiblingIndex(mapTemplate.transform.GetSiblingIndex() + 1 + i);
                row.name = Maps.Label(vote.maps[i]);
                row.Label = row.name;
                row.gameObject.SetActive(true);
                row.Button.onClick.AddListener(() => vote?.Vote(0, m));
                mapRows.Add(row);
            }
            noMaps.SetActive(vote.maps.Count == 0);
            GoTo(lobby);
            RefreshLobby();
        }

        protected override void Update()
        {
            base.Update();
            if (vote == null || !Active) return;
            ReadPlayers();
            if (vote.Tick(Time.unscaledDeltaTime))
            {
                pending.map = vote.Winner();
                pending.fighter = Fighters.Chosen;
                pending.devices = joined.Count == 0 ? null : joined.Select(g => g.devices).Prepend(host).ToList();
                EndVote();
                MatchChosen?.Invoke(pending);
                return;
            }
            RefreshLobby();
        }

        /// <summary>Left and right change a player's fighter (player 1's is saved, as in CUSTOM). Another device joins with Submit while there's room and leaves with Back; once in, it moves with up and down and votes with Submit.</summary>
        void ReadPlayers()
        {
            int turn = (Controls.Pressed("Menu/Right") ? 1 : 0) - (Controls.Pressed("Menu/Left") ? 1 : 0);
            if (turn != 0) Fighters.Chosen = pending.fighters[0] = NextFighter(pending.fighters[0], turn);
            int rows = vote.maps.Count;
            foreach (var g in guests)
            {
                var pad = g.pad;
                int p = joined.IndexOf(g) + 1;
                if (p == 0)
                {
                    if (!pad["Submit"].WasPressedThisFrame() || vote.Players >= Room) continue;
                    joined.Add(g);
                    vote.Join();
                    pending.fighters.Add(NextFighter(pending.fighters[^1], 1));
                    g.row = 0;
                    continue;
                }
                if (pad["Back"].WasPressedThisFrame())
                {
                    joined.Remove(g);
                    vote.Leave(p);
                    pending.fighters.RemoveAt(p);
                    continue;
                }
                turn = (pad["Right"].WasPressedThisFrame() ? 1 : 0) - (pad["Left"].WasPressedThisFrame() ? 1 : 0);
                if (turn != 0) pending.fighters[p] = NextFighter(pending.fighters[p], turn);
                if (rows == 0) continue;
                int move = (pad["Down"].WasPressedThisFrame() ? 1 : 0) - (pad["Up"].WasPressedThisFrame() ? 1 : 0);
                g.row = (g.row + move + rows) % rows;
                if (pad["Submit"].WasPressedThisFrame()) vote.Vote(p, g.row);
            }
        }

        static Fighter NextFighter(Fighter from, int step)
        {
            var all = Fighters.All;
            if (all.Length == 0) return from;
            return all[(Array.IndexOf(all, from) + step + all.Length * 2) % all.Length];
        }

        /// <summary>Names the button for the devices still out: A on a controller, ENTER on the keyboard.</summary>
        string JoinPrompt()
        {
            var waiting = guests.Except(joined).SelectMany(g => g.devices).ToList();
            bool pad = waiting.Any(d => d is Gamepad), keys = waiting.Any(d => d is Keyboard);
            if (!pad && !keys) return "";
            return " · " + (pad && keys ? "A / ENTER" : pad ? "PRESS A ON A CONTROLLER" : "PRESS ENTER ON THE KEYBOARD") + " TO JOIN (SPLIT SCREEN)";
        }

        /// <summary>Each map's votes (yours in yellow; with several players, who voted, and "P2?" where a player is looking), and the fighters, how to join and the countdown in the hint line.</summary>
        void RefreshLobby()
        {
            bool alone = vote.Players == 1;
            for (int i = 0; i < mapRows.Count; i++)
            {
                var count = mapRows[i].Value;
                if (!count) continue;
                string looking = string.Join(" ", joined.Select((g, j) => (g, p: j + 1)).Where(x => x.g.row == i && vote.VoteOf(x.p) < 0).Select(x => $"P{x.p + 1}?"));
                count.text = alone ? vote.VotesFor(i).ToString() : (vote.VotersFor(i) + " " + looking).Trim();
                count.color = Selected == mapRows[i].gameObject ? selectedVoteColor : i == vote.VoteOf(0) ? yourVoteColor : voteColor;
            }
            string fighters = alone ? pending.fighters[0]?.name : string.Join(" · ", pending.fighters.Select((f, p) => $"P{p + 1} {f?.name}"));
            string join = vote.Players < Room ? JoinPrompt() : "";
            lobby.Hint = $"{pending.Title} · < {fighters} >{join} · {Mathf.CeilToInt(vote.SecondsLeft)}";
        }
    }
}
