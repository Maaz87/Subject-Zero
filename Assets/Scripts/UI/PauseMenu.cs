using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;

namespace SubjectZero.UI
{
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private TextMeshProUGUI statusText;

        private bool isPaused;
        private string fallbackStatus = "";
        private float fallbackStatusUntil;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);   // remove only the extra PauseMenu component, never its Canvas or GameSystems
                return;
            }
            Instance = this;

            // The pause menu is the Canvas in the GameSystems prefab (PauseCanvas > Backdrop with
            // Resume / Save / Main Menu buttons wired in OnClick). It starts hidden.
            if (pauseRoot != null)
                pauseRoot.SetActive(false);
        }

        private void Update()
        {
            if (Keyboard.current == null) return;

            if (Keyboard.current.escapeKey.wasPressedThisFrame || Keyboard.current.pKey.wasPressedThisFrame)
            {
                if (CanTogglePause())
                    TogglePause();
                return;
            }

            if (isPaused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                if (Keyboard.current.digit1Key.wasPressedThisFrame) Resume();
                else if (Keyboard.current.digit2Key.wasPressedThisFrame) SaveGame();
                else if (Keyboard.current.digit3Key.wasPressedThisFrame) ReturnToMainMenu();
            }
        }

        private bool CanTogglePause()
        {
            if (SceneManager.GetActiveScene().buildIndex == 0) return false;
            // Only pause in gameplay scenes (not the main menu or the settings scene).
            if (!isPaused && FindFirstObjectByType<PlayerMove>() == null) return false;

            if (!isPaused)
            {
                if (Time.timeScale == 0f) return false;
                if (ReaderPanel.Instance != null && ReaderPanel.Instance.IsOpen) return false;
            }

            return true;
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            SetPausedState(isPaused);
        }

        public void Resume()
        {
            isPaused = false;
            SetPausedState(false);
        }

        private void SetPausedState(bool paused)
        {
            Time.timeScale = paused ? 0f : 1f;

            if (pauseRoot != null)
            {
                pauseRoot.SetActive(paused);
                if (paused) EnsureEventSystem();   // the buttons need an EventSystem to be clickable
            }
            if (statusText != null) statusText.text = "";

            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;

            var look = FindFirstObjectByType<PlayerLook>();
            var move = FindFirstObjectByType<PlayerMove>();
            var inter = FindFirstObjectByType<Interactor>();

            if (look != null) look.lookEnabled = !paused;
            if (move != null) move.moveEnabled = !paused;
            if (inter != null) inter.enabled = !paused;

            fallbackStatus = "";
        }

        public void SaveGame()
        {
            SaveSystem.Save("manual_pause");
            fallbackStatus = "Game Saved!";
            if (statusText != null) statusText.text = fallbackStatus;
            fallbackStatusUntil = Time.unscaledTime + 2f;
        }

        public void ReturnToMainMenu()
        {
            isPaused = false;
            Time.timeScale = 1f;
            // Hide the pause Canvas first: it lives on GameSystems, which survives the scene change,
            // so without this it stayed on screen over the main menu.
            if (pauseRoot != null) pauseRoot.SetActive(false);
            if (statusText != null) statusText.text = "";
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (SceneLoader.Instance != null)
                SceneLoader.Instance.Load("MainMenu", "");
            else
                SceneManager.LoadScene(0);
        }


        private static void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null) return;
            var es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
        }

        // Old OnGUI menu: only used if the Canvas (pauseRoot) is missing.
        private void OnGUI()
        {
            if (!isPaused || pauseRoot != null) return;

            GUI.depth = -100;
            GUI.color = new Color(0.04f, 0.04f, 0.06f, 0.85f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 34,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };
            var btnStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 20
            };

            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;

            GUI.Label(new Rect(cx - 200f, cy - 170f, 400f, 50f), "PAUSED", titleStyle);

            if (GUI.Button(new Rect(cx - 150f, cy - 80f, 300f, 50f), "[1] Resume", btnStyle))
                Resume();

            if (GUI.Button(new Rect(cx - 150f, cy - 15f, 300f, 50f), "[2] Save Game", btnStyle))
                SaveGame();

            if (GUI.Button(new Rect(cx - 150f, cy + 50f, 300f, 50f), "[3] Main Menu", btnStyle))
                ReturnToMainMenu();

            if (!string.IsNullOrEmpty(fallbackStatus) && Time.unscaledTime < fallbackStatusUntil)
            {
                var statusStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 18,
                    alignment = TextAnchor.MiddleCenter
                };
                GUI.Label(new Rect(cx - 200f, cy + 120f, 400f, 35f), fallbackStatus, statusStyle);
            }
        }
    }
}
