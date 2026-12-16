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
    float lookTouchX, lookTouchY;
    int lookFinger = -1;

    public int Found => found;
    public bool DoorUnlocked => doorUnlocked;
    public bool DoorOpened => doorOpened;

    void Awake()
    {
        motor = GetComponent<CharacterController>();
        view = GetComponentInChildren<Camera>().transform;
        Cursor.lockState = CursorLockMode.Locked;
    }

    void Update()
    {
        float x = Input.GetAxisRaw("Horizontal");
        float z = Input.GetAxisRaw("Vertical");
        Vector3 move = transform.right*x + transform.forward*z;
        if (move.sqrMagnitude > 1) move.Normalize();
        if (motor.isGrounded && verticalSpeed < 0) verticalSpeed = -1;
        verticalSpeed += Physics.gravity.y*Time.deltaTime;
        motor.Move((move*moveSpeed + Vector3.up*verticalSpeed)*Time.deltaTime);

        if (Input.GetMouseButton(1))
            Look(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y"));
        if (Input.GetKeyDown(KeyCode.E)) Interact();

        // Touch: left half moves; right half looks.
        for (int i=0;i<Input.touchCount;i++)
        {
            Touch t=Input.GetTouch(i);
            if (t.phase==TouchPhase.Began && t.position.x>Screen.width*.45f) lookFinger=t.fingerId;
            if (t.fingerId==lookFinger && t.phase==TouchPhase.Moved)
                Look(t.deltaPosition.x*.12f,t.deltaPosition.y*.12f);
            if (t.phase==TouchPhase.Ended && t.fingerId==lookFinger) lookFinger=-1;
        }
    }

    void Look(float dx,float dy)
    {
        transform.Rotate(Vector3.up,dx*lookSensitivity,Space.World);
        pitch=Mathf.Clamp(pitch-dy*lookSensitivity,-78,78);
        view.localRotation=Quaternion.Euler(pitch,0,0);
    }

    public void Interact()
    {
        if (Physics.Raycast(view.position,view.forward,out RaycastHit hit,2.8f))
        {
            var clue=hit.collider.GetComponent<Room013Clue>();
            if (clue) { clue.Inspect(this); return; }
            var door=hit.collider.GetComponent<Room013Door>();
            if (door) { door.TryOpen(this); return; }
        }
        message="Здесь пока нечего осматривать.";
    }

    public void AddClue(string title,string clueMessage)
    {
        found++;
        message=title+": "+clueMessage;
        if(found>=3) { doorUnlocked=true; message+=" Замок щёлкнул. Дверь открыта."; }
    }

    public void SetMessage(string value) => message=value;

    void OnGUI()
    {
        GUI.color=new Color(1,1,1,.92f);
        GUI.Box(new Rect(16,16,Mathf.Min(Screen.width-32,520),76), "КОМНАТА 013\n"+message);
        GUI.Label(new Rect(20,96,220,30), "Улики: "+found+"/3");
        if (GUI.Button(new Rect(Screen.width-150,Screen.height-90,130,64),"ОСМОТРЕТЬ  [E]")) Interact();
        if (Application.isMobilePlatform)
        {
            float y=Screen.height-190;
            if(GUI.RepeatButton(new Rect(22,y+60,58,58),"↑")) motor.Move(transform.forward*moveSpeed*Time.deltaTime);
            if(GUI.RepeatButton(new Rect(22,y+120,58,58),"↓")) motor.Move(-transform.forward*moveSpeed*Time.deltaTime);
            if(GUI.RepeatButton(new Rect(82,y+120,58,58),"→")) motor.Move(transform.right*moveSpeed*Time.deltaTime);
            if(GUI.RepeatButton(new Rect(-38,y+120,58,58),"←")) motor.Move(-transform.right*moveSpeed*Time.deltaTime);
        }
    }
}
