using UnityEngine;
using UnityEngine.Rendering;

public class Room013Bootstrap : MonoBehaviour
{
    static readonly Color Wall = new Color(.16f,.18f,.20f);
    static readonly Color Floor = new Color(.09f,.10f,.11f);
    static readonly Color Brass = new Color(.72f,.48f,.20f);
    static Shader roomShader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreatePrototype()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        if (FindObjectOfType<Room013Bootstrap>() != null) return;
        new GameObject("Room013_Runtime").AddComponent<Room013Bootstrap>();
    }

    void Start()
    {
        Screen.orientation = ScreenOrientation.Portrait;
        BuildRoom();
        BuildPlayer();
        BuildClues();
        BuildDoor();
        BuildLighting();
    }

    static Shader GetRoomShader()
    {
        if (roomShader != null) return roomShader;
        roomShader = Shader.Find("Standard");
        if (roomShader == null) roomShader = Shader.Find("Universal Render Pipeline/Lit");
        if (roomShader == null) roomShader = Shader.Find("Unlit/Color");
        return roomShader;
    }

    void ApplyMaterial(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (!renderer) return;
        var shader = GetRoomShader();
        if (shader == null)
        {
            Debug.LogError("Room013: no compatible room shader found.");
            return;
        }
        var material = new Material(shader);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        renderer.sharedMaterial = material;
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
        controller.height = 1.75f;
        controller.radius = .32f;
        controller.center = new Vector3(0,.88f,0);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform);
        cameraObject.transform.localPosition = new Vector3(0,1.58f,0);
        cameraObject.transform.localRotation = Quaternion.identity;
        var camera = cameraObject.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.025f,.032f,.045f,1f);
        camera.fieldOfView = 72f;
        camera.nearClipPlane = .05f;
        camera.farClipPlane = 100f;
        camera.allowHDR = false;
        camera.allowMSAA = true;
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
        clue.name = title;
        clue.transform.position = pos;
        clue.transform.localScale = new Vector3(.32f,.06f,.24f);
        ApplyMaterial(clue, new Color(.42f,.31f,.20f));
        var interact = clue.AddComponent<Room013Clue>();
        interact.Title = title;
        interact.Message = message;
    }

    void BuildDoor()
    {
        var pivot = new GameObject("ExitDoorHinge");
        pivot.transform.position = new Vector3(-.625f,0,-3.86f);
        var door = GameObject.CreatePrimitive(PrimitiveType.Cube);
        door.name = "ExitDoor";
        door.transform.SetParent(pivot.transform);
        door.transform.localPosition = new Vector3(.625f,1.25f,0);
        door.transform.localScale = new Vector3(1.25f,2.5f,.12f);
        ApplyMaterial(door, new Color(.12f,.09f,.08f));
        var handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        handle.name = "DoorHandle";
        handle.transform.SetParent(pivot.transform);
        handle.transform.localPosition = new Vector3(1.05f,1.15f,.10f);
        handle.transform.localScale = Vector3.one*.12f;
        ApplyMaterial(handle, Brass);
        var interact = handle.AddComponent<Room013Door>();
        interact.Hinge = pivot.transform;
    }

    void BuildLighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.22f,.24f,.28f);
        RenderSettings.ambientIntensity = 1f;

        var keyObject = new GameObject("WarmKeyLight");
        var warm = keyObject.AddComponent<Light>();
        warm.type = LightType.Point;
        warm.color = new Color(1f,.68f,.42f);
        warm.intensity = 3.2f;
        warm.range = 9f;
        warm.transform.position = new Vector3(-1.5f,2.7f,-1f);

        var fillObject = new GameObject("ColdFillLight");
        var cold = fillObject.AddComponent<Light>();
        cold.type = LightType.Point;
        cold.color = new Color(.38f,.58f,1f);
        cold.intensity = 1.5f;
        cold.range = 7f;
        cold.transform.position = new Vector3(2.5f,2.4f,1.5f);

        var directionalObject = new GameObject("SoftRoomLight");
        var directional = directionalObject.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(.72f,.78f,.9f);
        directional.intensity = .45f;
        directional.transform.rotation = Quaternion.Euler(48f,-28f,0f);
    }

    GameObject Cube(string name, Vector3 pos, Vector3 scale, Color color)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.position = pos;
        go.transform.localScale = scale;
        ApplyMaterial(go, color);
        return go;
    }
}
