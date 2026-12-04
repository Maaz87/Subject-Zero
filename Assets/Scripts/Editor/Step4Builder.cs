using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

public class Step4Builder
{
    [MenuItem("Subject-Zero/Build Step 4 Assets")]
    public static void BuildStep4()
    {
        // 1. Create folder Assets/ScriptableObjects/Documents and DOC_01_Sample.asset
        string soFolder = "Assets/ScriptableObjects/Documents";
        if (!Directory.Exists(soFolder))
        {
            Directory.CreateDirectory(soFolder);
            AssetDatabase.Refresh();
        }

        string docAssetPath = soFolder + "/DOC_01_Sample.asset";
        DocumentData docData = AssetDatabase.LoadAssetAtPath<DocumentData>(docAssetPath);
        if (docData == null)
        {
            docData = ScriptableObject.CreateInstance<DocumentData>();
            docData.id = "doc_ward_log_01";
            docData.title = "Patient Log #304 - Dr. Aris Thorne";
            docData.body = "Subject shows severe resistance to the experimental acoustics.\n\n" +
                           "At 0230 hours, whispering reported in Ward B, despite absolute acoustic isolation. The frequency matches the anomaly recorded during the collapse.\n\n" +
                           "We must increase the suppressor voltage before the next cycle. If the containment breaches again, protocol dictates immediate sealing of the lower levels.";
            AssetDatabase.CreateAsset(docData, docAssetPath);
            AssetDatabase.SaveAssets();
        }

        // 2. Load Assets/Resources/GameSystems.prefab via PrefabUtility.LoadPrefabContents
        string gameSystemsPath = "Assets/Resources/GameSystems.prefab";
        if (File.Exists(gameSystemsPath))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(gameSystemsPath);
            
            // Check if ReaderCanvas already exists inside GameSystems
            Transform existingCanvas = root.transform.Find("ReaderCanvas");
            GameObject canvasObj = existingCanvas != null ? existingCanvas.gameObject : null;
            
            if (canvasObj == null)
            {
                canvasObj = new GameObject("ReaderCanvas");
                canvasObj.transform.SetParent(root.transform, false);

                Canvas canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 50;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);

                canvasObj.AddComponent<GraphicRaycaster>();

                // Panel root (dark backdrop + paper panel)
                GameObject panelRoot = new GameObject("PanelRoot");
                panelRoot.transform.SetParent(canvasObj.transform, false);
                RectTransform prRt = panelRoot.AddComponent<RectTransform>();
                prRt.anchorMin = Vector2.zero;
                prRt.anchorMax = Vector2.one;
                prRt.offsetMin = Vector2.zero;
                prRt.offsetMax = Vector2.zero;

                // Dark backdrop Image
                GameObject backdrop = new GameObject("Backdrop");
                backdrop.transform.SetParent(panelRoot.transform, false);
                RectTransform bdRt = backdrop.AddComponent<RectTransform>();
                bdRt.anchorMin = Vector2.zero;
                bdRt.anchorMax = Vector2.one;
                bdRt.offsetMin = Vector2.zero;
                bdRt.offsetMax = Vector2.zero;
                Image bdImg = backdrop.AddComponent<Image>();
                bdImg.color = new Color(0, 0, 0, 0.75f);

                // Aged paper panel
                GameObject paper = new GameObject("AgedPaperPanel");
                paper.transform.SetParent(panelRoot.transform, false);
                RectTransform paperRt = paper.AddComponent<RectTransform>();
                paperRt.anchorMin = new Vector2(0.5f, 0.5f);
                paperRt.anchorMax = new Vector2(0.5f, 0.5f);
                paperRt.sizeDelta = new Vector2(800, 700);
                paperRt.anchoredPosition = Vector2.zero;
                Image paperImg = paper.AddComponent<Image>();
                paperImg.color = new Color(0.92f, 0.88f, 0.78f, 1f); // aged paper tone

                // Title TMP
                GameObject titleObj = new GameObject("TitleText");
                titleObj.transform.SetParent(paper.transform, false);
                RectTransform titleRt = titleObj.AddComponent<RectTransform>();
                titleRt.anchorMin = new Vector2(0.1f, 0.8f);
                titleRt.anchorMax = new Vector2(0.9f, 0.95f);
                titleRt.offsetMin = Vector2.zero;
                titleRt.offsetMax = Vector2.zero;
                TextMeshProUGUI titleTmp = titleObj.AddComponent<TextMeshProUGUI>();
                titleTmp.fontSize = 28;
                titleTmp.fontStyle = FontStyles.Bold;
                titleTmp.color = new Color(0.15f, 0.12f, 0.1f, 1f);
                titleTmp.alignment = TextAlignmentOptions.Center;

                // Body TMP
                GameObject bodyObj = new GameObject("BodyText");
                bodyObj.transform.SetParent(paper.transform, false);
                RectTransform bodyRt = bodyObj.AddComponent<RectTransform>();
                bodyRt.anchorMin = new Vector2(0.1f, 0.2f);
                bodyRt.anchorMax = new Vector2(0.9f, 0.78f);
                bodyRt.offsetMin = Vector2.zero;
                bodyRt.offsetMax = Vector2.zero;
                TextMeshProUGUI bodyTmp = bodyObj.AddComponent<TextMeshProUGUI>();
                bodyTmp.fontSize = 20;
                bodyTmp.color = new Color(0.2f, 0.18f, 0.15f, 1f);
                bodyTmp.alignment = TextAlignmentOptions.TopLeft;
                bodyTmp.enableWordWrapping = true;

                // Prompt TMP
                GameObject promptObj = new GameObject("PromptText");
                promptObj.transform.SetParent(paper.transform, false);
                RectTransform promptRt = promptObj.AddComponent<RectTransform>();
                promptRt.anchorMin = new Vector2(0.1f, 0.05f);
                promptRt.anchorMax = new Vector2(0.9f, 0.18f);
                promptRt.offsetMin = Vector2.zero;
                promptRt.offsetMax = Vector2.zero;
                TextMeshProUGUI promptTmp = promptObj.AddComponent<TextMeshProUGUI>();
                promptTmp.fontSize = 18;
                promptTmp.fontStyle = FontStyles.Italic;
                promptTmp.color = new Color(0.3f, 0.28f, 0.25f, 1f);
                promptTmp.alignment = TextAlignmentOptions.Center;
                promptTmp.text = "[E] Close";

                // Attach ReaderPanel
                ReaderPanel readerPanel = canvasObj.GetComponent<ReaderPanel>();
                if (readerPanel == null) readerPanel = canvasObj.AddComponent<ReaderPanel>();

                readerPanel.panelRoot = panelRoot;
                readerPanel.titleText = titleTmp;
                readerPanel.bodyText = bodyTmp;
                readerPanel.promptText = promptTmp;
            }

