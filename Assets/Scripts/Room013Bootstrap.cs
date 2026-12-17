using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.AI.Navigation;
using UnityEngine.AI;

public class Room013Bootstrap : MonoBehaviour
{
    static readonly Color Wall = new Color(.48f,.49f,.53f);
    static readonly Color Floor = new Color(.34f,.35f,.39f);
    static readonly Color Brass = new Color(.82f,.58f,.25f);
    static Shader roomShader;
    NavMeshSurface navigationSurface;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void LockPortraitOrientation()
    {
        Screen.autorotateToPortrait = false;
        Screen.autorotateToPortraitUpsideDown = false;
        Screen.autorotateToLandscapeLeft = false;
        Screen.autorotateToLandscapeRight = false;
        Screen.orientation = ScreenOrientation.Portrait;
        Application.targetFrameRate = 60;

        // Explicitly activate the bundled URP asset before any scene camera is created.
        // This avoids relying solely on generated Editor ProjectSettings on Android.
        var runtimePipeline = Resources.Load<UniversalRenderPipelineAsset>("Room013_URP_Android");
        if (runtimePipeline != null)
        {
            // Assign both the project default and active quality override before
            // any runtime camera is created. This keeps the player on the same
            // URP asset regardless of the device's selected quality tier.
            GraphicsSettings.defaultRenderPipeline = runtimePipeline;
            QualitySettings.renderPipeline = runtimePipeline;
            Debug.Log("Room013: runtime URP explicitly assigned to GraphicsSettings and QualitySettings.");
        }
        else
        {
            Debug.LogError("Room013: runtime URP asset missing from Resources.");
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void CreatePrototype()
    {
        if (FindObjectOfType<Room013Bootstrap>() != null) return;
        new GameObject("Room013_Runtime").AddComponent<Room013Bootstrap>();
    }

    void Start()
    {
        // The collection lives in Resources so Unity retains dynamically found URP shaders in Android builds.
        var runtimeShaders = Resources.Load<ShaderVariantCollection>("Room013RuntimeShaders");
        if (runtimeShaders != null) runtimeShaders.WarmUp();
        else Debug.LogError("Room013: runtime shader variant collection is missing.");

        if (Room013GameProgress.Instance == null)
            new GameObject("PersistentGameProgress").AddComponent<Room013GameProgress>();

        BuildRoom();
        BuildClues();
        BuildLighting();
        BuildAtmosphere();

        // Flush transforms before collecting physics colliders for the runtime NavMesh.
        // Build the NavMesh before the exit door exists: the closed door must not become
        // a permanent baked obstacle after its hinge animates open.
        Physics.SyncTransforms();
        BuildNavigation();
        BuildDoor();
        BuildPlayer();
        Physics.SyncTransforms();
        Debug.Log("Room013: bootstrap complete. Renderers=" + FindObjectsOfType<Renderer>().Length);
    }

    static Shader GetRoomShader()
    {
        if (roomShader != null) return roomShader;
        roomShader = Shader.Find("Universal Render Pipeline/Lit");
        if (roomShader == null) roomShader = Shader.Find("Standard");
        if (roomShader == null) roomShader = Shader.Find("Universal Render Pipeline/Unlit");
        return roomShader;
    }

    void ApplyMaterial(GameObject go, Color color)
    {
        var renderer = go.GetComponent<Renderer>();
        if (!renderer) return;
        var shader = GetRoomShader();
        if (shader == null)
        {
            // Keep the renderer enabled: disabling every mesh turns a shader lookup
            // problem into a completely black room with no visible recovery clue.
            Debug.LogError("Room013: no compatible shader found for " + go.name);
            return;
        }

        var material = new Material(shader);
        Room013MaterialLibrary.Configure(material, go.name, color);
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        renderer.receiveShadows = true;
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

        Cube("FeaturePanel", new Vector3(0,1.95f,-3.86f), new Vector3(2.4f,1.25f,.045f), new Color(.22f,.25f,.30f));
        SpawnAsset("worn_metal_rack", new Vector3(-3.55f,0f,-.7f), Quaternion.Euler(0f,90f,0f), true);
        SpawnAsset("power_box_01", new Vector3(-3.84f,1.55f,2.1f), Quaternion.Euler(0f,90f,0f), true);
        if (!SpawnAsset("metal_office_desk", new Vector3(0,.47f,-1.8f), Quaternion.identity, true))
        {
            Cube("DeskLegLeft", new Vector3(-1.02f,.43f,-1.8f), new Vector3(.12f,.82f,.72f), new Color(.22f,.15f,.11f));
            Cube("DeskLegRight", new Vector3(1.02f,.43f,-1.8f), new Vector3(.12f,.82f,.72f), new Color(.22f,.15f,.11f));
            Cube("Desk", new Vector3(0,.86f,-1.8f), new Vector3(2.4f,.12f,.9f), new Color(.34f,.22f,.14f));
        }
        SpawnAsset("metal_stool_01", new Vector3(.85f,0f,-.75f), Quaternion.Euler(0f,180f,0f), true);

        var mirrorFrame = Cube("MirrorFrame", new Vector3(3.82f,1.65f,0), new Vector3(1.5f,2.1f,.12f), Brass);
        mirrorFrame.transform.rotation = Quaternion.Euler(0,90,0);
        var mirrorGlass = Cube("MirrorGlass", new Vector3(3.74f,1.65f,0), new Vector3(1.32f,1.92f,.025f), new Color(.24f,.34f,.39f));
        mirrorGlass.transform.rotation = Quaternion.Euler(0,90,0);
    }

    bool SpawnAsset(string slug, Vector3 position, Quaternion rotation, bool addCollider)
    {
        GameObject prefab = Resources.Load<GameObject>("Environment/PolyHaven/" + slug + "/Model");
        if (prefab == null)
        {
            Debug.LogWarning("Room013: optional CC0 model not found: " + slug);
            return false;
        }

        GameObject instance = Instantiate(prefab, position, rotation);
        instance.name = slug;
        if (addCollider && instance.GetComponentInChildren<Collider>() == null)
            AddBoundsCollider(instance);
        return true;
    }

    void AddBoundsCollider(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        if (renderers.Length == 0) return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        BoxCollider box = root.AddComponent<BoxCollider>();
        box.center = root.transform.InverseTransformPoint(bounds.center);
        Vector3 size = root.transform.InverseTransformVector(bounds.size);
        box.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
    }

    void BuildNavigation()
    {
        navigationSurface = gameObject.AddComponent<NavMeshSurface>();
        navigationSurface.collectObjects = CollectObjects.All;
        navigationSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        navigationSurface.BuildNavMesh();
        int navMeshVertexCount = NavMesh.CalculateTriangulation().vertices.Length;
        if (navMeshVertexCount == 0)
            Debug.LogError("Room013: NavMesh build produced no walkable geometry.");
        else
            Debug.Log("Room013: runtime NavMesh built. Vertices=" + navMeshVertexCount);
    }

    void BuildPlayer()
    {
        foreach (var oldCamera in FindObjectsOfType<Camera>()) oldCamera.enabled = false;
        foreach (var oldListener in FindObjectsOfType<AudioListener>()) oldListener.enabled = false;

        var player = new GameObject("Player");
        Vector3 spawn = new Vector3(0,0,.35f);
        if (NavMesh.SamplePosition(spawn, out NavMeshHit spawnHit, 2f, NavMesh.AllAreas))
            spawn = spawnHit.position;
        player.transform.position = spawn;
        player.transform.rotation = Quaternion.Euler(0,180,0);

        var agent = player.AddComponent<NavMeshAgent>();
        agent.height = 1.75f;
        agent.radius = .32f;
        agent.baseOffset = 0f;
        agent.speed = 2.15f;
        agent.angularSpeed = 360f;
        agent.acceleration = 8f;
        agent.stoppingDistance = .18f;
        agent.autoBraking = true;
        agent.updateRotation = true;
        agent.updateUpAxis = true;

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

        // URP requires explicit per-camera data for a predictable Base-camera path
        // on Android. Do not rely on implicit camera-data creation at runtime.
        var urpCameraData = cameraObject.GetComponent<UniversalAdditionalCameraData>();
        if (urpCameraData == null)
            urpCameraData = cameraObject.AddComponent<UniversalAdditionalCameraData>();
        urpCameraData.renderType = CameraRenderType.Base;
        urpCameraData.SetRenderer(0);
        urpCameraData.renderPostProcessing = false;
        urpCameraData.renderShadows = true;

        cameraObject.AddComponent<AudioListener>();
        player.AddComponent<Room013FirstPerson>();
        Debug.Log("Room013: Main Camera and NavMeshAgent created. position=" + camera.transform.position +
            " URPData=" + (urpCameraData != null) + " renderType=" + urpCameraData.renderType +
            " rendererIndex=0");
    }

    void BuildClues()
    {
        MakeClue("recorder", "Диктофон", new Vector3(-.65f,.99f,-1.7f), "На записи слышен собственный голос. Он просит не открывать дверь.");
        MakeClue("photo", "Фотография", new Vector3(0,.99f,-1.7f), "На снимке эта комната. На обороте написано: 013.");
        MakeClue("map", "Карта", new Vector3(.65f,.99f,-1.7f), "План комнаты заканчивается за стеной. Там отмечен выход.");
    }

    void MakeClue(string id, string title, Vector3 pos, string message)
    {
        GameObject clue = null;
        if (id == "recorder")
        {
            GameObject prefab = Resources.Load<GameObject>("Environment/PolyHaven/cassette_player/Model");
            if (prefab != null)
                clue = Instantiate(prefab, pos, Quaternion.identity);
        }

        if (clue == null)
        {
            clue = GameObject.CreatePrimitive(PrimitiveType.Cube);
            clue.transform.localScale = new Vector3(.32f,.06f,.24f);
            ApplyMaterial(clue, new Color(.72f,.48f,.25f));
        }
        else if (clue.GetComponentInChildren<Collider>() == null)
        {
            AddBoundsCollider(clue);
        }

        clue.name = title;
        clue.transform.position = pos;
        var interact = clue.AddComponent<Room013Clue>();
        interact.Id = id;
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
        var doorInteraction = door.AddComponent<Room013Door>();
        doorInteraction.Hinge = pivot.transform;
        var handle = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        handle.name = "DoorHandle";
        handle.transform.SetParent(pivot.transform);
        handle.transform.localPosition = new Vector3(1.05f,1.15f,.10f);
        handle.transform.localScale = Vector3.one*.12f;
        ApplyMaterial(handle, Brass);
    }

    void BuildLighting()
    {
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.48f,.49f,.53f);
        RenderSettings.ambientIntensity = 1f;

        SpawnAsset("caged_hanging_light", new Vector3(0f,2.82f,-.6f), Quaternion.identity, false);

        var keyObject = new GameObject("WarmKeyLight");
        var warm = keyObject.AddComponent<Light>();
        warm.type = LightType.Point;
        warm.color = new Color(1f,.72f,.48f);
        warm.intensity = 4f;
        warm.range = 10f;
        // Keep the warm practical light shadowless on mobile; the directional key owns shadows.
        warm.shadows = LightShadows.None;
        warm.transform.position = new Vector3(-1.5f,2.7f,-1f);

        var fillObject = new GameObject("ColdFillLight");
        var cold = fillObject.AddComponent<Light>();
        cold.type = LightType.Point;
        cold.color = new Color(.48f,.65f,1f);
        cold.intensity = 2f;
        cold.range = 8f;
        cold.shadows = LightShadows.None;
        cold.transform.position = new Vector3(2.5f,2.4f,1.5f);

        var directionalObject = new GameObject("SoftRoomLight");
        var directional = directionalObject.AddComponent<Light>();
        directional.type = LightType.Directional;
        directional.color = new Color(.82f,.85f,1f);
        directional.intensity = .35f;
        directional.shadows = LightShadows.Soft;
        directional.transform.rotation = Quaternion.Euler(48f,-28f,0f);
    }

    void BuildAtmosphere()
    {
        // Subtle indoor haze gives depth without expensive volumetric rendering.
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogColor = new Color(.16f,.19f,.24f);
        RenderSettings.fogDensity = .022f;

        // Sparse, slow dust motes catch the warm light and make the room feel occupied.
        var dustObject = new GameObject("AtmosphericDust");
        dustObject.transform.position = new Vector3(0f,1.45f,0f);
        var dust = dustObject.AddComponent<ParticleSystem>();
        var main = dust.main;
        main.duration = 12f;
        main.loop = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f,12f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.006f,.025f);
        main.startSize = new ParticleSystem.MinMaxCurve(.012f,.026f);
        main.startColor = new Color(.88f,.79f,.62f,.20f);
        main.maxParticles = 42;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emission = dust.emission;
        emission.rateOverTime = 3.2f;

        var shape = dust.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(6.7f,2.2f,6.7f);

        var velocity = dust.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.Local;
        velocity.x = new ParticleSystem.MinMaxCurve(-.012f,.012f);
        velocity.y = new ParticleSystem.MinMaxCurve(.008f,.025f);
        velocity.z = new ParticleSystem.MinMaxCurve(-.012f,.012f);

        var particleRenderer = dust.GetComponent<ParticleSystemRenderer>();
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (particleShader != null)
        {
            var particleMaterial = new Material(particleShader);
            particleMaterial.SetColor("_BaseColor", new Color(.88f,.79f,.62f,.20f));
            particleRenderer.sharedMaterial = particleMaterial;
        }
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
