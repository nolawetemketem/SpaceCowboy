using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>The on-screen overlay during play (the HUD prefab): the scripts fill in its parts.</summary>
    [DefaultExecutionOrder(100)] // after the camera has moved, so the aim cursor sits exactly on its spot
    public class Hud : MonoBehaviour
    {
        [Header("Required")]
        [Tooltip("Everything shown during play; hidden at home.")]
        [SerializeField] GameObject overlay;

        [Header("Optional")]
        [SerializeField] Image aimCursor;
        [SerializeField] Image hitMarker;
        [Tooltip("Fills around the cursor with each kill in a row.")]
        [SerializeField] Image streakRing;
        [Tooltip("Fills around the cursor as the guns heat up; flashes red while they're overheated.")]
        [SerializeField] Image heatRing;
        [Tooltip("Edges that flash when you're hit.")]
        [SerializeField] RawImage hurtGlow;
        [SerializeField] TMP_Text score, timer;
        [SerializeField] TMP_Text bigText, bigShadow;
        [Tooltip("Where to go next (capture the flag).")]
        [SerializeField] Image objectiveMarker;
        [Tooltip("Copied once per spot for the Spy's markers.")]
        [SerializeField] Image markerTemplate;

        [Header("Tuning")]
        [SerializeField] Color aimColor = Palette.LEDGreen;
        [SerializeField] Color aimOnTarget = Palette.Blush;


        void Awake() => Show(false);

        public void Show(bool visible) => overlay.SetActive(visible);

        /// <summary>Lay the overlay into one player's part of the screen (split screen), scaled down to suit it.</summary>
        public void FitTo(Rect viewport)
        {
            var area = (RectTransform)overlay.transform;
            area.anchorMin = viewport.min;
            area.anchorMax = viewport.max;
            area.offsetMin = area.offsetMax = Vector2.zero;
            if (TryGetComponent(out CanvasScaler scaler)) scaler.referenceResolution /= Mathf.Sqrt(viewport.width * viewport.height);
        }

        // --- Aim ----------------------------------------------------------------------------------

        ShipWeapon aimWeapon;
        Camera aimCamera;
        float hitMarkerLeft;

        /// <summary>Show a cursor on screen where this weapon's shots will go.</summary>
        public void ShowAim(ShipWeapon weapon, Camera camera)
        {
            aimWeapon = weapon;
            aimCamera = camera;
            weapon.LandedHit += _ => ShowHit(Color.white, 0.1f);
            weapon.Destroyed += _ => ShowHit(Palette.Blush, 0.3f);
        }

        void ShowHit(Color color, float seconds)
        {
            if (!hitMarker) return;
            hitMarker.color = color;
            hitMarker.enabled = true;
            hitMarkerLeft = seconds;
        }

        /// <summary>The cursor sits where shots will land; it's red when they'll hit something.</summary>
        void UpdateAim()
        {
            if (!aimCursor || !aimWeapon) return;
            Vector3 screen = aimCamera.WorldToScreenPoint(aimWeapon.Aim(out var target));
            aimCursor.enabled = screen.z > 0f && !FloatingTv.Covers(screen); // mid-flip it can swing behind the camera; hidden behind the menu
            aimCursor.rectTransform.position = new Vector3(screen.x, screen.y, 0f);
            aimCursor.color = target ? aimOnTarget : aimColor;

            if (hitMarker && hitMarkerLeft > 0f)
            {
                hitMarkerLeft -= Time.deltaTime;
                if (hitMarkerLeft <= 0f) hitMarker.enabled = false;
            }
        }

        // --- Getting hit ----------------------------------------------------------------------------

        Damageable yourHealth;
        float hurtFlash;
        Color flashColor = Palette.Blush;

        /// <summary>Show your ship's damage without numbers: the edges flash red with each hit, and stay faintly red while health is low.</summary>
        public void TrackHealth(Damageable health)
        {
            yourHealth = health;
            health.Damaged += (amount, _) =>
            {
                flashColor = Palette.Blush;
                hurtFlash = Mathf.Min(1f, hurtFlash + 0.35f + amount / Mathf.Max(health.maxHealth, 1f));
            };
        }

        /// <summary>The screen's edges flash this color for a moment (a race power-up).</summary>
        public void FlashEdges(Color color)
        {
            flashColor = color;
            hurtFlash = 0.9f;
        }

        void UpdateHurtGlow()
        {
            if (!hurtGlow || !yourHealth) return;
            hurtFlash = Mathf.Max(0f, hurtFlash - Time.deltaTime * 2.5f);
            float low = yourHealth.IsDead ? 0f : Mathf.Clamp01(1f - yourHealth.Health / yourHealth.maxHealth);
            float flash = hurtFlash * 0.8f, lowGlow = low * low * 0.55f;
            float alpha = Mathf.Max(flash, lowGlow);
            var c = flash >= lowGlow ? flashColor : Palette.Blush;
            c.a = alpha;
            hurtGlow.color = c;
            hurtGlow.enabled = alpha > 0.01f;
        }

        // --- The heat ring -----------------------------------------------------------------------

        /// <summary>The guns' heat around the cursor: cool teal to hot red, flashing when overheated.</summary>
        void UpdateHeatRing()
        {
            if (!heatRing) return;
            float heat = aimWeapon ? aimWeapon.Heat : 0f;
            heatRing.enabled = aimCursor && aimCursor.enabled && heat > 0.001f;
            if (!heatRing.enabled) return;
            heatRing.fillAmount = heat;
            Color color = Color.Lerp(Palette.TealGlow, Palette.Blush, heat * heat);
            if (aimWeapon.Overheated) color.a = 0.35f + 0.65f * (0.5f + 0.5f * Mathf.Sin(Time.time * 20f));
            heatRing.color = color;
        }

        // --- The streak ring ---------------------------------------------------------------------

        float ringFill, ringNudge = -1f;
        Color ringColor;
        bool ringPulse;

        /// <summary>How full the ring is (0 to 1), its color, and whether it pulses (special ready).</summary>
        public void SetStreakRing(float fill, Color color, bool pulse)
        {
            ringFill = fill;
            ringColor = color;
            ringPulse = pulse;
        }

        /// <summary>A quick shake and red flash of the ring: the special isn't ready yet.</summary>
        public void NudgeStreakRing() => ringNudge = 0f;

        void UpdateStreakRing()
        {
            if (!streakRing) return;
            bool nudging = ringNudge >= 0f;
            streakRing.enabled = ringFill > 0.001f || nudging;
            if (!streakRing.enabled) return;
            Color color = ringColor;
            if (ringPulse) color.a *= 0.55f + 0.45f * Mathf.Sin(Time.time * 8f) * 0.5f + 0.225f;
            float scale = ringPulse ? 1f + 0.06f * Mathf.Sin(Time.time * 8f) : 1f;
            Vector2 shift = Vector2.zero;
            if (nudging)
            {
                ringNudge += Time.deltaTime;
                float t = ringNudge / 0.35f;
                shift.x = t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI * 4f) * 5f;
                color = Color.Lerp(Palette.Blush, color, t);
                if (ringFill < 0.001f) color.a *= 1f - t; // an empty ring shows itself just for the shake
                if (t >= 1f) ringNudge = -1f;
            }
            streakRing.fillAmount = nudging && ringFill < 0.001f ? 1f : ringFill;
            streakRing.color = color;
            streakRing.rectTransform.anchoredPosition = shift;
            streakRing.rectTransform.localScale = Vector3.one * scale;
        }

        // --- Score, clock and big text --------------------------------------------------------------

        static readonly string AmberHex = ColorUtility.ToHtmlStringRGB(Palette.Amber);
        static readonly string AmberDimHex = ColorUtility.ToHtmlStringRGB(Palette.AmberDim);
        float scorePunch;
        bool timerBlinks;

        /// <summary>The score at the top: yours, then theirs (the other team, or the best rival in free for all).</summary>
        public void ShowScore(int yours, int theirs) =>
            SetScoreText($"<color=#{AmberHex}>{yours}</color>  <color=#{AmberDimHex}>{theirs}</color>");

        /// <summary>A race: your place out of how many, and the lap under it.</summary>
        public void ShowRace(int place, int racers, int lap, int laps)
        {
            SetScoreText($"<color=#{AmberHex}>{place}</color><color=#{AmberDimHex}>/{racers}</color>");
            SetTimer($"LAP {lap}/{laps}", Palette.AmberDim);
        }

        public void ShowCountdown(int seconds)
        {
            SetScoreText($"<color=#{AmberHex}>{seconds}</color>");
            SetTimer("", Palette.Amber);
        }

        /// <summary>Big words in the middle of the screen (the 3-2-1 before play, GO!).</summary>
        public void ShowBigText(string text)
        {
            if (bigText) bigText.text = text;
            if (bigShadow) bigShadow.text = text;
        }

        void SetScoreText(string text)
        {
            if (!score) return;
            score.gameObject.SetActive(true);
            if (score.text != text && !string.IsNullOrEmpty(score.text)) scorePunch = 0.4f;
            score.text = text;
        }

        /// <summary>The match clock, under the score.</summary>
        public void SetTimer(string text, Color color, bool blink = false)
        {
            if (!timer) return;
            timer.text = text;
            timer.color = color;
            timerBlinks = blink;
        }

        void UpdateScoreAndClock()
        {
            if (score)
            {
                scorePunch = Mathf.Max(0f, scorePunch - Time.deltaTime);
                score.rectTransform.localScale = Vector3.one * (1f + scorePunch * 0.6f);
            }
            if (timer) timer.enabled = !timerBlinks || Time.time % 0.8f < 0.5f;
        }

        // --- Markers -------------------------------------------------------------------------------

        Vector3? objectiveSpot;
        readonly List<Image> markers = new();

        /// <summary>Where to go next (capture the flag): a hollow diamond over that spot.</summary>
        public void SetObjective(Vector3? spot) => objectiveSpot = spot;

        /// <summary>Diamonds on screen over these spots, seen through anything (the Spy's special).</summary>
        public void SetMarkers(List<Vector3> spots, Color color)
        {
            int count = spots == null || !aimCamera || !markerTemplate ? 0 : spots.Count;
            while (markers.Count < count) markers.Add(Instantiate(markerTemplate, markerTemplate.transform.parent));
            for (int i = 0; i < markers.Count; i++)
            {
                bool on = i < count;
                markers[i].enabled = on;
                if (!on) continue;
                PlaceOver(markers[i], spots[i]);
                markers[i].color = color;
            }
        }

        void UpdateObjective()
        {
            if (!objectiveMarker) return;
            objectiveMarker.enabled = objectiveSpot.HasValue && aimCamera;
            if (objectiveMarker.enabled) PlaceOver(objectiveMarker, objectiveSpot.Value);
        }

        /// <summary>Put a marker over a spot in the world; a spot behind you is pinned to the screen's edge.</summary>
        void PlaceOver(Image marker, Vector3 spot)
        {
            Rect view = aimCamera.pixelRect;
            Vector3 screen = aimCamera.WorldToScreenPoint(spot);
            if (screen.z < 0f) screen = new Vector3(view.xMin + view.xMax - screen.x, screen.y < view.center.y ? view.yMin : view.yMax, 0f);
            screen.x = Mathf.Clamp(screen.x, view.xMin + 20f, view.xMax - 20f);
            screen.y = Mathf.Clamp(screen.y, view.yMin + 20f, view.yMax - 20f);
            marker.rectTransform.position = new Vector3(screen.x, screen.y, 0f);
        }

        // --- Matches ---------------------------------------------------------------------------

        /// <summary>Clear everything a match put on screen.</summary>
        public void HideMatch()
        {
            if (score) score.gameObject.SetActive(false);
            if (timer) timer.text = "";
            objectiveSpot = null;
            SetStreakRing(0f, Color.white, false);
            SetMarkers(null, Color.white);
        }

        void LateUpdate()
        {
            UpdateScoreAndClock();
            UpdateObjective();
            UpdateStreakRing();
            UpdateHurtGlow();
            UpdateAim();
            UpdateHeatRing();
        }
    }
}
