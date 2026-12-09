using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Loads a scene. Hook Load() to a Button's On Click in the Inspector (for example the Settings BACK button).
/// Tick "Escape Also Loads" so Esc does the same thing.
/// </summary>
public class SceneButton : MonoBehaviour
{
    public string sceneName = "MainMenu";
    public bool escapeAlsoLoads = true;

    bool loading;

    void Update()
    {
        if (escapeAlsoLoads && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Load();
    }

    public void Load()
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogError("[SceneButton] Scene '" + sceneName + "' is not in the Build Profiles scene list.");
            return;
        }
        loading = true;
        PlayerPrefs.Save();
        SceneManager.LoadScene(sceneName);
    }
}
