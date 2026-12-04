using UnityEngine;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine.UI;
using TMPro;
using SubjectZero.UI;

namespace SubjectZero.Editor
{
    public static class Step7Builder
    {
        private const string GameSystemsPath = "Assets/Resources/GameSystems.prefab";

        [MenuItem("Subject-Zero/Build Step 7 Assets")]
        public static void BuildStep7()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(GameSystemsPath);
            
            // 1. Setup Canvas
            GameObject canvasObj = new GameObject("PauseCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObj.transform.SetParent(root.transform);
            
            Canvas canvas = canvasObj.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 90;

            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            // 2. Add PauseMenu Controller
            PauseMenu pauseMenu = root.GetComponentInChildren<PauseMenu>();
            if (pauseMenu == null)
            {
                pauseMenu = root.AddComponent<PauseMenu>();
            }

            // 3. Create Backdrop Panel
            GameObject panel = new GameObject("Backdrop", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(canvasObj.transform, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.sizeDelta = Vector2.zero;
            
            Image panelImg = panel.GetComponent<Image>();
            panelImg.color = new Color(0, 0, 0, 0.85f);
            
            // 4. Create Title
            GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(TextMeshProUGUI));
            titleObj.transform.SetParent(panel.transform, false);
            TextMeshProUGUI titleText = titleObj.GetComponent<TextMeshProUGUI>();
            titleText.text = "PAUSED";
            titleText.fontSize = 72;
            titleText.alignment = TextAlignmentOptions.Center;
            titleText.fontStyle = FontStyles.Bold;
            
            RectTransform titleRect = titleObj.GetComponent<RectTransform>();
            titleRect.anchoredPosition = new Vector2(0, 300);
            titleRect.sizeDelta = new Vector2(600, 100);

            // 5. Create Status Text
            GameObject statusObj = new GameObject("StatusText", typeof(RectTransform), typeof(TextMeshProUGUI));
            statusObj.transform.SetParent(panel.transform, false);
            TextMeshProUGUI statusText = statusObj.GetComponent<TextMeshProUGUI>();
            statusText.text = "";
            statusText.fontSize = 24;
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.color = Color.yellow;

            RectTransform statusRect = statusObj.GetComponent<RectTransform>();
            statusRect.anchoredPosition = new Vector2(0, -350);
            statusRect.sizeDelta = new Vector2(600, 50);

            // 6. Create Buttons
            Button resumeBtn = CreateButton("ResumeButton", "RESUME", panel.transform, new Vector2(0, 100));
            Button saveBtn = CreateButton("SaveButton", "SAVE GAME", panel.transform, new Vector2(0, 0));
            Button menuBtn = CreateButton("MenuButton", "MAIN MENU", panel.transform, new Vector2(0, -100));

            // 7. Wire Events
            UnityEventTools.AddPersistentListener(resumeBtn.onClick, pauseMenu.Resume);
            UnityEventTools.AddPersistentListener(saveBtn.onClick, pauseMenu.SaveGame);
            UnityEventTools.AddPersistentListener(menuBtn.onClick, pauseMenu.ReturnToMainMenu);

            // 8. Assign References to PauseMenu
            // Use SerializedObject to set private fields if needed, or make them public for the builder
            SerializedObject so = new SerializedObject(pauseMenu);
            so.FindProperty("pauseRoot").objectReferenceValue = panel;
            so.FindProperty("statusText").objectReferenceValue = statusText;
            so.ApplyModifiedProperties();

            panel.SetActive(false);

            PrefabUtility.SaveAsPrefabAsset(root, GameSystemsPath);
            PrefabUtility.UnloadPrefabContents(root);

            Debug.Log("Step 7 Assets built successfully!");
        }

        private static Button CreateButton(string name, string label, Transform parent, Vector2 pos)
        {
            GameObject btnObj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            btnObj.transform.SetParent(parent, false);
            
            RectTransform rect = btnObj.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(300, 60);
            rect.anchoredPosition = pos;

            Image img = btnObj.GetComponent<Image>();
            img.color = new Color(0.2f, 0.2f, 0.2f, 1f);

            Button btn = btnObj.GetComponent<Button>();
            
            GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            txtObj.transform.SetParent(btnObj.transform, false);
            TextMeshProUGUI txt = txtObj.GetComponent<TextMeshProUGUI>();
            txt.text = label;
            txt.fontSize = 24;
            txt.alignment = TextAlignmentOptions.Center;
            txt.color = Color.white;
            
            RectTransform txtRect = txtObj.GetComponent<RectTransform>();
            txtRect.anchorMin = Vector2.zero;
            txtRect.anchorMax = Vector2.one;
            txtRect.sizeDelta = Vector2.zero;

            return btn;
        }
    }
}
