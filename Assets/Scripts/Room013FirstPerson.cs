using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class Room013FirstPerson : MonoBehaviour
{
    public float moveSpeed = 2.8f;
    public float lookSensitivity = 2.0f;
    CharacterController motor;
    Transform view;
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

    public int Found => found;
    public bool DoorUnlocked => doorUnlocked;
    public bool DoorOpened => doorOpened;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        var camera = GetComponentInChildren<Camera>();
        if (camera == null)
        {
            Debug.LogError("Room013: player camera is missing.");
            enabled = false;
            return;
        }
        view = camera.transform;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = false;
    }

    void Update()
    {
        Vector2 movement = Vector2.zero;
        if (Application.isMobilePlatform)
        {
            movement = GetMobileMovement();
            HandleTouchLook();
        }
        else
        {
            movement.x = Input.GetAxisRaw("Horizontal");
            movement.y = Input.GetAxisRaw("Vertical");
            if (Input.GetMouseButton(1)) Look(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
            if (Input.GetKeyDown(KeyCode.E)) Interact();
        }

        Vector3 move = transform.right * movement.x + transform.forward * movement.y;
        if (move.sqrMagnitude > 1f) move.Normalize();
        if (motor.isGrounded && verticalSpeed < 0f) verticalSpeed = -1f;
        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        motor.Move((move * moveSpeed + Vector3.up * verticalSpeed) * Time.deltaTime);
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
        // Keep all HUD elements inside Android's safe area (notches and camera cutouts).
        Rect safe = Screen.safeArea;
        GUI.BeginGroup(safe);

        float width = safe.width;
        float height = safe.height;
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
            GUI.color = new Color(.12f,.16f,.22f,.72f);
            GUI.Box(new Rect(centerX-radius,centerY-radius,radius*2f,radius*2f), "");
            GUI.color = new Color(.88f,.91f,.96f,.9f);
            GUI.Box(new Rect(centerX-18f*scale,centerY-18f*scale,36f*scale,36f*scale),
                moveFinger >= 0 ? "●" : "·");
            GUI.color = new Color(.88f,.91f,.96f,.8f);
            GUI.Label(new Rect(width*.48f,height-46f*scale,
                width*.45f,34f*scale),"Проведите пальцем, чтобы осмотреться");
        }

        GUI.EndGroup();
    }
}
