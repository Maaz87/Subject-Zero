using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public class SubjectZeroMainMenu : MonoBehaviour
{
    [Header("Scenes")]
    public string newGameScene = "Ward_TwoRooms";
    public string continuePrefsKey = "SZ_LastScene";
    public bool requireSaveForContinue = false;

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
        if (settingsButton != null) settingsButton.onClick.AddListener(() => OpenPanel(settingsPanel));
        if (creditsButton != null) creditsButton.onClick.AddListener(() => OpenPanel(creditsPanel));
        if (exitButton != null) exitButton.onClick.AddListener(QuitGame);

        if (ambientLoop != null)
        {
            var amb = gameObject.AddComponent<AudioSource>();
            amb.clip = ambientLoop; amb.loop = true; amb.volume = 0.5f; amb.Play();
        }
    }

    void Start()
    {
        StartCoroutine(Intro());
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

    void StartNewGame()
    {
        StartCoroutine(LoadScene(newGameScene));
    }

    void ContinueGame()
    {
        if (loading) return;
        StartCoroutine(LoadScene(PlayerPrefs.GetString(continuePrefsKey, newGameScene)));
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