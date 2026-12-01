using UnityEngine;

/// <summary>
/// Put this next to a ReadableInteractable. When the document is first read, it is added to the journal.
/// Hook it up: ReadableInteractable > On First Read > this object > DocumentFragment.Collect.
/// The title and the text come from the ReadableInteractable, so the locked wording is typed only once.
/// </summary>
[RequireComponent(typeof(ReadableInteractable))]
public class DocumentFragment : MonoBehaviour
{
    public string id = "fragment-id";

    public void Collect()
    {
        if (FragmentInventory.Instance == null) return;
        var r = GetComponent<ReadableInteractable>();
        string title = string.IsNullOrEmpty(r.title) ? id : r.title;
        FragmentInventory.Instance.Add(id, title, r.body);
    }
}
