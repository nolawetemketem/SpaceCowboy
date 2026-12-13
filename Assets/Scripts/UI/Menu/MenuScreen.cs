using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SpaceCowboy
{
    /// <summary>What the home menu and the floating TV share: pages, the blinking cursor, Esc / B, and the Controls Panel.</summary>
    public abstract class MenuScreen : MonoBehaviour
    {
        [Header("Required")]
        [Tooltip("Shown when the menu comes up.")]
        [SerializeField] protected MenuPage firstPage;
        [Tooltip("Stops taking input while locked.")]
        [SerializeField] CanvasGroup screen;

        [Header("Optional")]
        [Tooltip("Blinks after the title.")]
        [SerializeField] Graphic cursor;
        [SerializeField] ControlsPanel controlsPanel;

        protected Graphic Cursor => cursor;
        protected MenuPage Page { get; private set; }
        protected bool Active { get; private set; } = true;
        Selectable pending, returnTo;
        int shownFrame, ignoreInputUntil;

        protected static GameObject Selected => EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;

        protected virtual void Awake()
        {
            foreach (var page in GetComponentsInChildren<MenuPage>(true)) page.gameObject.SetActive(false);
            if (controlsPanel)
                controlsPanel.Closed += () =>
                {
                    Page.gameObject.SetActive(true);
                    ignoreInputUntil = Time.frameCount + 1; // the press that closed it doesn't reach the menu
                    Defer(returnTo);
                };
            GoTo(firstPage);
        }

        /// <summary>For a button's On Click: go to a page.</summary>
        public void ShowPage(MenuPage page) => GoTo(page);

        protected void GoTo(MenuPage page, Selectable first = null)
        {
            if (Page && Page != page) Page.gameObject.SetActive(false);
            Page = page;
            page.gameObject.SetActive(true);
            Showing(page);
            page.Link();
            Defer(first ? first : page.First);
        }

        /// <summary>A page is about to show: fill in what changes.</summary>
        protected virtual void Showing(MenuPage page) { }

        /// <summary>Selected next frame, so the press that got here doesn't choose it too.</summary>
        void Defer(Selectable what)
        {
            if (EventSystem.current && Selected && Selected.transform.IsChildOf(transform)) EventSystem.current.SetSelectedGameObject(null);
            pending = what;
            shownFrame = Time.frameCount;
        }

        /// <summary>For a button's On Click: sensitivity and controls.</summary>
        public void OpenControls()
        {
            if (!controlsPanel) return;
            returnTo = Selected ? Selected.GetComponent<Selectable>() : null;
            Page.gameObject.SetActive(false);
            controlsPanel.Open();
        }

        protected void CloseControls()
        {
            if (controlsPanel) controlsPanel.Close();
        }

        /// <summary>Stop taking input (a mode was chosen), but stay on screen.</summary>
        public void Lock()
        {
            Active = false;
            screen.interactable = screen.blocksRaycasts = false;
        }

        /// <summary>Take input again, on the first page's top row.</summary>
        public virtual void Unlock()
        {
            Active = true;
            screen.interactable = screen.blocksRaycasts = true;
            ignoreInputUntil = Time.frameCount + 1;
            CloseControls();
            GoTo(firstPage);
        }

        protected virtual void Update()
        {
            if (cursor) cursor.enabled = Time.unscaledTime % 1f < 0.5f;
            if (!Active || (controlsPanel && controlsPanel.IsOpen) || !EventSystem.current) return;
            if (Time.frameCount > shownFrame)
            {
                var selected = Selected;
                if (pending) Select(pending);
                else if (!selected || !selected.transform.IsChildOf(Page.transform)) Select(Page.First); // also after a click on empty space
                pending = null;
            }
            if (Time.frameCount > ignoreInputUntil && Controls.Pressed("Menu/Back")) Back();
            var row = Selected ? Selected.GetComponent<MenuRow>() : null;
            Page.ShowHint(row ? row.hint : null);
        }

        void Back()
        {
            if (Page.back) Page.back.onClick.Invoke();
            else if (Page.parent) GoTo(Page.parent);
        }

        static void Select(Selectable what)
        {
            if (!what) return;
            EventSystem.current.SetSelectedGameObject(null);
            EventSystem.current.SetSelectedGameObject(what.gameObject);
        }
    }
}
