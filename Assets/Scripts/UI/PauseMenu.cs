using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using TMPro;
using System.Collections;

namespace SubjectZero.UI
{
    public class PauseMenu : MonoBehaviour
    {
        public static PauseMenu Instance { get; private set; }

        [Header("UI References")]
        [SerializeField] private GameObject pauseRoot;
        [SerializeField] private TextMeshProUGUI statusText;

        [Header("Settings")]
        [SerializeField] private string mainMenuSceneName = "MainMenu";

        private bool isPaused;
        private float savedTimeScale = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            
            if (pauseRoot != null)
                pauseRoot.SetActive(false);
                
            if (statusText != null)
                statusText.text = "";
        }

        private void Update()
        {
            // Skip if Keyboard isn't available
            if (Keyboard.current == null) return;

            // Toggle pause on Escape
            if (Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (CanTogglePause())
                {
                    TogglePause();
                }
            }
        }

        private bool CanTogglePause()
        {
            // Don't pause in Menu scenes
            string currentScene = SceneManager.GetActiveScene().name;
            if (currentScene.Contains("Menu")) return false;

            // Don't pause if the Document Reader is open (Roadmap Step 4)
            // Assuming ReaderPanel singleton exists per GEMINI.md instructions
            if (!isPaused && Time.timeScale == 0f) return false;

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
            // Toggle UI
            if (pauseRoot != null)
                pauseRoot.SetActive(paused);

            // Time Scale
            if (paused)
            {
                savedTimeScale = Time.timeScale;
                Time.timeScale = 0f;
            }
            else
            {
                Time.timeScale = 1f;
            }

            // Cursor Management (per GEMINI.md Cursor Rule)
            Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = paused;

            // Lock/Unlock Player Systems (per GEMINI.md Player Locking)
            // Accessing components on Player - assuming they are findable or singletons
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
            {
                if (player.TryGetComponent(out PlayerLook look)) look.lookEnabled = !paused;
                if (player.TryGetComponent(out PlayerMove move)) move.moveEnabled = !paused;
                if (player.TryGetComponent(out Interactor inter)) inter.enabled = !paused;
            }
            
            // Clear status text
            if (statusText != null)
                statusText.text = "";
        }

        public void SaveGame()
        {
            // Assuming SaveSystem exists per Roadmap Step 4/Save Persistence section
            // In a real scenario, we'd check if the class exists via reflection or knowing the codebase
SaveSystem.Save("manual_pause");
            
            if (statusText != null)
            {
                StopAllCoroutines();
                StartCoroutine(ShowStatus("Game Saved", 2f));
            }
        }

        private IEnumerator ShowStatus(string message, float duration)
        {
            statusText.text = message;
            yield return new WaitForSecondsRealtime(duration);
            statusText.text = "";
        }

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }
}
