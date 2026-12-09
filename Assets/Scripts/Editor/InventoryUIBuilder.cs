#if UNITY_EDITOR
// (HUD builder added 9 Dec)
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Editor-only. Menu: Tools > Hollowmere > Build Inventory UI
// Builds InventoryCanvas (Canvas, Panels, TextMeshPro texts and a Close Button with OnClick)
// inside Assets/Resources/GameSystems.prefab, so it exists in every scene.
// Running it again rebuilds it (the old InventoryCanvas is removed first).
// After building you can restyle everything by hand: open the GameSystems prefab
// and select InventoryCanvas in its Hierarchy.
public static class InventoryUIBuilder
{
    const string PrefabPath = "Assets/Resources/GameSystems.prefab";
    const int SlotCount = 6;

    static readonly Color PanelDark = new Color(0f, 0f, 0f, 0.88f);
    static readonly Color SlotColor = new Color(0.12f, 0.12f, 0.11f, 0.95f);
    static readonly Color TextMain = new Color(0.86f, 0.83f, 0.74f);
    static readonly Color TextDim = new Color(0.55f, 0.53f, 0.47f);

    // Menu: Tools > Hollowmere > Build HUD
    // Builds HUDCanvas inside the GameSystems prefab: crosshair Image, prompt TextMeshPro,
    // battery bar (4 Images + count text) and a hint text. HUDPanel only reads values into them.
    [MenuItem("Tools/Hollowmere/Build HUD")]
    static void BuildHud()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform old = prefabRoot.transform.Find("HUDCanvas");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            GameObject canvasGo = new GameObject("HUDCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(prefabRoot.transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;   // below the reader, inventory and pause menu
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            HUDPanel hud = canvasGo.AddComponent<HUDPanel>();

            // Crosshair: a small dot in the middle
            GameObject dot = new GameObject("Crosshair", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(canvasGo.transform, false);
            RectTransform drt = dot.GetComponent<RectTransform>();
            drt.anchorMin = drt.anchorMax = new Vector2(0.5f, 0.5f);
            drt.sizeDelta = new Vector2(6f, 6f);
            hud.crosshair = dot.GetComponent<Image>();
            hud.crosshair.color = new Color(1f, 1f, 1f, 0.6f);
            hud.crosshair.raycastTarget = false;

            hud.promptText = Text(canvasGo.transform, "PromptText", "", 30, TextMain, TextAlignmentOptions.Center,
                                  new Vector2(0.3f, 0.40f), new Vector2(0.7f, 0.46f));

            // Battery bar, bottom-left
            GameObject group = new GameObject("BatteryGroup", typeof(RectTransform));
            group.transform.SetParent(canvasGo.transform, false);
            Stretch(group.GetComponent<RectTransform>(), new Vector2(0.02f, 0.03f), new Vector2(0.2f, 0.07f));
            hud.batterySegments = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                GameObject seg = Panel(group.transform, "Segment_" + (i + 1), Color.white,
                                       new Vector2(i * 0.17f, 0.25f), new Vector2(i * 0.17f + 0.14f, 0.75f));
                hud.batterySegments[i] = seg.GetComponent<Image>();
                hud.batterySegments[i].raycastTarget = false;
            }
            hud.batteryCountText = Text(group.transform, "BatteryCount", "x0", 28, TextMain, TextAlignmentOptions.Left,
                                        new Vector2(0.7f, 0f), new Vector2(1f, 1f));
            hud.batteryGroup = group;

            hud.messageText = Text(canvasGo.transform, "FlashlightHint", "", 28, TextMain, TextAlignmentOptions.Center,
                                   new Vector2(0.3f, 0.1f), new Vector2(0.7f, 0.15f));

            hud.noticeText = Text(canvasGo.transform, "CheckpointNotice", "", 30, TextMain, TextAlignmentOptions.Right,
                                  new Vector2(0.7f, 0.9f), new Vector2(0.97f, 0.96f));

            group.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            Debug.Log("Build HUD: HUDCanvas built inside " + PrefabPath + ". Press Play.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    [MenuItem("Tools/Hollowmere/Build Inventory UI")]
    static void Build()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            Transform old = prefabRoot.transform.Find("InventoryCanvas");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            // Canvas
            GameObject canvasGo = new GameObject("InventoryCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(prefabRoot.transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 40;
            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            InventoryPanel inv = canvasGo.AddComponent<InventoryPanel>();

            // Toast (always active, bottom-left)
            inv.toastText = Text(canvasGo.transform, "PickupToast", "", 26, TextMain, TextAlignmentOptions.BottomLeft,
                                 new Vector2(0.02f, 0.04f), new Vector2(0.5f, 0.12f));

            // Root panel (hidden until I is pressed)
            GameObject root = Panel(canvasGo.transform, "InventoryRoot", PanelDark, Vector2.zero, Vector2.one);
            inv.root = root;

            Text(root.transform, "Header", "INVENTORY", 48, TextMain, TextAlignmentOptions.Left,
                 new Vector2(0.08f, 0.85f), new Vector2(0.6f, 0.95f)).fontStyle = FontStyles.Bold;
            Text(root.transform, "ItemsTitle", "ITEMS", 28, TextDim, TextAlignmentOptions.Left,
                 new Vector2(0.08f, 0.77f), new Vector2(0.5f, 0.83f));

            // Item slots: 3 x 2 grid on the left
            inv.slotNames = new TextMeshProUGUI[SlotCount];
            inv.slotDetails = new TextMeshProUGUI[SlotCount];
            for (int i = 0; i < SlotCount; i++)
            {
                int col = i % 3, row = i / 3;
                float x0 = 0.08f + col * 0.14f, y1 = 0.76f - row * 0.2f;
                GameObject slot = Panel(root.transform, "Slot_" + (i + 1), SlotColor,
                                        new Vector2(x0, y1 - 0.18f), new Vector2(x0 + 0.13f, y1));
                Outline o = slot.AddComponent<Outline>();
                o.effectColor = new Color(0.35f, 0.33f, 0.28f, 1f);
                o.effectDistance = new Vector2(2f, -2f);
                inv.slotNames[i] = Text(slot.transform, "Name", "", 26, TextMain, TextAlignmentOptions.Center,
                                        new Vector2(0.05f, 0.4f), new Vector2(0.95f, 0.8f));
                inv.slotDetails[i] = Text(slot.transform, "Detail", "", 18, TextDim, TextAlignmentOptions.Center,
                                          new Vector2(0.05f, 0.1f), new Vector2(0.95f, 0.4f));
            }

            // Documents on the right
            Text(root.transform, "DocumentsTitle", "DOCUMENTS", 28, TextDim, TextAlignmentOptions.Left,
                 new Vector2(0.56f, 0.77f), new Vector2(0.92f, 0.83f));
            GameObject docsPanel = Panel(root.transform, "DocumentsPanel", SlotColor, new Vector2(0.56f, 0.2f), new Vector2(0.92f, 0.76f));
            inv.documentsText = Text(docsPanel.transform, "DocumentsList", "", 26, TextMain, TextAlignmentOptions.TopLeft,
                                     new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.95f));

            Text(root.transform, "Hint", "[W] [S] choose document     [E] read     [I] close", 22, TextDim, TextAlignmentOptions.Left,
                 new Vector2(0.08f, 0.06f), new Vector2(0.7f, 0.12f));

            // Close button with OnClick -> InventoryPanel.Close
            GameObject btnGo = Panel(root.transform, "CloseButton", SlotColor, new Vector2(0.82f, 0.05f), new Vector2(0.92f, 0.12f));
            Button btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = btnGo.GetComponent<Image>();
            Text(btnGo.transform, "Label", "Close", 26, TextMain, TextAlignmentOptions.Center, Vector2.zero, Vector2.one);
            UnityEventTools.AddPersistentListener(btn.onClick, new UnityAction(inv.Close));

            root.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            Debug.Log("InventoryUIBuilder: InventoryCanvas built inside " + PrefabPath + ". Press Play and press I.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    // Menu: Tools > Hollowmere > Restyle Reader Panel
    // Makes the document reader look like an aged sheet of paper: a tall page in the middle,
    // a real paper texture (ambientCG Paper005, CC0), bigger dark-ink text, a darker backdrop,
    // and the "[E] Close" hint under the page. It only changes looks: the ReaderPanel script
    // and its references are untouched. Run it again any time; it gives the same result.
    [MenuItem("Tools/Hollowmere/Restyle Reader Panel")]
    static void RestyleReader()
    {
        GameObject prefabRoot = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            ReaderPanel reader = prefabRoot.GetComponentInChildren<ReaderPanel>(true);
            if (reader == null || reader.panelRoot == null || reader.bodyText == null)
            {
                Debug.LogError("RestyleReader: ReaderPanel or its references not found in " + PrefabPath);
                return;
            }

            // Darker backdrop
            Transform backdrop = reader.panelRoot.transform.Find("Backdrop");
            if (backdrop != null && backdrop.GetComponent<Image>() != null)
                backdrop.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);

            // The page: tall portrait sheet, slightly tilted, with a paper texture
            Transform page = reader.bodyText.transform.parent;   // AgedPaperPanel
            RectTransform pageRt = page.GetComponent<RectTransform>();
            pageRt.anchorMin = new Vector2(0.5f, 0.5f);
            pageRt.anchorMax = new Vector2(0.5f, 0.5f);
            pageRt.sizeDelta = new Vector2(720f, 920f);
            pageRt.anchoredPosition = new Vector2(0f, 20f);
            pageRt.localRotation = Quaternion.Euler(0f, 0f, -1.2f);

            Image pageImage = page.GetComponent<Image>();
            if (pageImage != null) pageImage.color = new Color(0.86f, 0.80f, 0.66f, 1f);

            Transform oldTex = page.Find("PaperTexture");
            if (oldTex != null) Object.DestroyImmediate(oldTex.gameObject);
            Texture2D paper = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/Paper005_1K-JPG/Paper005_1K-JPG_Color.jpg");
            if (paper != null)
            {
                GameObject texGo = new GameObject("PaperTexture", typeof(RectTransform), typeof(RawImage));
                texGo.transform.SetParent(page, false);
                texGo.transform.SetSiblingIndex(0);              // behind the text
                Stretch(texGo.GetComponent<RectTransform>(), Vector2.zero, Vector2.one);
                RawImage ri = texGo.GetComponent<RawImage>();
                ri.texture = paper;
                ri.color = new Color(0.95f, 0.88f, 0.72f, 1f); // yellowed
                ri.raycastTarget = false;
            }

            // Text: dark ink, bigger, typed-document layout
            Color ink = new Color(0.13f, 0.11f, 0.09f, 1f);
            if (reader.titleText != null)
            {
                Stretch(reader.titleText.rectTransform, new Vector2(0.09f, 0.86f), new Vector2(0.91f, 0.95f));
                reader.titleText.fontSize = 34;
                reader.titleText.fontStyle = FontStyles.Bold | FontStyles.UpperCase | FontStyles.Underline;
                reader.titleText.color = ink;
                reader.titleText.alignment = TextAlignmentOptions.Center;
            }
            Stretch(reader.bodyText.rectTransform, new Vector2(0.09f, 0.08f), new Vector2(0.91f, 0.84f));
            reader.bodyText.fontSize = 28;
            reader.bodyText.color = ink;
            reader.bodyText.alignment = TextAlignmentOptions.TopLeft;
            reader.bodyText.lineSpacing = 12f;

            // "[E] Close" moves under the page, light text on the dark backdrop
            if (reader.promptText != null)
            {
                reader.promptText.transform.SetParent(reader.panelRoot.transform, false);
                reader.promptText.rectTransform.localRotation = Quaternion.identity;
                Stretch(reader.promptText.rectTransform, new Vector2(0.3f, 0.01f), new Vector2(0.7f, 0.05f));
                reader.promptText.fontSize = 24;
                reader.promptText.color = new Color(0.8f, 0.78f, 0.7f, 1f);
                reader.promptText.alignment = TextAlignmentOptions.Center;
            }

            // Resident Evil style header above the page
            Transform oldHeader = reader.panelRoot.transform.Find("FileHeader");
            if (oldHeader != null) Object.DestroyImmediate(oldHeader.gameObject);
            TextMeshProUGUI header = Text(reader.panelRoot.transform, "FileHeader", "RECOVERED DOCUMENT", 22,
                                          new Color(0.6f, 0.58f, 0.5f, 1f), TextAlignmentOptions.Center,
                                          new Vector2(0.3f, 0.955f), new Vector2(0.7f, 0.995f));
            header.characterSpacing = 12f;

            PrefabUtility.SaveAsPrefabAsset(prefabRoot, PrefabPath);
            Debug.Log("RestyleReader: reader panel restyled in " + PrefabPath + ". Press Play and read a document.");
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(prefabRoot);
        }
    }

    static GameObject Panel(Transform parent, string name, Color color, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
        go.GetComponent<Image>().color = color;
        return go;
    }

    static TextMeshProUGUI Text(Transform parent, string name, string text, float size, Color color,
                                TextAlignmentOptions align, Vector2 anchorMin, Vector2 anchorMax)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        Stretch(go.GetComponent<RectTransform>(), anchorMin, anchorMax);
        TextMeshProUGUI t = go.GetComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        return t;
    }

    static void Stretch(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax)
    {
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
#endif
