using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>One page of a menu: its rows (or cards), the hint line under them, and what Esc / B does.</summary>
    public class MenuPage : MonoBehaviour
    {
        [Header("Optional")]
        [Tooltip("Esc / B presses this.")]
        public Button back;
        [Tooltip("Without a back button, Esc / B goes to this page.")]
        public MenuPage parent;
        [Tooltip("Shows the page's hint, or the selected row's own.")]
        [SerializeField] TMP_Text hint;

        [Header("Tuning")]
        [Tooltip("More than 1 for a grid of cards.")]
        [SerializeField, Min(1)] int columns = 1;

        string pageHint;
        bool read;

        /// <summary>The line under the rows when the selected row has no hint of its own.</summary>
        public string Hint
        {
            get { ReadHint(); return pageHint; }
            set { read = true; pageHint = value; }
        }

        void ReadHint()
        {
            if (read) return;
            read = true;
            pageHint = hint ? hint.text : "";
        }

        public void ShowHint(string rowHint)
        {
            if (hint) hint.text = string.IsNullOrEmpty(rowHint) ? Hint : rowHint;
        }

        Selectable[] Rows => GetComponentsInChildren<Selectable>();

        public Selectable First
        {
            get
            {
                var rows = Rows;
                return rows.Length > 0 ? rows[0] : null;
            }
        }

        /// <summary>Up and down (and left and right in a grid) through the showing rows, wrapping around.</summary>
        public void Link()
        {
            ReadHint();
            var rows = Rows;
            int n = rows.Length, gridRows = (n + columns - 1) / Mathf.Max(1, columns);
            for (int i = 0; i < n; i++)
            {
                var nav = new Navigation { mode = Navigation.Mode.Explicit };
                if (columns <= 1)
                {
                    nav.selectOnUp = rows[(i - 1 + n) % n];
                    nav.selectOnDown = rows[(i + 1) % n];
                }
                else
                {
                    int row = i / columns, column = i % columns;
                    nav.selectOnUp = rows[Mathf.Min(((row - 1 + gridRows) % gridRows) * columns + column, n - 1)];
                    nav.selectOnDown = rows[Mathf.Min(((row + 1) % gridRows) * columns + column, n - 1)];
                    nav.selectOnLeft = rows[(i - 1 + n) % n];
                    nav.selectOnRight = rows[(i + 1) % n];
                }
                rows[i].navigation = nav;
            }
        }
    }
}
