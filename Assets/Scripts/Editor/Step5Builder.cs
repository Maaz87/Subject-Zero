using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;
using System.Collections.Generic;

public class Step5Builder
{
    [MenuItem("Subject-Zero/Build Step 5 Assets")]
    public static void BuildStep5()
    {
        // 1. Create folder Assets/ScriptableObjects/Tapes and TAPE_01_Sample.asset
        string soFolder = "Assets/ScriptableObjects/Tapes";
        if (!Directory.Exists(soFolder))
        {
            Directory.CreateDirectory(soFolder);
            AssetDatabase.Refresh();
        }

        string tapeAssetPath = soFolder + "/TAPE_01_Sample.asset";
        TapeData tapeData = AssetDatabase.LoadAssetAtPath<TapeData>(tapeAssetPath);
        if (tapeData == null)
        {
            tapeData = ScriptableObject.CreateInstance<TapeData>();
            tapeData.id = "tape_ward_01";
            tapeData.tapeTitle = "Audio Log #04 - Security Override";
            tapeData.audioClip = null;

            tapeData.cues = new List<TapeData.SubtitleCue>
            {
                new TapeData.SubtitleCue { startTime = 0.5f, duration = 3.5f, speaker = "Dr. Aris Thorne", line = "This is Dr. Thorne. Emergency protocol theta is now active." },
                new TapeData.SubtitleCue { startTime = 4.5f, duration = 4.0f, speaker = "Dr. Aris Thorne", line = "If you are hearing this recording, the primary containment block has already fractured." },
                new TapeData.SubtitleCue { startTime = 9.0f, duration = 4.5f, speaker = "Automated Voice", line = "Warning. Radiation levels rising in Sub-Level 2. Seal doors immediately." },
                new TapeData.SubtitleCue { startTime = 14.0f, duration = 4.0f, speaker = "Dr. Aris Thorne", line = "May God forgive what we built down here." }
            };
            tapeData.addToJournal = true;

            AssetDatabase.CreateAsset(tapeData, tapeAssetPath);
            AssetDatabase.SaveAssets();
        }

        // 2. Load Assets/Resources/GameSystems.prefab via PrefabUtility.LoadPrefabContents
        string gameSystemsPath = "Assets/Resources/GameSystems.prefab";
        if (File.Exists(gameSystemsPath))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(gameSystemsPath);
            
            // Check if SubtitleCanvas already exists inside GameSystems
            Transform existingCanvas = root.transform.Find("SubtitleCanvas");
            GameObject canvasObj = existingCanvas != null ? existingCanvas.gameObject : null;
            
            if (canvasObj == null)
            {
                canvasObj = new GameObject("SubtitleCanvas");
                canvasObj.transform.SetParent(root.transform, false);

                Canvas canvas = canvasObj.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 40;

                CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);

                canvasObj.AddComponent<GraphicRaycaster>();

                // Subtitle Panel root
                GameObject panelRoot = new GameObject("SubtitlePanel");
                panelRoot.transform.SetParent(canvasObj.transform, false);
                RectTransform prRt = panelRoot.AddComponent<RectTransform>();
                prRt.anchorMin = new Vector2(0.2f, 0.05f);
                prRt.anchorMax = new Vector2(0.8f, 0.25f);
                prRt.offsetMin = Vector2.zero;
                prRt.offsetMax = Vector2.zero;

                // Background Image
                Image bgImg = panelRoot.AddComponent<Image>();
                bgImg.color = new Color(0, 0, 0, 0.6f);

                // Speaker TMP
                GameObject speakerObj = new GameObject("SpeakerText");
                speakerObj.transform.SetParent(panelRoot.transform, false);
                RectTransform speakerRt = speakerObj.AddComponent<RectTransform>();
                speakerRt.anchorMin = new Vector2(0.05f, 0.6f);
                speakerRt.anchorMax = new Vector2(0.95f, 0.9f);
                speakerRt.offsetMin = Vector2.zero;
                speakerRt.offsetMax = Vector2.zero;
                TextMeshProUGUI speakerTmp = speakerObj.AddComponent<TextMeshProUGUI>();
                speakerTmp.fontSize = 20;
                speakerTmp.fontStyle = FontStyles.Bold;
                speakerTmp.color = new Color(1f, 0.85f, 0.4f, 1f);
                speakerTmp.alignment = TextAlignmentOptions.Bottom;

                // Subtitle Line TMP
                GameObject lineObj = new GameObject("SubtitleText");
                lineObj.transform.SetParent(panelRoot.transform, false);
                RectTransform lineRt = lineObj.AddComponent<RectTransform>();
                lineRt.anchorMin = new Vector2(0.05f, 0.1f);
                lineRt.anchorMax = new Vector2(0.95f, 0.65f);
                lineRt.offsetMin = Vector2.zero;
                lineRt.offsetMax = Vector2.zero;
                TextMeshProUGUI lineTmp = lineObj.AddComponent<TextMeshProUGUI>();
                lineTmp.fontSize = 22;
                lineTmp.color = Color.white;
                lineTmp.alignment = TextAlignmentOptions.Top;
                lineTmp.textWrappingMode = TextWrappingModes.Normal;

                // Ensure AudioSource on root
                AudioSource audioSource = root.GetComponent<AudioSource>();
                if (audioSource == null) audioSource = root.AddComponent<AudioSource>();

                // Attach SubtitleDisplay
                SubtitleDisplay subtitleDisplay = canvasObj.GetComponent<SubtitleDisplay>();
                if (subtitleDisplay == null) subtitleDisplay = canvasObj.AddComponent<SubtitleDisplay>();

                subtitleDisplay.subtitlePanel = panelRoot;
                subtitleDisplay.speakerText = speakerTmp;
                subtitleDisplay.subtitleText = lineTmp;
                subtitleDisplay.audioSource = audioSource;
            }

