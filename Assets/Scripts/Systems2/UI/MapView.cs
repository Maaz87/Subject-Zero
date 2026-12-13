using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Draws the open wing's map into a rect: the generated blueprint image, the fog of war, the player arrow,
/// exits (with the wing they lead to) and the current objective marker. Also reveals the fog while playing.
/// </summary>
public class MapView : MonoBehaviour
{
    RectTransform area, mapRect;
    RawImage image, fog;
    Texture2D fogTex;
    Image player, objective;
    TextMeshProUGUI empty;
    MapInfo info;
    int fogVersion = -1;
    readonly List<RectTransform> exits = new List<RectTransform>();

    public static MapView Build(Transform parent, Vector2 size)
    {
        var rt = SZUI.Rect(parent, "MapView", new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var v = rt.gameObject.AddComponent<MapView>();
        v.area = rt;
        v.Setup();
        return v;
    }

    void Setup()
    {
        mapRect = SZUI.Rect(area, "Map", new Vector2(0.5f, 0.5f), Vector2.zero, area.sizeDelta);
        image = mapRect.gameObject.AddComponent<RawImage>(); image.raycastTarget = false;
        var fr = SZUI.Fill(mapRect, "Fog");
        fog = fr.gameObject.AddComponent<RawImage>(); fog.raycastTarget = false;
        objective = SZUI.Img(mapRect, "Objective", SZUI.Accent, new Vector2(0, 0), Vector2.zero, new Vector2(30, 30), SZUI.Diamond(), new Vector2(0.5f, 0.5f));
        player = SZUI.Img(mapRect, "Player", SZUI.Cream, new Vector2(0, 0), Vector2.zero, new Vector2(30, 30), SZUI.Arrow(), new Vector2(0.5f, 0.5f));
        empty = SZUI.Text(area, "Empty", "No map of this place.", 30, SZUI.Grey, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 60), TextAlignmentOptions.Center, FontStyles.Italic, new Vector2(0.5f, 0.5f));
        Load();
    }

    void Load()
    {
        string scene = SceneManager.GetActiveScene().name;
        info = MapLibrary.Get(scene);
        var tex = MapLibrary.Image(scene);
        bool ok = info != null && tex != null;
        mapRect.gameObject.SetActive(ok);
        empty.gameObject.SetActive(!ok);
        if (!ok) return;
        image.texture = tex;
        // fit the map into the area, keeping its aspect
        float aspect = (info.maxX - info.minX) / Mathf.Max(0.01f, info.maxZ - info.minZ);
        var a = area.sizeDelta;
        mapRect.sizeDelta = a.x / a.y > aspect ? new Vector2(a.y * aspect, a.y) : new Vector2(a.x, a.x / aspect);
        fogTex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
        fog.texture = fogTex;
        fogVersion = -1;

        foreach (var e in exits) Destroy(e.gameObject);
        exits.Clear();
        foreach (var ex in FindObjectsByType<SceneExit>(FindObjectsSortMode.None))
        {
            if (!info.Contains(ex.transform.position)) continue;
            var m = SZUI.Rect(mapRect, "Exit", Vector2.zero, Place(ex.transform.position), new Vector2(260, 40), new Vector2(0.5f, 0.5f));
            SZUI.Img(m, "Door", ex.locked ? SZUI.Grey : SZUI.Teal, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(16, 16), SZUI.Solid(), new Vector2(0.5f, 0.5f));
            SZUI.Text(m, "To", "to " + GameSession.WingName(ex.sceneName) + (ex.locked ? " (locked)" : ""), 16, ex.locked ? SZUI.Grey : SZUI.Teal,
                      new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(260, 22), TextAlignmentOptions.Center, FontStyles.Italic, new Vector2(0.5f, 0.5f));
            exits.Add(m);
        }
    }

    Vector2 Place(Vector3 world)
    {
        var uv = info.ToUV(world);
        return new Vector2(uv.x * mapRect.sizeDelta.x, uv.y * mapRect.sizeDelta.y);
    }

    void OnEnable() { if (area != null) Load(); }

    void Update()
    {
        if (info == null) return;
        if (MapFog.Version(info) != fogVersion) { MapFog.Paint(info, fogTex); fogVersion = MapFog.Version(info); }
        var p = FindFirstObjectByType<PlayerMove>();
        player.gameObject.SetActive(p != null);
        if (p != null)
        {
            player.rectTransform.anchoredPosition = Place(p.transform.position);
            player.rectTransform.localEulerAngles = new Vector3(0, 0, -p.transform.eulerAngles.y);
        }
        var target = ObjectiveTracker.MarkerInScene();
        objective.gameObject.SetActive(target != null && info.Contains(target.position));
        if (target != null) objective.rectTransform.anchoredPosition = Place(target.position);
    }

    /// <summary>Reveals the map around the player (SZRuntime calls this while playing).</summary>
    public static void RevealAroundPlayer()
    {
        var p = FindFirstObjectByType<PlayerMove>();
        if (p == null) return;
        var m = MapLibrary.Get(SceneManager.GetActiveScene().name);
        if (m != null && m.Contains(p.transform.position)) MapFog.Reveal(m, p.transform.position);
    }
}
