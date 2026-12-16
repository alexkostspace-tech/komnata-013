using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class Room013Bootstrap : MonoBehaviour
{
    static readonly Color Wall = new Color(.48f,.49f,.53f);
    static readonly Color Floor = new Color(.34f,.35f,.39f);
    static readonly Color Brass = new Color(.82f,.58f,.25f);
    static Shader roomShader;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LockPortraitOrientation()
    {
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreatePrototype()
    {
        if (FindObjectOfType<Room013Bootstrap>() != null) return;
        new GameObject("Room013_Runtime").AddComponent<Room013Bootstrap>();
    }

    void Start()
    {
        // Build the world before creating the player camera, then force transforms
        // to be synchronized before the first physics/raycast frame.
        BuildRoom();
        BuildClues();
        BuildDoor();
        BuildLighting();
        BuildPlayer();
        Physics.SyncTransforms();
        Debug.Log("Room013: bootstrap complete. Renderers=" + FindObjectsOfType<Renderer>().Length);
    }

    static Shader GetRoomShader()
    {
        if (roomShader != null && roomShader.isSupported) return roomShader;

        // URP must use URP shaders. The built-in "Unlit/Color" shader is not
        // a safe first choice once the project switches to URP and can render pink/black.
        bool urpActive = GraphicsSettings.currentRenderPipeline != null;
        if (urpActive)
        {
            roomShader = Shader.Find("Universal Render Pipeline/Unlit");
            if (roomShader == null || !roomShader.isSupported)
                roomShader = Shader.Find("Universal Render Pipeline/Lit");
        }
        else
        {
            roomShader = Shader.Find("Unlit/Color");
            if (roomShader == null || !roomShader.isSupported)
                roomShader = Shader.Find("Standard");
        }

        if (roomShader == null || !roomShader.isSupported)
        {
            Debug.LogError("Room013: no supported material shader. Active pipeline=" +
                (GraphicsSettings.currentRenderPipeline != null
                    ? GraphicsSettings.currentRenderPipeline.GetType().Name : "Built-in"));
            roomShader = null;
        }
        else
        {
            Debug.Log("Room013: using shader " + roomShader.name +
                "; pipeline=" + (urpActive ? "URP" : "Built-in"));
        }
        return roomShader;
    }

    void ApplyMaterial(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (!renderer) return;
        var shader = GetRoomShader();
        if (shader == null)
        {
            Debug.LogError("Room013: no compatible shader found for " + go.name);
            renderer.enabled = false;
            return;
        }

        var material = new Material(shader);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_EmissionColor"))
        {
            material.SetColor("_EmissionColor", color * .22f);
            material.EnableKeyword("_EMISSION");
        }
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    void BuildRoom()
    {
        Cube("Floor", new Vector3(0,-.15f,0), new Vector3(8,.3f,8), Floor);
        Cube("Ceiling", new Vector3(0,3.2f,0), new Vector3(8,.2f,8), new Color(.39f,.40f,.44f));
        Cube("LeftWall", new Vector3(-4,1.5f,0), new Vector3(.2f,3,8), Wall);
        Cube("RightWall", new Vector3(4,1.5f,0), new Vector3(.2f,3,8), Wall);
        Cube("FrontWall", new Vector3(0,1.5f,4), new Vector3(8,3,.2f), Wall);
        Cube("BackWallLeft", new Vector3(-2.35f,1.5f,-4), new Vector3(3.3f,3,.2f), Wall);
        Cube("BackWallRight", new Vector3(2.35f,1.5f,-4), new Vector3(3.3f,3,.2f), Wall);
        Cube("BackWallHeader", new Vector3(0,2.85f,-4), new Vector3(1.4f,.3f,.2f), Wall);

        // A contrasting wall panel and table are deliberately placed in the
        // center of the camera view so the room cannot read as an empty screen.
        Cube("FeaturePanel", new Vector3(0,1.95f,-3.86f), new Vector3(2.4f,1.25f,.045f), new Color(.22f,.25f,.30f));
        Cube("DeskLegLeft", new Vector3(-1.02f,.43f,-1.8f), new Vector3(.12f,.82f,.72f), new Color(.22f,.15f,.11f));
        Cube("DeskLegRight", new Vector3(1.02f,.43f,-1.8f), new Vector3(.12f,.82f,.72f), new Color(.22f,.15f,.11f));
        Cube("Desk", new Vector3(0,.86f,-1.8f), new Vector3(2.4f,.12f,.9f), new Color(.34f,.22f,.14f));

        var mirrorFrame = Cube("MirrorFrame", new Vector3(3.82f,1.65f,0), new Vector3(1.5f,2.1f,.12f), Brass);
        mirrorFrame.transform.rotation = Quaternion.Euler(0,90,0);
        var mirrorGlass = Cube("MirrorGlass", new Vector3(3.74f,1.65f,0), new Vector3(1.32f,1.92f,.025f), new Color(.24f,.34f,.39f));
        mirrorGlass.transform.rotation = Quaternion.Euler(0,90,0);
    }

    void BuildPlayer()
    {
        // Remove any camera left by an imported scene or an earlier bootstrap.
        foreach (var oldCamera in FindObjectsOfType<Camera>()) oldCamera.enabled = false;
        foreach (var oldListener in FindObjectsOfType<AudioListener>()) oldListener.enabled = false;

        var player = new GameObject("Player");
        player.transform.position = new Vector3(0,0,.35f);
        player.transform.rotation = Quaternion.Euler(0,180,0);
        var controller = player.AddComponent<CharacterController>();
        controller.height = 1.75f;
        controller.radius = .32f;
        controller.center = new Vector3(0,.88f,0);

        var cameraObject = new GameObject("Main Camera");
        cameraObject.tag = "MainCamera";
        cameraObject.transform.SetParent(player.transform, false);
        cameraObject.transform.localPosition = new Vector3(0,1.58f,0);
        cameraObject.transform.localRotation = Quaternion.identity;

        var camera = cameraObject.AddComponent<Camera>();
        camera.enabled = true;
        camera.targetDisplay = 0;
        camera.rect = new Rect(0f,0f,1f,1f);
        camera.depth = 0f;
        camera.cullingMask = ~0;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.035f,.045f,.065f,1f);
        camera.fieldOfView = 68f;
        camera.nearClipPlane = .03f;
        camera.farClipPlane = 100f;
        camera.allowHDR = false;
        camera.allowMSAA = true;
        camera.useOcclusionCulling = false;
        camera.ResetAspect();

        var urpCamera = cameraObject.GetComponent<UniversalAdditionalCameraData>();
        if (urpCamera == null) urpCamera = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        urpCamera.renderType = CameraRenderType.Base;
        urpCamera.renderPostProcessing = false;

        cameraObject.AddComponent<AudioListener>();
        player.AddComponent<Room013FirstPerson>();
        Debug.Log("Room013: Main Camera created. Rect=" + camera.rect +
            " position=" + camera.transform.position +
            " pipeline=" + (GraphicsSettings.currentRenderPipeline != null
                ? GraphicsSettings.currentRenderPipeline.GetType().Name : "Built-in"));
    }

    void BuildClues()
    {
        MakeClue("Диктофон", new Vector3(-.65f,.99f,-1.7f), "На записи слышен собственный голос. Он просит не открывать дверь.");
        MakeClue("Фотография", new Vector3(0,.99f,-1.7f), "На снимке эта комната. На обороте написано: 013.");
        MakeClue("Карта", new Vector3(.65f,.99f,-1.7f), "План комнаты заканчивается за стеной. Там отмечен выход.");
    }

    void MakeClue(string title, Vector3 pos, string message)
    {
        var clue = GameObject.CreatePrimitive(PrimitiveType.Cube);
        clue.name = title;
        clue.transform.position = pos;
        clue.transform.localScale = new Vector3(.32f,.06f,.24f);
        ApplyMaterial(clue, new Color(.72f,.48f,.25f));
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
        ApplyMaterial(door, new Color(.25f,.18f,.15f));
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
        RenderSettings.ambientLight = new Color(.48f,.49f,.53f);
        RenderSettings.ambientIntensity = 1f;

        var keyObject = new GameObject("WarmKeyLight");
        var warm = keyObject.AddComponent<Light>();
        warm.type = LightType.Point;
        warm.color = new Color(1f,.72f,.48f);
        warm.intensity = 4f;
        warm.range = 10f;
        warm.transform.position = new Vector3(-1.5f,2.7f,-1f);

        var fillObject = new GameObject("ColdFillLight");
        var cold = fillObject.AddComponent<Light>();
        cold.type = LightType.Point;
        cold.color = new Color(.48f,.65f,1f);
        cold.intensity = 2f;
        cold.range = 8f;
        cold.transform.position = new Vector3(2.5f,2.4f,1.5f);

        var directionalObject = new GameObject("SoftRoomLight");
        var directional = directionalObject.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(.82f,.85f,1f);
        directional.intensity = .65f;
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
