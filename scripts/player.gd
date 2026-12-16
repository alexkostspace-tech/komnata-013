extends CharacterBody3D

@export var move_speed: float = 3.2
@export var mouse_sensitivity: float = 0.0022
@export var touch_sensitivity: float = 0.004
@export var gravity: float = 18.0

var look_touch_id: int = -1
var touch_look_enabled := true
var game: Node
@onready var head: Node3D = $Head
@onready var camera: Camera3D = $Head/Camera3D

func _ready() -> void:
    add_to_group("player")
    game = get_tree().current_scene
    if not OS.has_feature("mobile"):
        Input.mouse_mode = Input.MOUSE_MODE_CAPTURED

func _unhandled_input(event: InputEvent) -> void:
    if event is InputEventMouseMotion and Input.mouse_mode == Input.MOUSE_MODE_CAPTURED:
        _rotate_view(event.relative * mouse_sensitivity)
    elif event is InputEventKey and event.pressed and event.keycode == KEY_ESCAPE:
        Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
    elif event is InputEventScreenTouch:
        if event.pressed and look_touch_id == -1 and event.position.x > get_viewport().size.x * 0.35:
            look_touch_id = event.index
        elif not event.pressed and event.index == look_touch_id:
            look_touch_id = -1
    elif event is InputEventScreenDrag and event.index == look_touch_id:
        _rotate_view(event.relative * touch_sensitivity)

func _rotate_view(delta: Vector2) -> void:
    rotate_y(-delta.x)
    head.rotate_x(-delta.y)
    head.rotation.x = clamp(head.rotation.x, deg_to_rad(-78), deg_to_rad(78))

func _physics_process(delta: float) -> void:
    var input_dir := Vector2(
        Input.get_action_strength("move_right") - Input.get_action_strength("move_left"),
        Input.get_action_strength("move_back") - Input.get_action_strength("move_forward")
    )
    var direction := (transform.basis * Vector3(input_dir.x, 0, input_dir.y)).normalized()
    velocity.x = direction.x * move_speed
    velocity.z = direction.z * move_speed
    if not is_on_floor():
        velocity.y -= gravity * delta
    else:
        velocity.y = 0.0
    move_and_slide()

func inspect_target() -> void:
    var from := camera.global_position
    var to := from + (-camera.global_transform.basis.z * 3.2)
    var query := PhysicsRayQueryParameters3D.create(from, to)
    query.exclude = [self]
    var hit := get_world_3d().direct_space_state.intersect_ray(query)
    if hit and hit.collider.has_meta("clue_id"):
        if game and game.has_method("interact"):
            game.interact(str(hit.collider.get_meta("clue_id")))
    elif hit and hit.collider.has_meta("door_handle"):
        if game and game.has_method("try_open_door"):
            game.try_open_door()
    elif game and game.has_method("show_hint"):
        game.show_hint("Здесь пока нечего осматривать.")
