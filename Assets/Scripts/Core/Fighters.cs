using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>The specials.</summary>
    public enum SpecialKind { Spy, Phantom, Hopper, Sniper, Tank, Racer, Hacker }

    /// <summary>A fighter you can pick before a match.</summary>
    [System.Serializable]
    public class Fighter
    {
        public string name;
        public SpecialKind special;
        public string specialName;
        public string blurb;
    }

    /// <summary>The fighters you can pick, edited in the Inspector.</summary>
    [DefaultExecutionOrder(-100)]
    public class Fighters : MonoBehaviour
    {
        [SerializeField] Fighter[] fighters;
        static Fighters instance;

        void Awake() => instance = this;

        public static Fighter[] All => instance ? instance.fighters : System.Array.Empty<Fighter>();

        const string SaveKey = "SpaceCowboy.Fighter";

        /// <summary>The fighter you picked last (remembered between sessions).</summary>
        public static Fighter Chosen
        {
            get => All.Length == 0 ? null : All[Mathf.Clamp(PlayerPrefs.GetInt(SaveKey, 0), 0, All.Length - 1)];
            set
            {
                PlayerPrefs.SetInt(SaveKey, System.Array.IndexOf(All, value));
                PlayerPrefs.Save();
            }
        }
    }
}
