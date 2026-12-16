using UnityEngine;

public class Room013Clue : MonoBehaviour
{
    public string Id;
    public string Title;
    [TextArea] public string Message;

    bool inspected;
    Renderer cachedRenderer;

    void Awake()
    {
        cachedRenderer = GetComponent<Renderer>();
        if (Room013GameProgress.Instance != null && Room013GameProgress.Instance.HasDiscovered(Id))
            SetInspectedVisual();
    }

    public void Inspect(Room013FirstPerson player)
    {
        if (inspected || (Room013GameProgress.Instance != null && Room013GameProgress.Instance.HasDiscovered(Id)))
        {
            inspected = true;
            player.SetMessage(Title + ": " + Message);
            return;
        }

        inspected = true;
        if (Room013GameProgress.Instance != null)
            Room013GameProgress.Instance.RegisterClue(Id);

        player.AddClue(Title, Message);
        SetInspectedVisual();
    }

    void SetInspectedVisual()
    {
        if (cachedRenderer != null)
            cachedRenderer.material.color = new Color(0.22f, 0.48f, 0.38f);
    }
}
