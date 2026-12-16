using UnityEngine;

public class Room013Bootstrap : MonoBehaviour
{
    static readonly Color Wall = new Color(.16f,.18f,.20f);
    static readonly Color Floor = new Color(.09f,.10f,.11f);
    static readonly Color Brass = new Color(.72f,.48f,.20f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreatePrototype()
    {
        if (FindObjectOfType<Room013Bootstrap>() != null) return;
        new GameObject("Room013_Runtime").AddComponent<Room013Bootstrap>();
    }

    void Start()
    {
        BuildRoom();
        BuildPlayer();
        BuildClues();
        BuildDoor();
        BuildLighting();
    }

    void BuildRoom()
    {
        Cube("Floor", new Vector3(0,-.15f,0), new Vector3(8,.3f,8), Floor);
        Cube("Ceiling", new Vector3(0,3.2f,0), new Vector3(8,.2f,8), Wall);
        Cube("LeftWall", new Vector3(-4,1.5f,0), new Vector3(.2f,3,8), Wall);
        Cube("RightWall", new Vector3(4,1.5f,0), new Vector3(.2f,3,8), Wall);
        Cube("FrontWall", new Vector3(0,1.5f,4), new Vector3(8,3,.2f), Wall);
        Cube("BackWallLeft", new Vector3(-2.35f,1.5f,-4), new Vector3(3.3f,3,.2f), Wall);
        Cube("BackWallRight", new Vector3(2.35f,1.5f,-4), new Vector3(3.3f,3,.2f), Wall);
        Cube("BackWallHeader", new Vector3(0,2.85f,-4), new Vector3(1.4f,.3f,.2f), Wall);
        Cube("Desk", new Vector3(0,.85f,-1.8f), new Vector3(2.4f,.12f,.9f), new Color(.20f,.13f,.09f));
        var mirrorFrame = Cube("MirrorFrame", new Vector3(3.82f,1.65f,0), new Vector3(1.5f,2.1f,.12f), Brass);
        mirrorFrame.transform.rotation = Quaternion.Euler(0,90,0);
        var mirrorGlass = Cube("MirrorGlass", new Vector3(3.74f,1.65f,0), new Vector3(1.32f,1.92f,.025f), new Color(.12f,.19f,.22f));
        mirrorGlass.transform.rotation = Quaternion.Euler(0,90,0);
    }

    void BuildPlayer()
    {
        var player = new GameObject("Player");
        player.transform.position = new Vector3(0,0,2.4f);
        player.transform.rotation = Quaternion.Euler(0,180,0);
        var controller = player.AddComponent<CharacterController>();
        controller.height = 1.75f; controller.radius = .32f; controller.center = new Vector3(0,.88f,0);
        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(0,1.58f,0);
        cameraObject.AddComponent<Camera>();
        cameraObject.AddComponent<AudioListener>();
        player.AddComponent<Room013FirstPerson>();
    }

    void BuildClues()
    {
        MakeClue("Диктофон", new Vector3(-.65f,.98f,-1.7f), "На записи слышен собственный голос. Он просит не открывать дверь.");
        MakeClue("Фотография", new Vector3(0,.98f,-1.7f), "На снимке эта комната. На обороте написано: 013.");
        MakeClue("Карта", new Vector3(.65f,.98f,-1.7f), "План комнаты заканчивается за стеной. Там отмечен выход.");
    }

    void MakeClue(string title, Vector3 pos, string message)
    {
        var clue = GameObject.CreatePrimitive(PrimitiveType.Cube);
        clue.name = title; clue.transform.position = pos; clue.transform.localScale = new Vector3(.32f,.06f,.24f);
        clue.GetComponent<Renderer>().material.color = new Color(.42f,.31f,.20f);
        var interact = clue.AddComponent<Room013Clue>();
        interact.Title = title; interact.Message = message;
    }

    void BuildDoor()
    {
        var pivot = new GameObject("ExitDoorHinge");
        pivot.transform.position = new Vector3(-.625f,0,-3.86f);
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "ExitDoor"; door.transform.SetParent(pivot.transform);
        door.transform.localPosition = new Vector3(.625f,1.25f,0);
        door.transform.localScale = new Vector3(1.25f,2.5f,.12f);
        door.GetComponent<Renderer>().material.color = new Color(.12f,.09f,.08f);
        var handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        handle.name = "DoorHandle"; handle.transform.SetParent(pivot.transform);
        handle.transform.localPosition = new Vector3(1.05f,1.15f,-.09f);
        handle.transform.localScale = Vector3.one*.12f;
        handle.GetComponent<Renderer>().material.color = Brass;
        var interact = handle.AddComponent<Room013Door>();
        interact.Hinge = pivot.transform;
    }

    void BuildLighting()
    {
        RenderSettings.ambientLight = new Color(.18f,.20f,.24f);
        var warm = new GameObject("WarmKeyLight").AddComponent<Light>();
        warm.type = LightType.Point; warm.color = new Color(1f,.62f,.32f);
        warm.intensity = 38; warm.range = 8; warm.transform.position = new Vector3(-1.5f,2.7f,-1);
        var cold = new GameObject("ColdFillLight").AddComponent<Light>();
        cold.type = LightType.Point; cold.color = new Color(.28f,.52f,1f);
        cold.intensity = 18; cold.range = 7; cold.transform.position = new Vector3(2.5f,2.4f,1.5f);
    }

    GameObject Cube(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name; go.transform.position = pos; go.transform.localScale = scale;
        go.GetComponent<Renderer>().material.color = color;
        return go;
    }
}
