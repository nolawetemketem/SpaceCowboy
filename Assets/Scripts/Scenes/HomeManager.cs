using System.Collections;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SpaceCowboy
{
    [RequireComponent(typeof(StudioEventEmitter))]
    /// <summary>Runs the Home scene: your fighter parked in the bunker, the home menu, and the launch to a map.</summary>
    public class HomeManager : MonoBehaviour
    {
        // [field: SerializeField] private EventReference homeAmbianceSound;
        [field: SerializeField] private StudioEventEmitter engineEmitter;
        [field: SerializeField] private EventInstance  homeAmbiance;



        [Header("Required")]
        [Tooltip("Your fighter, parked on the pad.")]
        [SerializeField] Transform fighter;
        [SerializeField] Rigidbody rb;
        [SerializeField] Camera homeCamera;
        [SerializeField] Bunker bunker;
        [SerializeField] HomeMenu menu;

        [Header("Optional")]
        [Tooltip("Made once and kept across scenes (Prefabs/UI/Wipe).")]
        [SerializeField] Wipe wipePrefab;
        [Tooltip("Lights the bunker: always day, no haze.")]
        [SerializeField] TimeOfDay timeOfDay;
        [Tooltip("Where the menu's fighter pictures are taken from; empty uses the fighter.")]
        [SerializeField] Transform portraitModel;

        [Header("Tuning")]
        [Tooltip("Where TRAIN takes you (a map scene's name).")]
        [SerializeField] string trainingMap = "Simulator";

        Wipe wipe;
        bool leaving;

        void Start()
        {
            homeAmbiance = AudioManager.instance.CreateEventInstance(FMODEvents.instance.homeAmbiance);
            homeAmbiance.start();

            engineEmitter = AudioManager.instance.InitializeEventEmitter(FMODEvents.instance.fighterSound, this.gameObject);
            engineEmitter.OverrideAttenuation = true;
            engineEmitter.OverrideMaxDistance = 300;
          
            
            wipe = Wipe.Ensure(wipePrefab);
            Park(bunker.ShipPose);
            if (timeOfDay)
            {
                timeOfDay.AlwaysDay = true;
                if (timeOfDay.TryGetComponent(out Atmosphere air)) air.UseSpace();
            }
            menu.TrainingMap = trainingMap;
            menu.FighterPicture = FighterPortrait.Take(portraitModel ? portraitModel : fighter);
            menu.TrainingChosen += () => StartCoroutine(Launch(new MatchSetup { mode = GameMode.Training, map = trainingMap }));
            menu.MatchChosen += chosen => StartCoroutine(Launch(chosen));
            menu.Show(true);
            menu.Unlock();
            if (wipe && wipe.Covered) StartCoroutine(wipe.Reveal()); // back from a map
        }

        void Park(Pose pose) => fighter.SetPositionAndRotation(pose.position, pose.rotation);

        void LateUpdate()
        {
            if (leaving) return;
            var view = bunker.HomeCamera(Time.time);
            homeCamera.transform.SetPositionAndRotation(view.position, view.rotation);
        }

        /// <summary>The fighter lifts off and rockets out of the bay; the title card covers the screen while the map loads.</summary>
        IEnumerator Launch(MatchSetup chosen)
        {
            if (leaving) yield break;
            leaving = true;
            menu.Lock();
            menu.Show(false);
            chosen.fighter = Fighters.Chosen;
            MatchSetup.Current = chosen;

            rb = fighter.gameObject.GetComponent<Rigidbody>();
            engineEmitter.Play();

            Quaternion from = homeCamera.transform.rotation;
            for (float t = 0f; t < bunker.LaunchDuration; t += Time.deltaTime)
            {
                engineEmitter.SetParameter(FMODEvents.FIGHTER_PARAM_RPM, 4 * rb.linearVelocity.magnitude);
                Park(bunker.LaunchPose(t));
                var watch = Quaternion.LookRotation(fighter.position - homeCamera.transform.position);
                homeCamera.transform.rotation = Quaternion.Slerp(from, watch, 0.35f * Mathf.SmoothStep(0f, 1f, t / 1.2f));
                yield return null;
            }
            if (wipe) yield return wipe.Cover(Maps.Label(chosen.map), chosen.Title);
            
           
            SceneManager.LoadScene(chosen.map);
        }

        void OnDestroy()
        {
            engineEmitter.Stop();
            homeAmbiance.release();
        }
    }
}
