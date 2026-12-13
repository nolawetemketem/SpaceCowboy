namespace SpaceCowboy
{
    public enum GameMode { Training, Dogfight, CaptureTheFlag, Race }
    public enum TeamSize { FreeForAll, OneVsOne, ThreeVsThree }

    /// <summary>Everything chosen on the menu before a match starts.</summary>
    public class MatchSetup
    {
        public GameMode mode = GameMode.Training;
        public TeamSize size = TeamSize.OneVsOne;
        /// <summary>Every match is the same length (no choosing on the menu).</summary>
        public const int Minutes = 5;
        public string map;
        public Fighter fighter = Fighters.Chosen;
        /// <summary>Each local player's fighter, picked in the lobby (null: one player, flying fighter).</summary>
        public System.Collections.Generic.List<Fighter> fighters;
        /// <summary>Each local player's devices, for split screen (null or one entry: one player on every device).</summary>
        public System.Collections.Generic.List<UnityEngine.InputSystem.InputDevice[]> devices;
        /// <summary>The most players split screen can show.</summary>
        public const int MaxPlayers = 4;

        public Fighter FighterOf(int player) => fighters != null && player < fighters.Count ? fighters[player] : fighter;

        /// <summary>The match the home menu chose, for the map scene to set up (null: Training, as when Play is pressed in a map scene).</summary>
        public static MatchSetup Current;

        public bool Teams => size != TeamSize.FreeForAll;
        /// <summary>How many pilots: 2 in a 1v1, 6 otherwise (a race is always 6: the local players, then bots).</summary>
        public int Seats => size == TeamSize.OneVsOne && mode != GameMode.Race ? 2 : 6;

        /// <summary>Like "DOGFIGHT · 3V3".</summary>
        public string Title
        {
            get
            {
                string mode = this.mode switch { GameMode.Dogfight => "DOGFIGHT", GameMode.CaptureTheFlag => "CAPTURE THE FLAG", GameMode.Race => "RACE", _ => "TRAINING" };
                if (this.mode is GameMode.Training or GameMode.Race) return mode;
                string size = this.size switch { TeamSize.FreeForAll => "FREE FOR ALL", TeamSize.OneVsOne => "1V1", _ => "3V3" };
                return $"{mode} · {size}";
            }
        }
    }
}
