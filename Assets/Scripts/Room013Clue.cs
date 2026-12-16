using UnityEngine;

public class Room013Clue : MonoBehaviour
{
    public string Title;
    [TextArea] public string Message;
    bool inspected;

    public void Inspect(Room013FirstPerson player)
    {
        if (inspected) { player.SetMessage(Title+": "+Message); return; }
        inspected=true;
        player.AddClue(Title,Message);
        GetComponent<Renderer>().material.color=new Color(.22f,.48f,.38f);
    }
}
