using System.Collections;
using UnityEngine;

public class Room013Door : MonoBehaviour
{
    public Transform Hinge;
    bool opening;

    public void TryOpen(Room013FirstPerson player)
    {
        if (!player.DoorUnlocked) { player.SetMessage("Дверь заперта. Сначала найди три улики."); return; }
        if (opening) return;
        opening=true;
        player.SetMessage("Дверь медленно открывается. За ней — темнота…");
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        Quaternion start=Hinge.rotation;
        Quaternion end=start*Quaternion.Euler(0,-88,0);
        float t=0;
        while(t<1.2f) { t+=Time.deltaTime; Hinge.rotation=Quaternion.Slerp(start,end,Mathf.SmoothStep(0,1,t/1.2f)); yield return null; }
        Hinge.rotation=end;
    }
}