            PrefabUtility.SaveAsPrefabAsset(root, gameSystemsPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // 3. Create Assets/Prefabs/Interactables/PF_Tape_Base.prefab
        string interactablesFolder = "Assets/Prefabs/Interactables";
        if (!Directory.Exists(interactablesFolder))
        {
            Directory.CreateDirectory(interactablesFolder);
            AssetDatabase.Refresh();
        }

        string tapePrefabPath = interactablesFolder + "/PF_Tape_Base.prefab";
        GameObject tapeObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        tapeObj.name = "PF_Tape_Base";
        tapeObj.transform.localScale = new Vector3(0.3f, 0.05f, 0.3f);

        BoxCollider bc = tapeObj.GetComponent<BoxCollider>();
        if (bc == null) tapeObj.AddComponent<BoxCollider>();

        TapeInteractable tapeInteractable = tapeObj.GetComponent<TapeInteractable>();
        if (tapeInteractable == null) tapeInteractable = tapeObj.AddComponent<TapeInteractable>();
        tapeInteractable.tapeData = tapeData;

        PrefabUtility.SaveAsPrefabAsset(tapeObj, tapePrefabPath);
        Object.DestroyImmediate(tapeObj);

        // 4. Place tape in Assets/Scenes/Test_Phase1.unity if loaded or load it
        string scenePath = "Assets/Scenes/Test_Phase1.unity";
        if (File.Exists(scenePath))
        {
            Scene testScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            
            GameObject tapePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(tapePrefabPath);
            if (tapePrefab != null)
            {
                // Check if already placed
                bool alreadyPlaced = false;
                foreach (var rootObj in testScene.GetRootGameObjects())
                {
                    if (rootObj.name.Contains("PF_Tape_Base")) { alreadyPlaced = true; break; }
                }

                if (!alreadyPlaced)
                {
                    GameObject tapeInstance = (GameObject)PrefabUtility.InstantiatePrefab(tapePrefab);
                    tapeInstance.transform.position = new Vector3(0.5f, 1f, 2.0f);
                }
            }

            EditorSceneManager.SaveScene(testScene, scenePath);
        }

        AssetDatabase.Refresh();

        Debug.Log("Step 5 Assets and Test_Phase1 scene built successfully!");
    }
}
