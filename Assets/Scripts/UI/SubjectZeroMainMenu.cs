using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SubjectZeroMainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string newGameScene = "Level_Demo";
    [Tooltip("Scene the Settings button opens. Leave empty to open the Settings Panel instead.")]
    public string settingsScene = "SettingsMenu";
    public string continuePrefsKey = "SZ_LastScene";
    public bool requireSaveForContinue = false;          // (old, not used: Continue is always greyed out until a save exists)
    [Tooltip("Ticked: hide Continue when there is no save. Unticked: show it greyed out.")]
    public bool hideContinueWithoutSave = false;

    [Header("UI References (Drag & Drop from Hierarchy)")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private CanvasGroup fadeGroup;
    [SerializeField] private CanvasGroup menuGroup;

    [Header("Buttons")]
    [SerializeField] private Button newGameButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button creditsButton;
    [SerializeField] private Button exitButton;

    [Header("Audio (optional)")]
    public AudioClip hoverClip;
    public AudioClip clickClip;
    public AudioClip ambientLoop;

    AudioSource sfx;
    bool loading;

    void Awake()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;

        // Hook up buttons
        if (newGameButton != null) newGameButton.onClick.AddListener(StartNewGame);
        if (continueButton != null) continueButton.onClick.AddListener(ContinueGame);
        if (settingsButton != null) settingsButton.onClick.AddListener(OpenSettings);
        if (creditsButton != null) creditsButton.onClick.AddListener(() => OpenPanel(creditsPanel));
        if (exitButton != null) exitButton.onClick.AddListener(QuitGame);

        if (ambientLoop != null)
        {
            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambientLoop; amb.loop = true; amb.volume = SubjectZeroSettings.Music / 100f; amb.Play();
        }
    }

    /// <summary>Set by the ending: the menu opens on the credits once.</summary>
    public static bool OpenCreditsNext;

    void Start()
    {
        RefreshContinue();
        StartCoroutine(Intro());
        if (OpenCreditsNext && creditsPanel != null) { OpenCreditsNext = false; OpenPanel(creditsPanel); }
    }

    /// <summary>Like real games: Continue only works once a checkpoint (or pause-menu save) exists.</summary>
    public void RefreshContinue()
    {
        if (continueButton == null) return;
        bool hasSave = SaveSystem.Exists();
        if (hideContinueWithoutSave) { continueButton.gameObject.SetActive(hasSave); return; }
        continueButton.interactable = hasSave;
        foreach (var label in continueButton.GetComponentsInChildren<TMP_Text>(true))
            label.alpha = hasSave ? 1f : 0.35f;
    }

    void OpenPanel(GameObject panel)
    {
        if (loading) return;
        if (menuGroup != null) menuGroup.interactable = false;
        mainMenuPanel.SetActive(false);
        panel.SetActive(true);
    }

    public void ClosePanels()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (creditsPanel != null) creditsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
        if (menuGroup != null) menuGroup.interactable = true;
    }

    void OpenSettings()
    {
        if (!string.IsNullOrEmpty(settingsScene)) StartCoroutine(LoadScene(settingsScene));
        else OpenPanel(settingsPanel);
    }

    void StartNewGame()
    {
        SaveSystem.NewGame();   // clear the old save and progress (key, fuse, power, documents)
        StartCoroutine(LoadScene(newGameScene));
    }

    void ContinueGame()
    {
        if (loading) return;
        // Load the last checkpoint / pause-menu save; with no save, start a new game.
        if (SaveSystem.Exists()) StartCoroutine(ContinueRoutine());
    }

    IEnumerator ContinueRoutine()
    {
        loading = true;
        if (menuGroup != null) menuGroup.interactable = false;
        if (fadeGroup != null) fadeGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(0.9f);
        if (!SaveSystem.Continue())
        {
            loading = false;
            SaveSystem.NewGame();
            StartCoroutine(LoadScene(newGameScene));
        }
    }

    void QuitGame()
    {
        if (loading) return;
        StartCoroutine(QuitRoutine());
    }

    IEnumerator Intro()
    {
        if (fadeGroup != null) fadeGroup.alpha = 1f;
        if (menuGroup != null) menuGroup.alpha = 0f;
        yield return null;
        
        float t = 0f;
        while (t < 1.8f)
        {
            t += Time.unscaledDeltaTime;
            if (fadeGroup != null) fadeGroup.alpha = 1f - Mathf.SmoothStep(0f, 1f, t / 1.6f);
            if (menuGroup != null) menuGroup.alpha = Mathf.SmoothStep(0f, 1f, (t - 0.3f) / 1.3f);
            yield return null;
        }
        if (fadeGroup != null) fadeGroup.alpha = 0f;
        if (menuGroup != null) menuGroup.alpha = 1f;
    }

    IEnumerator QuitRoutine()
    {
        loading = true;
        if (fadeGroup != null) fadeGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(0.6f);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    IEnumerator LoadScene(string scene)
    {
        if (loading) yield break;
        if (!Application.CanStreamedLevelBeLoaded(scene))
        {
            Debug.LogError($"[MainMenu] Scene '{scene}' is not in the Build Profiles scene list.");
            yield break;
        }
        loading = true;
        if (menuGroup != null) menuGroup.interactable = false;
        if (fadeGroup != null) fadeGroup.alpha = 1f;
        yield return new WaitForSecondsRealtime(0.9f);
        SceneManager.LoadScene(scene);
    }
}