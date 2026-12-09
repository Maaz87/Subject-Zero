#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Editor-only. Menu: Tools > Hollowmere > Set Up Demo Documents
// Puts the demo set of written items from the narrative bible / content pack into the OPEN
// Level_Demo scene, using the objects that already stand where the story wants them:
//   A1-3 Cradle chart      -> Doc_01 (the old test document) is moved onto the Cradle
//   A1-4 Sign-in board     -> "Sign-in board"
//        Calendar          -> "Calendar"
//   A1-6 Reception register-> "Register"
//        Key board labels  -> "Key board"
//   A2-1 Rules board       -> "Rules board"
//   A2-2 Consent form      -> "Doc_R14" (text only; its C-2 hook is kept)
// Each gets a ReadableInteractable (E to read on the Canvas reader) and a DocumentFragment
// (goes into the inventory). A BoxCollider is added only if the object has no collider.
// Text is copied exactly from the story files. Locked strings (bible 1.8) are not changed.
// Ctrl+Z undoes it. Nothing is saved until you press Ctrl+S.
public static class DemoDocumentsSetup
{
    const string Red = "<color=#8B1A1A>";

    [MenuItem("Tools/Hollowmere/Set Up Demo Documents")]
    static void Run()
    {
        Undo.SetCurrentGroupName("Set Up Demo Documents");
        int group = Undo.GetCurrentGroup();
        int done = 0;

        // A1-3 chart: move the old test document onto the foot end of the cradle.
        GameObject chart = Find("Doc_01");
        GameObject cradle = Find("Cradle");
        if (chart != null && cradle != null)
        {
            Renderer cr = cradle.GetComponentInChildren<Renderer>();
            if (cr != null)
            {
                Undo.RecordObject(chart.transform, "Move chart");
                Bounds b = cr.bounds;
                chart.transform.position = new Vector3(b.center.x, b.max.y + 0.01f, b.min.z + 0.25f);
            }
        }
        done += Setup(chart, "A1-3", "Read chart", "Patient Chart",
            "SUBJECT 14\n" +
            "STATUS: " + Red + "<b><u>ZERO</u></b></color>\n" +
            "SEDATION: HOLD");

        done += Setup(Find("Sign-in board"), "A1-4", "Read", "Sign-In Board",
            "STAFF SIGN-IN — 14 NOV\n\n" +
            "<mspace=0.6em>" +
            "      IN      OUT\n" +
            "S.V.  20:15   —\n" +
            "L.T.  21:40   —\n" +
            "M.K.  22:00   —" +
            "</mspace>");

        done += Setup(Find("Calendar"), "A1-4-cal", "Look", "Calendar", CalendarText());

        done += Setup(Find("Register"), "A1-6", "Read", "Reception Register",
            "PATIENT REGISTER — ANNEX\n\n" +
            "<mspace=0.6em>" +
            "No.  Init.  Room   File\n" +
            "11   T.A.   C-11   R-11\n" +
            "12   M.L.   C-12   R-12\n" +
            "13   P.O.   C-13   R-13\n" +
            "</mspace>" +
            "<color=#7A7060><i>~ ~ ~ row torn away ~ ~ ~</i></color>   R-14\n" +
            "<mspace=0.6em>" +
            "15   J.W.   C-15   R-15\n" +
            "16   D.H.   C-16   R-16" +
            "</mspace>");

        done += Setup(Find("Key board"), "keyboard", "Look", "Key Board",
            "KEYS\n\nWARD A\nWARD C\nSTAIR\nARCH.\nTREATMENT\nREC.");

        done += Setup(Find("Rules board"), "A2-1", "Read", "Rules Board",
            "LIGHTS OUT 22:00\n" +
            "LIGHT AFTER HOURS IS A VIOLATION\n" +
            "ALL PATIENTS TO ROOMS\n\n" +
            "ROUNDS: 22:00 / 00:00 / 02:00 / 04:00\n" +
            "ISSUED MAR 1989 — R.D.");

        // A2-2: folder tab first, then the form (locked string, exact).
        done += Setup(Find("Doc_R14"), "A2-2", "Read", "Archive Drawer R-14",
            "REID, CALLUM\nPATIENT 14\nARCH. 14-C\n\n" +
            "<color=#7A7060>————————————</color>\n\n" +
            "HALVING PROTOCOL — CONSENT\n\n" +
            "I understand this is experimental\n" +
            "and cannot be undone.\n" +
            "I request it freely.\n\n" +
            "Reason, in the patient's own words:\n" +
            "<i>Take it out of me.</i>\n\n" +
            "<i>Callum Reid — 11 Sept 1990</i>\n\n" +
            "<color=#1F3A6B>S. Vance: \"Asked three times. Same answer.\"</color>");

        // Bible: the REC. key hangs on the Hub key board (the only key on it).
        // Moved to the front (+Z, the Hub entry side) of the key board, a little right of centre.
        GameObject key = Find("REC_Key");
        GameObject board = Find("Key board");
        if (key != null && board != null)
        {
            Renderer br = board.GetComponentInChildren<Renderer>();
            if (br != null)
            {
                Undo.RecordObject(key.transform, "Move REC key");
                Bounds b = br.bounds;
                key.transform.position = new Vector3(b.center.x + 0.3f, b.center.y, b.max.z + 0.04f);
                Debug.Log("DemoDocumentsSetup: REC_Key moved to the Key board at " + key.transform.position);
            }
        }

        Undo.CollapseUndoOperations(group);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("DemoDocumentsSetup: set up " + done + " documents. Ctrl+Z to undo, Ctrl+S to keep.");
    }

    static string CalendarText()
    {
        // NOVEMBER 1991 starts on a Friday. Days 1-14 crossed out in red, the 15th onwards blank.
        var sb = new System.Text.StringBuilder("NOVEMBER 1991\n\n<mspace=0.65em>");
        sb.Append("Mo Tu We Th Fr Sa Su\n");
        int startCol = 4;   // Friday
        for (int i = 0; i < startCol; i++) sb.Append("   ");
        for (int day = 1; day <= 30; day++)
        {
            string d = day.ToString().PadLeft(2);
            if (day <= 14) sb.Append(Red).Append("<s>").Append(d).Append("</s></color>");
            else sb.Append(d);
            sb.Append((startCol + day) % 7 == 0 ? "\n" : " ");
        }
        sb.Append("</mspace>");
        return sb.ToString();
    }

    static GameObject Find(string name)
    {
        foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (go.name == name && go.scene.IsValid()) return go;
        Debug.LogWarning("DemoDocumentsSetup: object '" + name + "' not found, skipped.");
        return null;
    }

    static int Setup(GameObject go, string id, string prompt, string title, string body)
    {
        if (go == null) return 0;

        if (go.GetComponent<Collider>() == null) Undo.AddComponent<BoxCollider>(go);

        ReadableInteractable r = go.GetComponent<ReadableInteractable>();
        if (r == null) r = Undo.AddComponent<ReadableInteractable>(go);
        Undo.RecordObject(r, "Document text");
        r.prompt = prompt;
        r.title = title;
        r.body = body;

        DocumentFragment f = go.GetComponent<DocumentFragment>();
        if (f == null) f = Undo.AddComponent<DocumentFragment>(go);
        Undo.RecordObject(f, "Document id");
        f.id = id;
        return 1;
    }
}
#endif
