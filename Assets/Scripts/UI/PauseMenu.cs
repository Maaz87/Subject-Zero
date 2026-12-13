using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

namespace SubjectZero.UI
{
    /// <summary>
    /// The pause menu (Esc or P in a gameplay scene), in the style of the main menu and settings.
    /// Resume, Save Game, Load Game, Restart Checkpoint, Inventory, Map, Options, Controls, Main Menu, Quit to Desktop,
    /// with a side card for the chapter, objective, play time and difficulty. Restart, Main Menu and Quit ask first.
    /// The old Canvas (pauseRoot, in the GameSystems prefab) stays hidden; this menu builds its own Canvas.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        [Header("Old UI (kept hidden; the menu now builds its own Canvas)")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private TextMeshProUGUI statusText;

        public bool IsPaused => isPaused;

        bool isPaused;
        int changedFrame = -1;
        Canvas canvas;
        RectTransform root, mainPanel, subHolder;
        TextMeshProUGUI infoChapter, infoObjective, infoMeta, status;
        ConfirmDialog confirm;
        SZButton firstButton;
        GameObject sub;          // the open sub screen (save, load, options, controls), if any
        int subClosedFrame = -1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);   // remove only the extra PauseMenu component, never its Canvas or GameSystems
                return;
            }
            Instance = this;
            if (pauseRoot != null) pauseRoot.SetActive(false);
            Build();
        }

        void Build()
        {
            canvas = SZUI.MakeCanvas("SZ Pause", 950, transform);
            root = (RectTransform)canvas.transform;
            canvas.gameObject.AddComponent<CanvasGroup>();
            SZUI.FillImg(root, "Dim", new Color(0.005f, 0.012f, 0.015f, 0.86f)).raycastTarget = true;
            var art = SZUI.MenuBackground();
            if (art != null) { var bg = SZUI.FillImg(root, "Art", new Color(1, 1, 1, 0.22f)); bg.sprite = art; }

            mainPanel = SZUI.Fill(root, "Main");
            SZUI.Text(mainPanel, "Patient", "PATIENT NO. 14", 26, SZUI.Cream, new Vector2(0, 1), new Vector2(150, -110), new Vector2(500, 34), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            var t = SZUI.Title(mainPanel, "PAUSED", new Vector2(0, 1), new Vector2(144, -146), 84); t.rectTransform.pivot = new Vector2(0, 1);

            string[] labels = { "RESUME", "SAVE GAME", "LOAD GAME", "RESTART CHECKPOINT", "INVENTORY", "MAP", "OPTIONS", "CONTROLS", "MAIN MENU", "QUIT TO DESKTOP" };
            System.Action[] acts = { Resume, () => OpenSub(SlotScreen.Build(subHolder, SlotScreen.Mode.Save, CloseSub).gameObject),
                () => OpenSub(SlotScreen.Build(subHolder, SlotScreen.Mode.Load, CloseSub, LoadSlot).gameObject), AskRestart,
                () => OpenJournal(GameMenu.Tab.Inventory), () => OpenJournal(GameMenu.Tab.Map),
                () => OpenSub(OptionsScreen.Build(subHolder, CloseSub).gameObject), OpenControls, AskMainMenu, AskQuit };
            for (int i = 0; i < labels.Length; i++)
            {
                var b = SZUI.Button(mainPanel, labels[i], acts[i], new Vector2(0, 1), Vector2.zero, new Vector2(440, 58), 27);
                var r = b.GetComponent<RectTransform>(); r.pivot = new Vector2(0, 1);
                r.anchoredPosition = new Vector2(150, -290 - i * 68 - (i >= 8 ? 16 : 0));
                if (i == 0) firstButton = b;
            }

            var card = SZUI.Card(mainPanel, "Info", new Vector2(1, 0.5f), new Vector2(-150, 0), new Vector2(720, 520));
            card.pivot = new Vector2(1, 0.5f); card.anchoredPosition = new Vector2(-150, -10);
            SZUI.Text(card, "Head", "CURRENT OBJECTIVE", 20, SZUI.Teal, new Vector2(0, 1), new Vector2(46, -44), new Vector2(620, 26), TextAlignmentOptions.TopLeft, FontStyles.Bold).characterSpacing = 6f;
            infoChapter = SZUI.Text(card, "Chapter", "", 22, SZUI.Grey, new Vector2(0, 1), new Vector2(46, -80), new Vector2(620, 30), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            infoObjective = SZUI.Text(card, "Objective", "", 40, SZUI.Cream, new Vector2(0, 1), new Vector2(46, -118), new Vector2(630, 150), TextAlignmentOptions.TopLeft, FontStyles.Italic);
            SZUI.Line(card, new Vector2(0.5f, 0), new Vector2(0, 196), 630, SZUI.TealDim);
            infoMeta = SZUI.Text(card, "Meta", "", 23, SZUI.Cream, new Vector2(0, 0), new Vector2(46, 40), new Vector2(630, 140), TextAlignmentOptions.BottomLeft, FontStyles.Normal, new Vector2(0, 0));
            status = SZUI.Text(mainPanel, "Status", "", 24, SZUI.Accent, new Vector2(0, 0), new Vector2(150, 50), new Vector2(800, 34), TextAlignmentOptions.BottomLeft, FontStyles.Italic, new Vector2(0, 0));

            subHolder = SZUI.Fill(root, "Sub");
            confirm = ConfirmDialog.Build(root);
            canvas.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (Keyboard.current == null) return;
            bool esc = Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame;
            if (!esc) return;
            if (isPaused)
            {
                // sub screens and the dialog handle their own Esc
                if (sub != null || confirm.IsOpen || subClosedFrame == Time.frameCount || confirm.ClosedFrame == Time.frameCount) return;
                if (Time.frameCount != changedFrame) Resume();
                return;
            }
            if (CanPause()) Pause();
        }

        private bool CanPause()
        {
            if (Time.frameCount == changedFrame) return false;
            if (SceneManager.GetActiveScene().buildIndex == 0) return false;
            if (FindFirstObjectByType<PlayerMove>() == null) return false;
            if (Time.timeScale == 0f) return false;
            if (PlayerState.UIOpen) return false;   // the reader, journal or keypad is open
            return true;
        }

        public void TogglePause() { if (isPaused) Resume(); else Pause(); }

        public void Pause()
        {
            isPaused = true;
            changedFrame = Time.frameCount;
            SetPausedState(true);
            RefreshInfo();
            status.text = "";
            SZUI.Select(firstButton);
        }

        public void Resume()
        {
            if (!isPaused) return;
            CloseSub();
            isPaused = false;
            changedFrame = Time.frameCount;
            SetPausedState(false);
        }

        private void SetPausedState(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;
            canvas.gameObject.SetActive(paused);
            if (paused) { SZUI.EnsureEventSystem(); SZAnim.Play(canvas.gameObject, "SZFadeIn", "Open"); }
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;
            var look = FindFirstObjectByType<PlayerLook>();
            var move = FindFirstObjectByType<PlayerMove>();
            var inter = FindFirstObjectByType<Interactor>();
            if (look != null) look.lookEnabled = !paused;
            if (move != null) move.moveEnabled = !paused;
            if (inter != null) inter.enabled = !paused;
        }

        void RefreshInfo()
        {
            var w = WorldState.Capture();
            var o = Objectives.Current(w);
            infoChapter.text = o.chapter;
            infoObjective.text = o.Title(w);
            string diff = new[] { "Easy", "Normal", "Hard" }[Mathf.Clamp(SubjectZeroSettings.Difficulty, 0, 2)];
            infoMeta.text = "<color=#87D9D4>Location</color>   " + GameSession.WingName(SceneManager.GetActiveScene().name) +
                            "\n<color=#87D9D4>Play time</color>   " + GameSession.FormatTime(GameSession.PlayTime) +
                            "\n<color=#87D9D4>Difficulty</color>   " + diff +
                            "\n<color=#87D9D4>Marbles</color>   " + Marbles.Found(w) + " / " + Marbles.Total + "      <color=#87D9D4>Trophies</color>   " + Trophies.EarnedCount + " / " + Trophies.All.Count;
        }

        // ------------------------------------------------------------------ sub screens

        void OpenSub(GameObject screen)
        {
            if (sub != null) Destroy(sub);
            sub = screen;
            mainPanel.gameObject.SetActive(false);
        }

        void CloseSub()
        {
            if (sub == null) return;
            Destroy(sub);
            sub = null;
            subClosedFrame = Time.frameCount;
            mainPanel.gameObject.SetActive(true);
            RefreshInfo();
            SZUI.Select(firstButton);
        }

        void OpenControls()
        {
            var rt = SZUI.Fill(subHolder, "Controls");
            var card = SZUI.Card(rt, "Card", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1320, 640));
            card.pivot = new Vector2(0.5f, 0.5f); card.anchoredPosition = Vector2.zero;
            var t = SZUI.Title(card, "CONTROLS", new Vector2(0, 1), new Vector2(60, -50), 70); t.rectTransform.pivot = new Vector2(0, 1);
            var txt = SZUI.Text(card, "Keys", OptionsScreen.ControlsText(), 28, SZUI.Cream, new Vector2(0, 1), new Vector2(64, -170), new Vector2(1190, 320), TextAlignmentOptions.TopLeft);
            txt.lineSpacing = 14f;
            var back = SZUI.Button(card, "BACK", CloseSub, new Vector2(0, 0), Vector2.zero, new Vector2(220, 58), 26);
            var br = back.GetComponent<RectTransform>(); br.pivot = new Vector2(0, 0); br.anchoredPosition = new Vector2(64, 40);
            rt.gameObject.AddComponent<EscBack>().onBack = CloseSub;
            OpenSub(rt.gameObject);
            SZUI.Select(back);
        }

        void OpenJournal(GameMenu.Tab tab)
        {
            if (GameMenu.Instance == null) return;
            Resume();
            GameMenu.Instance.Open(tab);
        }

        void LoadSlot(string slot)
        {
            if (!SaveSystem.Exists(slot)) return;
            confirm.Ask("Load this save?", "Anything since your last save will be lost.", "LOAD", () =>
            {
                CloseSub();
                isPaused = false;
                canvas.gameObject.SetActive(false);
                SaveSystem.Load(slot);
            });
        }

        void AskRestart()
        {
            if (!SaveSystem.Exists(SaveSystem.Auto)) { status.text = "There is no checkpoint yet."; return; }
            confirm.Ask("Restart from the checkpoint?", "Anything since the last checkpoint will be lost.", "RESTART", () =>
            {
                isPaused = false;
                canvas.gameObject.SetActive(false);
                SaveSystem.Load(SaveSystem.Auto);
            });
        }

        void AskMainMenu() => confirm.Ask("Quit to the main menu?", "Anything since your last save will be lost.", "QUIT", ReturnToMainMenu);
        void AskQuit() => confirm.Ask("Quit to the desktop?", "Anything since your last save will be lost.", "QUIT", () =>
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        });

        // ------------------------------------------------------------------ old public API (still called from the Inspector)

        public void SaveGame()
        {
            bool ok = SaveSystem.SaveTo("slot1", "manual_pause");
            status.text = ok ? "Game saved to slot 1." : "Could not save.";
        }

        public void ReturnToMainMenu()
        {
            CloseSub();
            isPaused = false;
            Time.timeScale = 1f;
            canvas.gameObject.SetActive(false);
            if (pauseRoot != null) pauseRoot.SetActive(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            if (SceneLoader.Instance != null) SceneLoader.Instance.Load("MainMenu", "");
            else SceneManager.LoadScene(0);
        }
    }

    /// <summary>Esc on a simple sub screen goes back.</summary>
    public class EscBack : MonoBehaviour
    {
        public System.Action onBack;
        void Update()
        {
            var kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) onBack?.Invoke();
        }
    }
}
