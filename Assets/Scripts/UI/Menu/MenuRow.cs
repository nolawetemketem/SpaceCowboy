using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>A menu row or card: its label, the value on the right, its own hint, and the "not yet" shake.</summary>
    [RequireComponent(typeof(Button))]
    public class MenuRow : MonoBehaviour
    {
        const float ShakeSeconds = 0.35f, ShakePixels = 6f;

        [Header("Required")]
        [Tooltip("Moves in the shake.")]
        [SerializeField] RectTransform band;
        [SerializeField] TMP_Text label;

        [Header("Optional")]
        [SerializeField] TMP_Text value;
        [Tooltip("Fighter cards: the ship's picture.")]
        [SerializeField] RawImage picture;
        [Tooltip("Shown in the hint line while this row is selected.")]
        public string hint;

        float shake = -1f;

        public Button Button => GetComponent<Button>();
        public string Label { set => label.text = value; }
        public TMP_Text Value => value;

        public Texture Picture
        {
            set
            {
                if (!picture) return;
                picture.texture = value;
                picture.enabled = value;
                if (value && picture.TryGetComponent(out AspectRatioFitter fit)) fit.aspectRatio = value.width / (float)value.height;
            }
        }

        /// <summary>Not yet: a little shake, nothing else happens.</summary>
        public void Shake() => shake = 0f;

        void OnDisable()
        {
            shake = -1f;
            band.anchoredPosition = Vector2.zero;
        }

        void Update()
        {
            if (shake < 0f) return;
            shake += Time.unscaledDeltaTime;
            float t = shake / ShakeSeconds;
            band.anchoredPosition = new Vector2(t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI * 4f) * ShakePixels, 0f);
            if (t >= 1f) shake = -1f;
        }
    }
}
