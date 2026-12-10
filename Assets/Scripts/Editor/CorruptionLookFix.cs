#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Editor-only. Menu: Tools > Hollowmere > Fix Corruption Look
// Why corruption "did nothing": the value did rise (C-1 +15, C-3 +25, the consent form +25, the fuse +25),
// but CorruptionManager's "Corruption Volume" slot in GameSystems was empty, so nothing on screen changed.
// Also the profile was almost the same as the normal HorrorLook (saturation -35, vignette 0.7), so even
// linked it was hard to see.
// This tool:
//  1. links GameSystems > CorruptionVolume into CorruptionManager > Corruption Volume, Max Volume Weight 1
//  2. makes the CorruptionVolume Profile clearly visible as it grows: drained, sickly colour, dark red
//     vignette, chromatic aberration, heavier film grain, slight lens warp.
// Everything stays editable in the Inspector afterwards (select the profile asset to tweak it).
public static class CorruptionLookFix
{
    const string PrefabPath = "Assets/Resources/GameSystems.prefab";
    const string ProfilePath = "Assets/Scenes/Level_Demo/CorruptionVolume Profile.asset";

    [MenuItem("Tools/Hollowmere/Fix Corruption Look")]
    static void Run()
    {
        // 1. link the Volume
        GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            CorruptionManager cm = root.GetComponentInChildren<CorruptionManager>(true);
            Transform volT = root.transform.Find("CorruptionVolume");
            Volume vol = volT != null ? volT.GetComponent<Volume>() : null;
            if (vol == null) foreach (Volume v in root.GetComponentsInChildren<Volume>(true)) if (v.name.Contains("Corruption")) vol = v;
            if (cm == null || vol == null) { Debug.LogError("Fix Corruption Look: CorruptionManager or CorruptionVolume not found in GameSystems."); return; }
            cm.corruptionVolume = vol;
            cm.maxVolumeWeight = 1f;
            vol.isGlobal = true;
            vol.priority = 50;     // above the normal HorrorLook volume
            vol.weight = 0f;       // CorruptionManager drives it
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }

        // 2. a profile you can actually see
        VolumeProfile p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
        if (p == null) { Debug.LogError("Fix Corruption Look: profile not found at " + ProfilePath); return; }
        Undo.RecordObject(p, "Corruption look");

        ColorAdjustments ca = Get<ColorAdjustments>(p);
        ca.saturation.Override(-75f);
        ca.contrast.Override(25f);
        ca.postExposure.Override(-0.4f);
        ca.colorFilter.Override(new Color(1f, 0.82f, 0.78f));

        Vignette vg = Get<Vignette>(p);
        vg.intensity.Override(0.55f);
        vg.smoothness.Override(0.5f);
        vg.color.Override(new Color(0.22f, 0f, 0f));

        ChromaticAberration chr = Get<ChromaticAberration>(p);
        chr.intensity.Override(0.6f);

        FilmGrain fg = Get<FilmGrain>(p);
        fg.type.Override(FilmGrainLookup.Medium3);
        fg.intensity.Override(0.7f);

        LensDistortion ld = Get<LensDistortion>(p);
        ld.intensity.Override(-0.18f);

        EditorUtility.SetDirty(p);
        AssetDatabase.SaveAssets();
        Debug.Log("Fix Corruption Look: CorruptionVolume linked (max weight 1, priority 50) and profile strengthened. " +
                  "The effect grows with corruption: about 40% after the consent form, 90% after the fuse.");
    }

    static T Get<T>(VolumeProfile p) where T : VolumeComponent
    {
        if (p.TryGet(out T c)) { c.active = true; return c; }
        c = p.Add<T>(false);
        AssetDatabase.AddObjectToAsset(c, p);
        c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
        return c;
    }
}
#endif
