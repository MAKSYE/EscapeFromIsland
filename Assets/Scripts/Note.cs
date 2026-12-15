using UnityEngine;

// Записка в світі. На E відкривається аркуш із текстом (NoteUI).
// Потрібен Collider на об'єкті (у примітивів він уже є).
public class Note : MonoBehaviour, IInteractable
{
    [Tooltip("Унікальний ідентифікатор, наприклад note_hut. Потрібен для збереження прочитаного.")]
    public string noteId;

    public string title = "Записка";

    [TextArea(5, 15)]
    public string body;

    public string promptText = "Прочитати записку";

    public string Id => string.IsNullOrEmpty(noteId) ? name : noteId;

    public string GetPrompt(Interactor interactor)
    {
        return NoteUI.IsRead(Id) ? promptText + " (прочитано)" : promptText;
    }

    public void Interact(Interactor interactor)
    {
        if (NoteUI.Instance != null)
            NoteUI.Instance.Show(this, interactor);
        else
            Debug.LogWarning("На Canvas немає компонента Note UI!");
    }
}
