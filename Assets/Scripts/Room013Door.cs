using System.Collections;
using UnityEngine;

public class Room013Door : MonoBehaviour
{
    public Transform Hinge;
    bool opening;

    public void TryOpen(Room013FirstPerson player)
    {
        if (!player.DoorUnlocked)
        {
            player.SetMessage("Дверь заперта. Сначала найди три улики.");
            return;
        }
        if (opening || Hinge == null) return;

        opening = true;
        player.SetMessage("Дверь медленно открывается. За ней — темнота…");
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        Quaternion start = Hinge.rotation;
        Quaternion end = start * Quaternion.Euler(0f, -88f, 0f);
        float elapsed = 0f;
        const float duration = 1.2f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Hinge.rotation = Quaternion.Slerp(start, end, Mathf.SmoothStep(0f, 1f, elapsed / duration));
            yield return null;
        }

        Hinge.rotation = end;
    }
}
