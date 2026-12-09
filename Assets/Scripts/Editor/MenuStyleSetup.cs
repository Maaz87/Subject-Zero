#if UNITY_EDITOR
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Editor-only. Menu: Tools > Hollowmere > Match Pause Menu To Main Menu
// 1. Restyles the pause Canvas in GameSystems.prefab to the new main menu's look:
//    near-black backdrop, teal "PAUSED" title, teal buttons with black bold text, same font
//    (LiberationSans SDF) and the same button colour states as the main menu buttons.
// 2. Adds a BACK button to the SettingsMenu scene (it had no way back), with
//    On Click > SceneButton.Load ("MainMenu"). Esc does the same.
// Everything is normal Canvas / Image / TextMeshPro / Button objects you can edit by hand afterwards.
// Running it again re-applies the colours (it would overwrite hand edits on those same fields).
public static class MenuStyleSetup
{
    const string PrefabPath = "Assets/Resources/GameSystems.prefab";
    const string SettingsScenePath = "Assets/Scenes/SettingsMenu.unity";
    const string FontGuid = "8f586378b4e144a9851e7b34d9b748ee";   // LiberationSans SDF, used by the main menu

    static readonly Color Teal = new Color(0f, 1f, 0.82407f, 1f);          // main menu title + button fill
    static readonly Color Backdrop = new Color(0.01f, 0.035f, 0.04f, 0.93f);

    [MenuItem("Tools/Hollowmere/Match Pause Menu To Main Menu")]
    static void Run()
    {
        TMP_FontAsset font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
        Sprite uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        // ---------- 1. pause menu ----------
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform backdrop = root.transform.Find("PauseCanvas/Backdrop");
            if (backdrop == null) { Debug.LogError("Match Pause Menu: PauseCanvas/Backdrop not found in GameSystems."); return; }

            Image bg = backdrop.GetComponent<Image>();
            if (bg != null) bg.color = Backdrop;

            Transform title = backdrop.Find("Title");
            if (title != null)
            {
                TextMeshProUGUI t = title.GetComponent<TextMeshProUGUI>();
                if (t != null)
                {
                    if (font != null) t.font = font;
                    t.color = Teal;
                    t.fontStyle = FontStyles.Bold | FontStyles.Italic;
                    t.fontSize = 96;
                    t.text = "PAUSED";
                }
            }

            foreach (string b in new[] { "ResumeButton", "SaveButton", "MenuButton" })
            {
                Transform bt = backdrop.Find(b);
                if (bt == null) continue;
                Image img = bt.GetComponent<Image>();
                if (img != null)
                {
                    img.color = Teal;
                    if (uiSprite != null) { img.sprite = uiSprite; img.type = Image.Type.Sliced; }
                }
                Button button = bt.GetComponent<Button>();
                if (button != null)
                {
                    ColorBlock cb = button.colors;              // same states as the main menu buttons
                    cb.normalColor = new Color(0f, 0.85536385f, 1f, 1f);
                    cb.highlightedColor = new Color(0.9607843f, 0.9607843f, 0.9607843f, 1f);
                    cb.pressedColor = Color.black;
                    cb.selectedColor = Color.white;
                    button.colors = cb;
                }
                TextMeshProUGUI label = bt.GetComponentInChildren<TextMeshProUGUI>(true);
                if (label != null)
                {
                    if (font != null) label.font = font;
                    label.color = Color.black;
                    label.fontStyle = FontStyles.Bold | FontStyles.Italic;
                    label.fontSize = 33;
                }
            }

            Transform status = backdrop.Find("StatusText");
            if (status != null)
            {
                TextMeshProUGUI s = status.GetComponent<TextMeshProUGUI>();
                if (s != null) { if (font != null) s.font = font; s.color = Teal; }
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Debug.Log("Match Pause Menu: pause Canvas restyled (teal title and buttons, main menu font).");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // ---------- 2. Main menu: New Game must open Level_Demo (it pointed at "Ward_TwoRooms", not in the build) ----------
        Scene menu = SceneManager.GetSceneByPath("Assets/Scenes/MainMenu.unity");
        bool menuOpenedHere = false;
        if (!menu.isLoaded) { menu = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Additive); menuOpenedHere = true; }
        foreach (GameObject go in menu.GetRootGameObjects())
            foreach (SubjectZeroMainMenu mm in go.GetComponentsInChildren<SubjectZeroMainMenu>(true))
            {
                Undo.RecordObject(mm, "Main menu scenes");
                mm.newGameScene = "Level_Demo";
                mm.settingsScene = "SettingsMenu";
                EditorUtility.SetDirty(mm);
                EditorSceneManager.MarkSceneDirty(menu);
                Debug.Log("Match Pause Menu: Main menu New Game Scene = Level_Demo, Settings Scene = SettingsMenu.");
            }
        if (menuOpenedHere) { EditorSceneManager.SaveScene(menu); EditorSceneManager.CloseScene(menu, true); }

        // ---------- 3. BACK button in the SettingsMenu scene ----------
        Scene settings = SceneManager.GetSceneByPath(SettingsScenePath);
        bool openedHere = false;
        if (!settings.isLoaded)
        {
            settings = EditorSceneManager.OpenScene(SettingsScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }

        Canvas canvas = null;
        foreach (GameObject go in settings.GetRootGameObjects())
        {
            canvas = go.GetComponentInChildren<Canvas>(true);
            if (canvas != null) break;
        }

        if (canvas == null) Debug.LogWarning("Match Pause Menu: no Canvas in SettingsMenu, BACK button not added.");
        else if (canvas.transform.Find("BackButton") != null) Debug.Log("Match Pause Menu: SettingsMenu already has a BACK button.");
        else
        {
            GameObject back = new GameObject("BackButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(SceneButton));
            Undo.RegisterCreatedObjectUndo(back, "BACK button");
            back.transform.SetParent(canvas.transform, false);
            RectTransform rt = (RectTransform)back.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
            rt.pivot = new Vector2(0f, 0f);
            rt.anchoredPosition = new Vector2(60f, 50f);
            rt.sizeDelta = new Vector2(240f, 64f);

            Image img = back.GetComponent<Image>();
            img.color = Teal;
            if (uiSprite != null) { img.sprite = uiSprite; img.type = Image.Type.Sliced; }

            SceneButton sb = back.GetComponent<SceneButton>();
            sb.sceneName = "MainMenu";
            Button button = back.GetComponent<Button>();
            UnityEventTools.AddPersistentListener(button.onClick, new UnityEngine.Events.UnityAction(sb.Load));

            GameObject txt = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txt.transform.SetParent(back.transform, false);
            RectTransform tr = (RectTransform)txt.transform;
            tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = tr.offsetMax = Vector2.zero;
            TextMeshProUGUI label = txt.GetComponent<TextMeshProUGUI>();
            if (font != null) label.font = font;
            label.text = "BACK";
            label.fontSize = 33;
            label.fontStyle = FontStyles.Bold | FontStyles.Italic;
            label.color = Color.black;
            label.alignment = TextAlignmentOptions.Center;

            EditorSceneManager.MarkSceneDirty(settings);
            Debug.Log("Match Pause Menu: BACK button added to SettingsMenu (On Click > SceneButton.Load MainMenu).");
        }

        if (openedHere)
        {
            EditorSceneManager.SaveScene(settings);
            EditorSceneManager.CloseScene(settings, true);
        }
        else Debug.Log("Match Pause Menu: SettingsMenu is open, press Ctrl+S to keep the BACK button.");
    }
}
#endif
