using UnityEngine;

public class Room013Clue : MonoBehaviour
{
    public string Title;
    [TextArea] public string Message;
    bool inspected;
    Renderer cachedRenderer;
    Color originalColor;

    void Awake()
    {
        cachedRenderer = GetComponent<Renderer>();
        if (cachedRenderer != null) originalColor = cachedRenderer.material.color;
    }

    public void Inspect(Room013FirstPerson player)
    {
        if (inspected)
        {
            player.SetMessage(Title + ": " + Message);
            return;
        }

        inspected = true;
        player.AddClue(Title, Message);
        if (cachedRenderer != null)
            cachedRenderer.material.color = new Color(0.22f, 0.48f, 0.38f);
    }
}
