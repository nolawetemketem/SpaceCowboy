using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceCowboy
{
    /// <summary>The travel wipe and title card (the Wipe prefab); its Animator plays the Cover and Reveal clips. One copy lives across scene loads.</summary>
    [RequireComponent(typeof(Animator))]
    public class Wipe : MonoBehaviour
    {
        [Header("Required")]
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text titleShadow, subtitle;
        [Tooltip("Fades with the card; its dots animate while it shows.")]
        [SerializeField] CanvasGroup card;

        [Header("Optional")]
        [SerializeField] TMP_Text loading;

        static readonly int CoverId = Animator.StringToHash("Cover"), RevealId = Animator.StringToHash("Reveal");
        Animator animator;
        Canvas canvas;
        bool moving, inMap; // sweeping across; a map scene is loaded (its parked edge stays out of sight there)

        /// <summary>The one wipe, kept across scene loads.</summary>
        public static Wipe Instance { get; private set; }
        /// <summary>The screen is covered (the card is up).</summary>
        public bool Covered { get; private set; }
        /// <summary>When the card went up (unscaled time).</summary>
        public float CoveredAt { get; private set; }

        /// <summary>The wipe, made from this prefab if there isn't one yet.</summary>
        public static Wipe Ensure(Wipe prefab)
        {
            if (!Instance && prefab) Instantiate(prefab);
            return Instance;
        }

        void Awake()
        {
            if (Instance && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            animator = GetComponent<Animator>();
            canvas = GetComponentInChildren<Canvas>(true);
            SceneManager.sceneLoaded += Loaded;
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        void OnDestroy() => SceneManager.sceneLoaded -= Loaded;

        void Loaded(Scene scene, LoadSceneMode mode) => inMap = ArenaMap.In(scene);

        /// <summary>Sweep the panel across the screen and put up the title card.</summary>
        public IEnumerator Cover(string heading, string detail)
        {
            title.text = titleShadow.text = heading;
            subtitle.text = detail;
            moving = true;
            animator.SetTrigger(CoverId);
            yield return Until("Covered");
            Covered = true;
            CoveredAt = Time.unscaledTime;
        }

        /// <summary>Take the card down and sweep the panel off the screen.</summary>
        public IEnumerator Reveal()
        {
            Covered = false;
            animator.SetTrigger(RevealId);
            yield return Until("Hidden");
            moving = false;
        }

        IEnumerator Until(string state)
        {
            yield return null;
            while (!animator.GetCurrentAnimatorStateInfo(0).IsName(state) || animator.IsInTransition(0)) yield return null;
        }

        void Update()
        {
            if (canvas) canvas.enabled = !inMap || moving || Covered;
            if (!loading || card.alpha <= 0f) return;
            int dots = (int)(Time.unscaledTime * 3f) % 4;
            loading.text = "LOADING" + new string('.', dots) + new string(' ', 3 - dots);
        }
    }
}