            PrefabUtility.SaveAsPrefabAsset(root, gameSystemsPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 3. Create Assets/Prefabs/Interactables/PF_Document_Base.prefab
        string interactablesFolder = "Assets/Prefabs/Interactables";
        if (!Directory.Exists(interactablesFolder))
        {
            Directory.CreateDirectory(interactablesFolder);
            AssetDatabase.Refresh();
        }

        string docPrefabPath = interactablesFolder + "/PF_Document_Base.prefab";
        GameObject docObj = GameObject.CreatePrimitive(PrimitiveType.Cube);
        docObj.name = "PF_Document_Base";
        docObj.transform.localScale = new Vector3(0.3f, 0.02f, 0.4f);

        BoxCollider bc = docObj.GetComponent<BoxCollider>();
        if (bc == null) docObj.AddComponent<BoxCollider>();

        DocumentInteractable docInteractable = docObj.GetComponent<DocumentInteractable>();
        if (docInteractable == null) docInteractable = docObj.AddComponent<DocumentInteractable>();
        docInteractable.documentData = docData;

        PrefabUtility.SaveAsPrefabAsset(docObj, docPrefabPath);
        Object.DestroyImmediate(docObj);

        // 4. Create Assets/Scenes/Test_Phase1.unity
        string scenesFolder = "Assets/Scenes";
        if (!Directory.Exists(scenesFolder))
        {
            Directory.CreateDirectory(scenesFolder);
        }

        Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        
        // Directional Light
        GameObject lightObj = new GameObject("Directional Light");
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Floor Plane
        GameObject plane = GameObject.CreatePrimitive(PrimitiveType.Plane);
        plane.name = "Floor";
        plane.transform.position = Vector3.zero;
        plane.transform.localScale = new Vector3(5f, 1f, 5f);

        // Instantiate GameSystems prefab into scene
        GameObject gameSystemsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/GameSystems.prefab");
        if (gameSystemsPrefab != null)
        {
            PrefabUtility.InstantiatePrefab(gameSystemsPrefab);
        }

        // Instantiate Player prefab
        GameObject playerPrefab = null;
        string[] playerGuids = AssetDatabase.FindAssets("Player t:Prefab", new[] { "Assets/Prefabs" });
        if (playerGuids.Length > 0)
        {
            string path = AssetDatabase.GUIDToAssetPath(playerGuids[0]);
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        if (playerPrefab != null)
        {
            GameObject playerInstance = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            playerInstance.transform.position = new Vector3(0f, 1f, -2f);
        }
        else
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "Player_Fallback";
            capsule.transform.position = new Vector3(0f, 1f, -2f);
        }

        // Instantiate PF_Document_Base in front of player
        GameObject docPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(docPrefabPath);
        if (docPrefab != null)
        {
            GameObject docInstance = (GameObject)PrefabUtility.InstantiatePrefab(docPrefab);
            docInstance.transform.position = new Vector3(0f, 1f, 1.5f);
        }

        EditorSceneManager.SaveScene(testScene, "Assets/Scenes/Test_Phase1.unity");
        AssetDatabase.Refresh();

        Debug.Log("Step 4 Assets and Test_Phase1 scene built successfully!");
    }
}
