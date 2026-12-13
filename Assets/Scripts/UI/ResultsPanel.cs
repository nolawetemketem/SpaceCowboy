using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>The end of a match or race (the Results prefab, a page on the floating TV): a table of every pilot, PLAY AGAIN and MAIN MENU. The TV's title shows the winner.</summary>
    [RequireComponent(typeof(MenuPage))]
    public class ResultsPanel : MonoBehaviour
    {
        /// <summary>One pilot's row: their name, then one value per column after it.</summary>
        public struct Line
        {
            public string pilot;
            public int team; // pilots of one team are listed together; free for all is all one team here
            public string[] values;
            public bool you;
        }

        /// <summary>The table, ready to show: the column headings after PILOT, and the rows in order.</summary>
        public class Table
        {
            public string[] columns;
            public List<Line> lines = new();
        }

        [Header("Required")]
        [SerializeField] TMP_Text subtitle, table;
        [SerializeField] Button playAgain, mainMenu;

        [Header("Tuning")]
        [Tooltip("A button's label while it's selected, and otherwise.")]
        [SerializeField] Color labelOn = Palette.Crt;
        [SerializeField] Color labelOff = Palette.Amber;

        public event Action PlayAgain, MainMenu;

        Button[] buttons;

        void Awake()
        {
            buttons = new[] { playAgain, mainMenu };
            playAgain.onClick.AddListener(() => PlayAgain?.Invoke());
            mainMenu.onClick.AddListener(() => MainMenu?.Invoke());
        }

        /// <summary>Fill in the match line and the table; the TV shows the page.</summary>
        public void Fill(string match, Table results)
        {
            subtitle.text = match;

            var text = new StringBuilder();
            // The pilot's name, then each column 16% further along, starting at 40%.
            void Row(string pilot, string[] values)
            {
                text.Append(pilot);
                for (int c = 0; c < values.Length; c++) text.Append($"<pos={40 + 16 * c}%>").Append(values[c]);
                text.AppendLine();
            }
            text.Append($"<color=#{ColorUtility.ToHtmlStringRGB(Palette.AmberDim)}>");
            Row("PILOT", results.columns);
            text.Append("</color>");
            var lines = results.lines;
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                // A blank line between teams stands in for team colors.
                if (i > 0 && line.team != lines[i - 1].team) text.AppendLine();
                Row(line.you ? line.pilot + " (YOU)" : line.pilot, line.values);
            }
            table.text = text.ToString();
        }

        void Update()
        {
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            foreach (var button in buttons)
            {
                var label = button.GetComponentInChildren<TMP_Text>();
                if (label) label.color = button.gameObject == selected ? labelOn : labelOff;
            }
        }
    }
}
