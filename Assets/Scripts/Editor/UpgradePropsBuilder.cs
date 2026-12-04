#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

public class UpgradePropsBuilder
{
    [MenuItem("Subject-Zero/Upgrade Base Props")]
    public static void UpgradeBaseProps()
    {
        UpgradeDocument();
        UpgradeTape();
        UpgradeHidingSpot();
        Debug.Log("Base props upgraded successfully!");
    }

    private static Material CreateURPMaterial(Color color, float smoothness = 0.5f, bool isEmissive = false, Color? emissiveColor = null)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        else if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);

        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);
        else if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", smoothness);

        if (isEmissive)
        {
            mat.EnableKeyword("_EMISSION");
            Color emit = emissiveColor ?? color;
            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", emit * 2f);
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
        }
        return mat;
    }

    private static void ClearRootChildren(GameObject root)
    {
        for (int i = root.transform.childCount - 1; i >= 0; i--)
        {
            Object.DestroyImmediate(root.transform.GetChild(i).gameObject);
        }
        var mf = root.GetComponent<MeshFilter>();
        if (mf != null) Object.DestroyImmediate(mf);
        var mr = root.GetComponent<MeshRenderer>();
        if (mr != null) Object.DestroyImmediate(mr);
    }

    private static void UpgradeDocument()
    {
        string path = "Assets/Prefabs/Interactables/PF_Document_Base.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null)
        {
            Debug.LogError("Failed to load prefab at " + path);
            return;
        }

        ClearRootChildren(root);

        // Clipboard backing: 0.31 x 0.01 x 0.40, dark brown
        GameObject backing = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backing.name = "ClipboardBacking";
        backing.transform.SetParent(root.transform, false);
        backing.transform.localPosition = new Vector3(0, 0, 0);
        backing.transform.localScale = new Vector3(0.31f, 0.01f, 0.40f);
        Object.DestroyImmediate(backing.GetComponent<Collider>());
        backing.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.25f, 0.15f, 0.08f), 0.3f);

        // Paper sheet: 0.28 x 0.005 x 0.36, off-white
        GameObject paper = GameObject.CreatePrimitive(PrimitiveType.Cube);
        paper.name = "PaperSheet";
        paper.transform.SetParent(root.transform, false);
        paper.transform.localPosition = new Vector3(0, 0.007f, 0);
        paper.transform.localScale = new Vector3(0.28f, 0.005f, 0.36f);
        Object.DestroyImmediate(paper.GetComponent<Collider>());
        paper.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.95f, 0.94f, 0.90f), 0.1f);

        // Metallic clip at top
        GameObject clip = GameObject.CreatePrimitive(PrimitiveType.Cube);
        clip.name = "ClipboardClip";
        clip.transform.SetParent(root.transform, false);
        clip.transform.localPosition = new Vector3(0, 0.015f, 0.16f);
        clip.transform.localScale = new Vector3(0.12f, 0.015f, 0.05f);
        Object.DestroyImmediate(clip.GetComponent<Collider>());
        clip.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.7f, 0.7f, 0.75f), 0.8f);

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("Upgraded PF_Document_Base successfully.");
    }

    private static void UpgradeTape()
    {
        string path = "Assets/Prefabs/Interactables/PF_Tape_Base.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null)
        {
            Debug.LogError("Failed to load prefab at " + path);
            return;
        }

        ClearRootChildren(root);

        // Recorder body: 0.38 x 0.10 x 0.26, dark metallic grey
        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
        body.name = "RecorderBody";
        body.transform.SetParent(root.transform, false);
        body.transform.localPosition = new Vector3(0, 0.05f, 0);
        body.transform.localScale = new Vector3(0.38f, 0.10f, 0.26f);
        Object.DestroyImmediate(body.GetComponent<Collider>());
        body.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.2f, 0.22f, 0.25f), 0.6f);

        // Left tape reel
        GameObject leftReel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        leftReel.name = "LeftReel";
        leftReel.transform.SetParent(root.transform, false);
        leftReel.transform.localPosition = new Vector3(-0.08f, 0.105f, 0.02f);
        leftReel.transform.localScale = new Vector3(0.08f, 0.01f, 0.08f);
        Object.DestroyImmediate(leftReel.GetComponent<Collider>());
        leftReel.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.1f, 0.1f, 0.1f), 0.4f);

        // Right tape reel
        GameObject rightReel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        rightReel.name = "RightReel";
        rightReel.transform.SetParent(root.transform, false);
        rightReel.transform.localPosition = new Vector3(0.08f, 0.105f, 0.02f);
        rightReel.transform.localScale = new Vector3(0.08f, 0.01f, 0.08f);
        Object.DestroyImmediate(rightReel.GetComponent<Collider>());
        rightReel.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.1f, 0.1f, 0.1f), 0.4f);

        // Emissive green indicator light
        GameObject lightObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        lightObj.name = "IndicatorLight";
        lightObj.transform.SetParent(root.transform, false);
        lightObj.transform.localPosition = new Vector3(0.15f, 0.105f, -0.08f);
        lightObj.transform.localScale = new Vector3(0.025f, 0.025f, 0.025f);
        Object.DestroyImmediate(lightObj.GetComponent<Collider>());
        lightObj.GetComponent<Renderer>().sharedMaterial = CreateURPMaterial(new Color(0.1f, 0.9f, 0.2f), 0.9f, true, new Color(0.1f, 1f, 0.2f));

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("Upgraded PF_Tape_Base successfully.");
    }

    private static void UpgradeHidingSpot()
    {
        string path = "Assets/Prefabs/Interactables/PF_HidingSpot_Base.prefab";
        GameObject root = PrefabUtility.LoadPrefabContents(path);
        if (root == null)
        {
            Debug.LogError("Failed to load prefab at " + path);
            return;
        }

        ClearRootChildren(root);

        Material metalMat = CreateURPMaterial(new Color(0.3f, 0.32f, 0.35f), 0.5f);

        // Back wall
        GameObject backWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        backWall.name = "BackWall";
        backWall.transform.SetParent(root.transform, false);
        backWall.transform.localPosition = new Vector3(0, 1.0f, 0.5f);
        backWall.transform.localScale = new Vector3(1.0f, 2.0f, 0.1f);
        Object.DestroyImmediate(backWall.GetComponent<Collider>());
        backWall.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Left wall
        GameObject leftWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        leftWall.name = "LeftWall";
        leftWall.transform.SetParent(root.transform, false);
        leftWall.transform.localPosition = new Vector3(-0.5f, 1.0f, 0);
        leftWall.transform.localScale = new Vector3(0.1f, 2.0f, 1.0f);
        Object.DestroyImmediate(leftWall.GetComponent<Collider>());
        leftWall.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Right wall
        GameObject rightWall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        rightWall.name = "RightWall";
        rightWall.transform.SetParent(root.transform, false);
        rightWall.transform.localPosition = new Vector3(0.5f, 1.0f, 0);
        rightWall.transform.localScale = new Vector3(0.1f, 2.0f, 1.0f);
        Object.DestroyImmediate(rightWall.GetComponent<Collider>());
        rightWall.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Top roof
        GameObject topRoof = GameObject.CreatePrimitive(PrimitiveType.Cube);
        topRoof.name = "TopRoof";
        topRoof.transform.SetParent(root.transform, false);
        topRoof.transform.localPosition = new Vector3(0, 2.05f, 0);
        topRoof.transform.localScale = new Vector3(1.0f, 0.1f, 1.0f);
        Object.DestroyImmediate(topRoof.GetComponent<Collider>());
        topRoof.GetComponent<Renderer>().sharedMaterial = new Material(metalMat);

        // Door left slat
        GameObject doorLeft = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorLeft.name = "DoorLeft";
        doorLeft.transform.SetParent(root.transform, false);
        doorLeft.transform.localPosition = new Vector3(-0.35f, 1.0f, -0.5f);
        doorLeft.transform.localScale = new Vector3(0.3f, 2.0f, 0.05f);
        Object.DestroyImmediate(doorLeft.GetComponent<Collider>());
        doorLeft.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Door right slat
        GameObject doorRight = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorRight.name = "DoorRight";
        doorRight.transform.SetParent(root.transform, false);
        doorRight.transform.localPosition = new Vector3(0.35f, 1.0f, -0.5f);
        doorRight.transform.localScale = new Vector3(0.3f, 2.0f, 0.05f);
        Object.DestroyImmediate(doorRight.GetComponent<Collider>());
        doorRight.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Door top lintel
        GameObject doorTop = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorTop.name = "DoorTop";
        doorTop.transform.SetParent(root.transform, false);
        doorTop.transform.localPosition = new Vector3(0, 1.7f, -0.5f);
        doorTop.transform.localScale = new Vector3(0.4f, 0.6f, 0.05f);
        Object.DestroyImmediate(doorTop.GetComponent<Collider>());
        doorTop.GetComponent<Renderer>().sharedMaterial = metalMat;

        // Door bottom sill
        GameObject doorBottom = GameObject.CreatePrimitive(PrimitiveType.Cube);
        doorBottom.name = "DoorBottom";
        doorBottom.transform.SetParent(root.transform, false);
        doorBottom.transform.localPosition = new Vector3(0, 0.3f, -0.5f);
        doorBottom.transform.localScale = new Vector3(0.4f, 0.6f, 0.05f);
        Object.DestroyImmediate(doorBottom.GetComponent<Collider>());
        doorBottom.GetComponent<Renderer>().sharedMaterial = metalMat;

        PrefabUtility.SaveAsPrefabAsset(root, path);
        PrefabUtility.UnloadPrefabContents(root);
        Debug.Log("Upgraded PF_HidingSpot_Base successfully.");
    }
}
#endif
