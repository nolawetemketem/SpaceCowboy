using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>
    /// The travel wipe and title card, over everything on screen.
    ///   Cover:   a slanted CRT-black panel with an amber leading edge sweeps across the screen, right to left,
    ///            and lands on a title card: the planet's name (in the title's style), what you're there for,
    ///            and a pulsing LOADING while the planet loads.
    ///   Reveal:  the card fades and the panel sweeps on off the left, uncovering whatever is behind it now.
    /// Run Cover and Reveal as coroutines (yield return wipe.Cover(...)).
    /// </summary>
    public class Wipe : MonoBehaviour
    {
        const float SweepSeconds = 0.45f, CardFadeSeconds = 0.2f, Slant = 14f;
        static readonly Vector2 Reference = new(1920f, 1080f);

        RectTransform panel;
        CanvasGroup card;
        TextMeshProUGUI title, titleShadow, subtitle, loading;

        /// <summary>The screen is covered (the card is up).</summary>
        public bool Covered { get; private set; }

        public static Wipe Create()
        {
            var go = new GameObject("Wipe");
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // over the HUD and the menu
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = Reference;
            scaler.matchWidthOrHeight = 1f;
            var wipe = go.AddComponent<Wipe>();
            wipe.Build((RectTransform)go.transform);
            return wipe;
        }

        void Build(RectTransform screen)
        {
            // The sweeping panel: much bigger than the screen and tilted, so its edge comes across at a slant.
            panel = UI.Rect("Panel", screen, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            panel.sizeDelta = new Vector2(Reference.x * 1.6f, Reference.y * 2.2f);
            panel.localRotation = Quaternion.Euler(0f, 0f, Slant);
            panel.gameObject.AddComponent<Image>().color = Palette.Crt;
            // The amber leading edge, and a thin yellow line just behind it.
            Edge("Amber Edge", Palette.Amber, 0f, 46f);
            Edge("Yellow Line", Palette.Yellow, 62f, 8f);
            panel.gameObject.SetActive(false);

            // The title card, on top of the panel once it's covering the screen.
            var cardRect = UI.Rect("Card", screen, Vector2.zero, Vector2.one);
            card = cardRect.gameObject.AddComponent<CanvasGroup>();
            card.alpha = 0f;
            card.blocksRaycasts = false;
            titleShadow = Line(cardRect, "Title Shadow", 150f, Palette.Red, new Vector2(6f, -6f));
            title = Line(cardRect, "Title", 150f, Palette.Yellow, Vector2.zero);
            title.fontSharedMaterial = Fonts.Glow(Fonts.Condensed, new Color(0.97f, 0.84f, 0.11f, 0.35f), 0.6f);
            subtitle = UI.Text("Subtitle", cardRect, "", 34f, Palette.Amber);
            subtitle.font = Fonts.Mono;
            subtitle.alignment = TextAlignmentOptions.Center;
            Place(subtitle.rectTransform, -150f, 60f);
            loading = UI.Text("Loading", cardRect, "LOADING", 28f, Palette.AmberDim);
            loading.font = Fonts.Mono;
            loading.alignment = TextAlignmentOptions.Center;
            Place(loading.rectTransform, -400f, 40f);
            StartMenu.AddScreenEffects(cardRect); // the same scanlines as the menu
        }

        void Edge(string name, Color color, float inset, float width)
        {
            var edge = UI.Rect(name, panel, new Vector2(0f, 0f), new Vector2(0f, 1f));
            edge.pivot = new Vector2(0f, 0.5f);
            edge.sizeDelta = new Vector2(width, 0f);
            edge.anchoredPosition = new Vector2(inset, 0f);
            edge.gameObject.AddComponent<Image>().color = color;
        }

        static TextMeshProUGUI Line(RectTransform parent, string name, float size, Color color, Vector2 nudge)
        {
            var text = UI.Text(name, parent, "", size, color);
            text.font = Fonts.Condensed;
            text.alignment = TextAlignmentOptions.Center;
            Place(text.rectTransform, 60f + nudge.y, 190f, nudge.x);
            return text;
        }

        static void Place(RectTransform rect, float y, float height, float x = 0f)
        {
            rect.anchorMin = new Vector2(0f, 0.5f);
            rect.anchorMax = new Vector2(1f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(0f, height);
            rect.anchoredPosition = new Vector2(x, y);
        }

        /// <summary>Sweep the panel across the screen and put up the title card.</summary>
        public IEnumerator Cover(string heading, string detail)
        {
            title.text = titleShadow.text = heading;
            subtitle.text = detail;
            panel.gameObject.SetActive(true);
            yield return Sweep(Reference.x * 1.45f, 0f);
            Covered = true;
            yield return Fade(1f);
        }

        /// <summary>Take the card down and sweep the panel on off the screen.</summary>
        public IEnumerator Reveal()
        {
            yield return Fade(0f);
            Covered = false;
            yield return Sweep(0f, -Reference.x * 1.45f);
            panel.gameObject.SetActive(false);
        }

        IEnumerator Sweep(float fromX, float toX)
        {
            for (float t = 0f; t < SweepSeconds; t += Time.unscaledDeltaTime)
            {
                float f = t / SweepSeconds;
                f = f < 0.5f ? 2f * f * f : 1f - Mathf.Pow(-2f * f + 2f, 2f) / 2f; // ease in and out
                panel.anchoredPosition = new Vector2(Mathf.Lerp(fromX, toX, f), 0f);
                yield return null;
            }
            panel.anchoredPosition = new Vector2(toX, 0f);
        }

        IEnumerator Fade(float to)
        {
            float from = card.alpha;
            for (float t = 0f; t < CardFadeSeconds; t += Time.unscaledDeltaTime)
            {
                card.alpha = Mathf.Lerp(from, to, t / CardFadeSeconds);
                yield return null;
            }
            card.alpha = to;
        }

        void Update()
        {
            if (card.alpha <= 0f) return;
            int dots = (int)(Time.unscaledTime * 3f) % 4;
            loading.text = "LOADING" + new string('.', dots) + new string(' ', 3 - dots);
        }
    }
}
