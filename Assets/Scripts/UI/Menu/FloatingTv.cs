using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SpaceCowboy
{
    /// <summary>The in-game menu and the end-of-match results on Ed's floating TV (the Floating TV prefab). It's held in front of the camera; its Animator flies the drone in and out and sets the thrust.</summary>
    [RequireComponent(typeof(Animator))]
    [DefaultExecutionOrder(100)] // after the camera has moved, so the TV holds still in front of it
    public class FloatingTv : MenuScreen
    {
        static readonly int EnterId = Animator.StringToHash("Enter"), LeaveId = Animator.StringToHash("Leave");
        static readonly int IntensityId = Shader.PropertyToID("_Intensity");

        [Header("Floating")]
        [SerializeField] Camera holdCamera;
        [Tooltip("The world-space canvas on the screen; its event camera is the hold camera.")]
        [SerializeField] Canvas menuCanvas;
        [Tooltip("The results page; the title above shows the winner.")]
        [SerializeField] ResultsPanel results;
        [Tooltip("The title and its shadow.")]
        [SerializeField] TMP_Text[] titles;
        [SerializeField] Transform[] flames;
        [SerializeField] ParticleSystem[] embers;

        [Header("Tuning")]
        [Tooltip("The screen's visible area, in meters.")]
        [SerializeField] Vector2 screenSize = new(0.74f, 0.48f);
        [Tooltip("How much of the view the screen fills.")]
        [SerializeField, Range(0.1f, 1f)] float screenFill = 0.6f;
        [Tooltip("Lifted a little so the thrusters underneath stay in view.")]
        [SerializeField] float lift = 0.035f;
        [SerializeField] float nozzleRadius = 0.048f, idleFlame = 0.07f;
        [Tooltip("Animated by the clips: 1 hovering, more while taking off.")]
        [SerializeField] float thrust = 1f;

        /// <summary>RESUME (or back) was chosen; the TV is flying away.</summary>
        public event Action Resumed;
        /// <summary>MAIN MENU was chosen; the TV is flying away.</summary>
        public event Action MainMenuChosen;

        static readonly List<FloatingTv> shown = new();

        Animator animator;
        MaterialPropertyBlock flameLook;
        bool leaving;
        string menuTitle;
        float cursorGap;

        public ResultsPanel Results => results;

        /// <summary>Up and taking input (not hidden or flying away).</summary>
        public bool IsUp => gameObject.activeSelf && !leaving;

        protected override void Awake()
        {
            animator = GetComponent<Animator>();
            flameLook = new MaterialPropertyBlock();
            if (menuCanvas) menuCanvas.worldCamera = holdCamera;
            if (titles.Length > 0)
            {
                menuTitle = titles[0].text;
                if (Cursor) cursorGap = Cursor.rectTransform.anchoredPosition.x - TitleEnd(menuTitle);
            }
            base.Awake();
            gameObject.SetActive(false);
        }

        /// <summary>Whether a TV's screen is in front of this screen point (the aim cursor hides behind it).</summary>
        public static bool Covers(Vector2 screenPoint)
        {
            foreach (var tv in shown)
                if (tv.menuCanvas && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)tv.menuCanvas.transform, screenPoint, tv.holdCamera)) return true;
            return false;
        }

        void OnEnable() => shown.Add(this);
        void OnDisable() => shown.Remove(this);

        /// <summary>Hold it in front of another camera (a split-screen player's copy).</summary>
        public void HoldBy(Camera cam)
        {
            holdCamera = cam;
            if (menuCanvas) menuCanvas.worldCamera = cam;
        }

        /// <summary>It rises into view from below, thrusters pushing, and settles.</summary>
        public void FlyIn()
        {
            if (IsUp) return;
            gameObject.SetActive(true);
            leaving = false;
            animator.ResetTrigger(LeaveId);
            animator.SetTrigger(EnterId);
            Unlock();
            Place();
        }

        /// <summary>It dips, spools up its thrusters and launches up out of view.</summary>
        public void FlyOut()
        {
            if (!IsUp) return;
            CloseControls();
            Lock();
            leaving = true;
            animator.SetTrigger(LeaveId);
        }

        /// <summary>The match is over: it flies in (or stays up) with the winner and everyone's results.</summary>
        public void ShowResults(string heading, string match, ResultsPanel.Table table)
        {
            FlyIn();
            CloseControls();
            SetTitle(heading);
            results.Fill(match, table);
            GoTo(results.GetComponent<MenuPage>());
        }

        public override void Unlock()
        {
            SetTitle(menuTitle);
            base.Unlock();
        }

        /// <summary>The title (and its shadow), with the cursor blinking just after it.</summary>
        void SetTitle(string text)
        {
            if (titles.Length == 0) return;
            foreach (var title in titles) title.text = text;
            if (!Cursor) return;
            var spot = Cursor.rectTransform.anchoredPosition;
            Cursor.rectTransform.anchoredPosition = new Vector2(TitleEnd(text) + cursorGap, spot.y);
        }

        float TitleEnd(string text) => titles[0].rectTransform.anchoredPosition.x + titles[0].GetPreferredValues(text).x;

        // --- For the buttons' On Click -------------------------------------------------------------

        public void Resume()
        {
            FlyOut();
            Resumed?.Invoke();
        }

        public void MainMenu()
        {
            FlyOut();
            MainMenuChosen?.Invoke();
        }

        void LateUpdate()
        {
            if (leaving && animator.GetCurrentAnimatorStateInfo(0).IsName("Hidden") && !animator.IsInTransition(0))
            {
                leaving = false;
                gameObject.SetActive(false);
                return;
            }
            Place();
            SetThrust();
        }

        /// <summary>Hold the TV in front of the camera, sized to fill screenFill of the view.</summary>
        void Place()
        {
            if (!holdCamera) return;
            float tan = Mathf.Tan(holdCamera.fieldOfView * Mathf.Deg2Rad / 2f);
            float distance = Mathf.Max(screenSize.y / screenFill / (2f * tan), screenSize.x / screenFill / (2f * tan * holdCamera.aspect));
            transform.SetPositionAndRotation(holdCamera.transform.TransformPoint(new Vector3(0f, lift, distance)), holdCamera.transform.rotation);
        }

        void SetThrust()
        {
            float t = Time.unscaledTime;
            float wobble = 1f + Mathf.Sin(t * 31f) * 0.06f + Mathf.Sin(t * 17f) * 0.05f;
            flameLook.SetFloat(IntensityId, 1.2f + 0.35f * thrust);
            foreach (var flame in flames)
            {
                flame.localScale = new Vector3(nozzleRadius, idleFlame * thrust * wobble, nozzleRadius);
                if (flame.TryGetComponent(out Renderer look)) look.SetPropertyBlock(flameLook);
            }
            foreach (var ember in embers)
            {
                var emission = ember.emission;
                emission.rateOverTime = Mathf.Max(0f, thrust - 1.5f) * 30f; // none while hovering
            }
        }
    }
}
