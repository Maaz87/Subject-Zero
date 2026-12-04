using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// ScriptableObject containing document lore data (ID, title, body text, and optional first-read event).
/// </summary>
[CreateAssetMenu(fileName = "NewDocumentData", menuName = "SubjectZero/DocumentData", order = 100)]
public class DocumentData : ScriptableObject
{
    public string id = "doc-id";
    public string title = "Document Title";
    [TextArea(4, 14)] public string body = "Document body text goes here...";
    public UnityEvent onFirstRead;
}
