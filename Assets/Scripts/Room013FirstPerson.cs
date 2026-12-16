using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Room013FirstPerson : MonoBehaviour
{
    public float moveSpeed = 2.8f;
    public float lookSensitivity = 2.0f;
    CharacterController motor;
    Transform view;
    Camera activeCamera;
    float pitch;
    float verticalSpeed;
    string message = "Осмотритесь. Найдите три предмета на столе.";
    int found;
    bool doorUnlocked;
    bool doorOpened;
    int lookFinger = -1;
    int moveFinger = -1;
    Vector2 moveStart;
    Vector2 moveCurrent;
    Vector2 lookLast;
    const float JoystickRadius = 92f;
    int lastScreenWidth;
    int lastScreenHeight;

    public int Found => found;
    public bool DoorUnlocked => doorUnlocked;
    public bool DoorOpened => doorOpened;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        activeCamera = GetComponentInChildren<Camera>();
        if (activeCamera == null)
        {
            Debug.LogError("Room013: player camera is missing.");
            enabled = false;
            return;
        }

        view = activeCamera.transform;
        activeCamera.enabled = true;
        activeCamera.rect = new Rect(0f,0f,1f,1f);
        activeCamera.targetDisplay = 0;
        activeCamera.cullingMask = ~0;
        activeCamera.useOcclusionCulling = false;
        activeCamera.ResetAspect();
        lastScreenWidth = Screen.width;
        lastScreenHeight = Screen.height;

        // Start by looking slightly down at the three clues on the desk.
        pitch = 16f;
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
        Debug.Log("Room013: FirstPerson ready. Screen=" + Screen.width + "x" + Screen.height +
                  " safeArea=" + Screen.safeArea + " cameraRect=" + activeCamera.rect);
    }

    void Update()
    {
        if (activeCamera != null && (lastScreenWidth != Screen.width || lastScreenHeight != Screen.height))
        {
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            activeCamera.rect = new Rect(0f,0f,1f,1f);
            activeCamera.ResetAspect();
            Debug.Log("Room013: display resized to " + Screen.width + "x" + Screen.height);
        }

        if (Application.isMobilePlatform)
        {
            HandleTouchLook();
            Vector2 movement = GetMobileMovement();
            Vector3 direction = transform.right * movement.x + transform.forward * movement.y;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            verticalSpeed = motor.isGrounded ? -1f : verticalSpeed - 18f * Time.deltaTime;
            motor.Move((direction * moveSpeed + Vector3.up * verticalSpeed) * Time.deltaTime);
        }
        else
        {
            float horizontal = Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            Vector3 direction = transform.right * horizontal + transform.forward * vertical;
            if (direction.sqrMagnitude > 1f) direction.Normalize();
            verticalSpeed = motor.isGrounded ? -1f : verticalSpeed - 18f * Time.deltaTime;
            motor.Move((direction * moveSpeed + Vector3.up * verticalSpeed) * Time.deltaTime);

            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            if (Input.GetMouseButton(1)) Look(mouseX * 4f, mouseY * 4f);
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) Interact();
        }
    }

    Vector2 GetMobileMovement()
    {
        if (moveFinger < 0) return Vector2.zero;
        Vector2 delta = moveCurrent - moveStart;
        Vector2 value = Vector2.ClampMagnitude(delta / JoystickRadius, 1f);
        return new Vector2(value.x, value.y);
    }

    void HandleTouchLook()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);
            if (touch.phase == TouchPhase.Began)
            {
                if (touch.position.x < Screen.width * .45f && moveFinger < 0)
                {
                    moveFinger = touch.fingerId;
                    moveStart = touch.position;
                    moveCurrent = touch.position;
                }
                else if (touch.position.x >= Screen.width * .45f && lookFinger < 0)
                {
                    lookFinger = touch.fingerId;
                    lookLast = touch.position;
                }
            }
            else if (touch.fingerId == moveFinger)
            {
                if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                    moveCurrent = touch.position;
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    moveFinger = -1;
            }
            else if (touch.fingerId == lookFinger)
            {
                if (touch.phase == TouchPhase.Moved)
                {
                    Vector2 delta = touch.position - lookLast;
                    Look(delta.x * .12f, delta.y * .12f);
                    lookLast = touch.position;
                }
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                    lookFinger = -1;
            }
        }
    }

    void Look(float dx, float dy)
    {
        transform.Rotate(Vector3.up, dx * lookSensitivity, Space.World);
        pitch = Mathf.Clamp(pitch - dy * lookSensitivity, -78f, 78f);
        view.localRotation = Quaternion.Euler(pitch, 0f, 0f);
    }

    public void Interact()
    {
        if (Physics.Raycast(view.position, view.forward, out RaycastHit hit, 2.8f))
        {
            var clue = hit.collider.GetComponent<Room013Clue>();
            if (clue) { clue.Inspect(this); return; }
            var door = hit.collider.GetComponent<Room013Door>();
            if (door) { door.TryOpen(this); return; }
        }
        message = "Здесь пока нечего осматривать.";
    }

    public void AddClue(string title, string clueMessage)
    {
        found++;
        message = title + ": " + clueMessage;
        if (found >= 3)
        {
            doorUnlocked = true;
            message += " Замок щёлкнул. Дверь открыта.";
        }
    }

    public void SetMessage(string value) => message = value;

    void OnGUI()
    {
        Rect safe = Screen.safeArea;
        // Screen.safeArea uses bottom-left origin; IMGUI uses top-left.
        Rect guiSafe = new Rect(safe.x, Screen.height - safe.yMax, safe.width, safe.height);
        GUI.BeginGroup(guiSafe);

        float width = guiSafe.width;
        float height = guiSafe.height;
        float scale = Mathf.Clamp(height / 900f, .82f, 1.25f);
        float margin = 18f * scale;
        float panelHeight = 82f * scale;

        GUI.color = new Color(.94f,.95f,.98f,1f);
        GUI.Box(new Rect(margin, margin, width - margin * 2f, panelHeight),
            "КОМНАТА 013\n" + message);
        GUI.Label(new Rect(margin + 8f, margin + panelHeight + 8f, 220f * scale, 28f * scale),
            "Улики: " + found + "/3");

        float buttonWidth = 142f * scale;
        float buttonHeight = 58f * scale;
        if (GUI.Button(new Rect(width - buttonWidth - margin,
            height - buttonHeight - margin, buttonWidth, buttonHeight), "ОСМОТРЕТЬ"))
            Interact();

        if (Application.isMobilePlatform)
        {
            float radius = 48f * scale;
            float centerX = 76f * scale;
            float centerY = height - 82f * scale;
            GUI.color = new Color(.12f,.16f,.22f,.82f);
            GUI.Box(new Rect(centerX-radius,centerY-radius,radius*2f,radius*2f), "");
            GUI.color = new Color(.95f,.96f,1f,.95f);
            GUI.Box(new Rect(centerX-18f*scale,centerY-18f*scale,36f*scale,36f*scale),
                moveFinger >= 0 ? "●" : "·");
            GUI.color = new Color(.88f,.91f,.96f,.9f);
            GUI.Label(new Rect(width*.40f,height-48f*scale,
                width*.52f,34f*scale),"Слева — движение. Справа — осмотр.");
        }

        // Small center reticle helps aim at clues and the door.
        GUI.color = new Color(1f,1f,1f,.85f);
        float cx = width * .5f;
        float cy = height * .5f;
        GUI.Label(new Rect(cx-8f,cy-14f,20f,28f), "·");

        GUI.color = Color.white;

        GUI.EndGroup();
    }
}
