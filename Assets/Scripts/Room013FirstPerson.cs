using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public class Room013FirstPerson : MonoBehaviour
{
    [Header("Mobile adventure controls")]
    public float lookSensitivity = 0.16f;
    public float stopDistance = 0.22f;
    public float interactionDistance = 1.35f;

    NavMeshAgent agent;
    Transform view;
    Camera activeCamera;
    Vector2 touchStart;
    Vector2 touchLast;
    int activeFinger = -1;
    bool gestureMoved;
    Component pendingInteraction;
    float pitch = 14f;
    float messageUntil;
    string message = "Осмотритесь. Коснитесь пола, чтобы пройти, и предмета, чтобы изучить его.";
    int found;
    bool doorUnlocked;
    bool doorOpened;
    int lastScreenWidth;
    int lastScreenHeight;

    public int Found => found;
    public bool DoorUnlocked => doorUnlocked;
    public bool DoorOpened => doorOpened;

    void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        if (Room013GameProgress.Instance != null)
        {
            found = Room013GameProgress.Instance.DiscoveredCount;
            doorUnlocked = found >= 3;
        }
        activeCamera = GetComponentInChildren<Camera>();
        if (activeCamera == null || agent == null)
        {
            Debug.LogError("Room013: player camera or NavMeshAgent is missing.");
            enabled = false;
            return;
        }

        EnhancedTouchSupport.Enable();
        view = activeCamera.transform;
        activeCamera.enabled = true;
        activeCamera.rect = new Rect(0f, 0f, 1f, 1f);
        activeCamera.targetDisplay = 0;
        activeCamera.cullingMask = ~0;
        activeCamera.useOcclusionCulling = false;
        activeCamera.ResetAspect();
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        agent.updateRotation = true;
        agent.updateUpAxis = true;
        agent.isStopped = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        messageUntil = Time.time + 8f;
        Debug.Log("Room013: Input System Enhanced Touch + NavMesh movement ready. Screen=" + Screen.width + "x" + Screen.height);
    }

    void OnDestroy()
    {
        if (EnhancedTouchSupport.enabled)
            EnhancedTouchSupport.Disable();
    }

    void Update()
    {
        if (activeCamera == null) return;

        if (lastScreenWidth != Screen.width || lastScreenHeight != Screen.height)
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            activeCamera.rect = new Rect(0f, 0f, 1f, 1f);
            activeCamera.ResetAspect();
        }

        HandleTouch();
        UpdateNavigation();
    }

    void HandleTouch()
    {
        foreach (var touch in Touch.activeTouches)
        {
            int fingerId = touch.finger.index;
            Vector2 position = touch.screenPosition;

            if (touch.phase == TouchPhase.Began && activeFinger < 0)
            {
                activeFinger = fingerId;
                touchStart = position;
                touchLast = position;
                gestureMoved = false;
            }
            else if (fingerId == activeFinger)
            {
                if (touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = position - touchLast;
                    if ((position - touchStart).sqrMagnitude > 20f * 20f)
                        gestureMoved = true;

                    if (gestureMoved)
                    {
                        StopNavigation();
                        Look(delta.x * lookSensitivity, delta.y * lookSensitivity);
                    }
                    touchLast = position;
                }
                else if (touch.phase == TouchPhase.Ended)
                {
                    if (!gestureMoved && (position - touchStart).sqrMagnitude < 20f * 20f)
                        HandleTap(position);
                    activeFinger = -1;
                }
                else if (touch.phase == TouchPhase.Canceled)
                {
                    activeFinger = -1;
                }
            }
        }
    }

    void HandleTap(Vector2 screenPosition)
    {
        Ray ray = activeCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, 30f))
        {
            ShowMessage("Здесь не за что зацепиться взглядом.");
            return;
        }

        Room013Clue clue = hit.collider.GetComponentInParent<Room013Clue>();
        if (clue != null)
        {
            ApproachObject(clue.transform, clue);
            return;
        }

        Room013Door door = hit.collider.GetComponentInParent<Room013Door>();
        if (door != null)
        {
            ApproachObject(door.transform, door);
            return;
        }

        if (hit.collider.gameObject.name == "Floor")
        {
            pendingInteraction = null;
            MoveTo(hit.point);
            ShowMessage(" ");
            return;
        }

        ShowMessage("Это пока нельзя осмотреть.");
    }

    void MoveTo(Vector3 destination)
    {
        if (!agent.isOnNavMesh)
        {
            ShowMessage("Навигация ещё не готова. Попробуйте немного позже.");
            return;
        }

        if (NavMesh.SamplePosition(destination, out NavMeshHit navHit, 1.5f, NavMesh.AllAreas))
        {
            agent.isStopped = false;
            if (!agent.SetDestination(navHit.position))
            {
                StopNavigation();
                ShowMessage("Не удалось построить маршрут.");
            }
        }
        else
        {
            ShowMessage("Туда нельзя пройти.");
        }
    }

    void ApproachObject(Transform target, Component interaction)
    {
        Vector3 flatDirection = target.position - transform.position;
        flatDirection.y = 0f;
        if (flatDirection.sqrMagnitude < 0.01f)
        {
            PerformInteraction(interaction);
            return;
        }

        flatDirection.Normalize();
        Vector3 desiredPoint = target.position - flatDirection * interactionDistance;
        if (!NavMesh.SamplePosition(desiredPoint, out NavMeshHit navHit, 2f, NavMesh.AllAreas))
        {
            ShowMessage("К этому предмету сейчас не подобраться.");
            return;
        }

        pendingInteraction = interaction;
        MoveTo(navHit.position);
    }

    void UpdateNavigation()
    {
        if (agent == null || !agent.enabled || !agent.isOnNavMesh || agent.isStopped)
            return;

        if (agent.pathPending) return;

        if (agent.pathStatus == NavMeshPathStatus.PathInvalid)
        {
            StopNavigation();
            pendingInteraction = null;
            ShowMessage("Не удалось найти свободный путь.");
            return;
        }

        if (agent.remainingDistance <= Mathf.Max(agent.stoppingDistance, stopDistance))
        {
            StopNavigation();
            if (pendingInteraction != null)
            {
                Component interaction = pendingInteraction;
                pendingInteraction = null;
                PerformInteraction(interaction);
            }
        }
    }

    void StopNavigation()
    {
        if (agent != null && agent.enabled && agent.isOnNavMesh)
            agent.isStopped = true;
    }

    void PerformInteraction(Component interaction)
    {
        Room013Clue clue = interaction as Room013Clue;
        if (clue != null)
        {
            clue.Inspect(this);
            return;
        }

        Room013Door door = interaction as Room013Door;
        if (door != null)
            door.TryOpen(this);
    }

    void Look(float dx, float dy)
    {
        transform.Rotate(Vector3.up, dx, Space.World);
        pitch = Mathf.Clamp(pitch - dy, -72f, 68f);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    public void Interact()
    {
        Ray ray = new Ray(view.position, view.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, 3.2f))
        {
            Component target = hit.collider.GetComponentInParent<Room013Clue>();
            if (target == null) target = hit.collider.GetComponentInParent<Room013Door>();
            if (target != null) PerformInteraction(target);
            else ShowMessage("Здесь пока нечего осматривать.");
        }
    }

    public void AddClue(string title, string clueMessage)
    {
        found = Mathf.Min(found + 1, 3);
        message = title + ": " + clueMessage;
        messageUntil = Time.time + 12f;
        if (found >= 3)
        {
            doorUnlocked = true;
            message += " Замок щёлкнул. Дверь разблокирована.";
        }
    }

    public void SetMessage(string value) => ShowMessage(value);

    void ShowMessage(string value)
    {
        message = value;
        messageUntil = Time.time + 7f;
    }

    void OnGUI()
    {
        Rect safe = Screen.safeArea;
        Rect guiSafe = new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
        GUI.BeginGroup(guiSafe);

        float width = guiSafe.width;
        float height = guiSafe.height;
        float scale = Mathf.Clamp(height / 900f, 0.85f, 1.3f);
        float margin = 16f * scale;
        float headerHeight = 66f * scale;

        GUI.color = new Color(0.035f, 0.045f, 0.06f, 0.82f);
        GUI.Box(new Rect(margin, margin, width - margin * 2f, headerHeight), GUIContent.none);
        GUI.color = new Color(0.96f, 0.91f, 0.82f, 1f);
        GUIStyle titleStyle = new GUIStyle(GUI.skin.label);
        titleStyle.alignment = TextAnchor.MiddleCenter;
        titleStyle.fontSize = Mathf.RoundToInt(15f * scale);
        titleStyle.fontStyle = FontStyle.Bold;
        GUI.Label(new Rect(margin + 8f, margin + 4f, width - margin * 2f - 16f, 22f * scale), "КОМНАТА 013", titleStyle);

        GUIStyle messageStyle = new GUIStyle(GUI.skin.label);
        messageStyle.alignment = TextAnchor.MiddleCenter;
        messageStyle.wordWrap = true;
        messageStyle.fontSize = Mathf.RoundToInt(11f * scale);
        messageStyle.normal.textColor = new Color(0.84f, 0.86f, 0.9f, 1f);
        string shownMessage = Time.time <= messageUntil ? message : "Коснитесь пола, чтобы пройти. Свайп — чтобы осмотреться.";
        GUI.Label(new Rect(margin + 12f, margin + 25f * scale, width - margin * 2f - 24f, 34f * scale), shownMessage, messageStyle);

        GUIStyle clueStyle = new GUIStyle(GUI.skin.label);
        clueStyle.fontSize = Mathf.RoundToInt(12f * scale);
        clueStyle.fontStyle = FontStyle.Bold;
        clueStyle.normal.textColor = new Color(0.94f, 0.91f, 0.84f, 1f);
        GUI.Label(new Rect(margin + 4f, margin + headerHeight + 8f * scale, 180f * scale, 24f * scale), "УЛИКИ   " + found + " / 3", clueStyle);

        GUI.EndGroup();
    }
}
