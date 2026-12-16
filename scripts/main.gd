extends Node3D

const PLAYER_SCENE := preload("res://scenes/player.tscn")
const ROOM_SIZE := Vector3(8.0, 3.2, 8.0)

var player: CharacterBody3D
var hud_label: Label
var clue_count := 0
var found_clues: Dictionary = {}
var door_open := false
var hint_timer := 0.0
var exit_hinge: Node3D

func _ready() -> void:
    _build_room()
    _build_lighting()
    _build_objects()
    _spawn_player()
    _build_hud()
    show_hint("Комната 013. Найди три улики. Не доверяй отражению.")

func _process(delta: float) -> void:
    if hint_timer > 0.0:
        hint_timer -= delta
        if hint_timer <= 0.0 and hud_label:
            hud_label.text = "Найди три улики, чтобы открыть дверь."

func _material(color: Color, roughness := 0.8, metallic := 0.0) -> StandardMaterial3D:
    var mat := StandardMaterial3D.new()
    mat.albedo_color = color
    mat.roughness = roughness
    mat.metallic = metallic
    return mat

func _box(parent: Node3D, name: String, size: Vector3, pos: Vector3, mat: Material, collision := true) -> StaticBody3D:
    var body := StaticBody3D.new()
    body.name = name
    body.position = pos
    parent.add_child(body)
    var mesh_instance := MeshInstance3D.new()
    var mesh := BoxMesh.new()
    mesh.size = size
    mesh_instance.mesh = mesh
    mesh_instance.material_override = mat
    body.add_child(mesh_instance)
    if collision:
        var shape := CollisionShape3D.new()
        var box_shape := BoxShape3D.new()
        box_shape.size = size
        shape.shape = box_shape
        body.add_child(shape)
    return body

func _build_room() -> void:
    var floor_mat := _material(Color("#292b31"))
    var wall_mat := _material(Color("#34343a"))
    var ceiling_mat := _material(Color("#20232b"))
    _box(self, "Floor", Vector3(8, 0.2, 8), Vector3(0, -0.1, 0), floor_mat)
    _box(self, "Ceiling", Vector3(8, 0.2, 8), Vector3(0, 3.2, 0), ceiling_mat)
    # Leave a real doorway opening in the back wall; a full wall here would trap the player.
    _box(self, "BackWallLeft", Vector3(3.3, 3.2, 0.2), Vector3(-2.35, 1.5, -4), wall_mat)
    _box(self, "BackWallRight", Vector3(3.3, 3.2, 0.2), Vector3(2.35, 1.5, -4), wall_mat)
    _box(self, "BackWallHeader", Vector3(1.4, 0.65, 0.2), Vector3(0, 2.875, -4), wall_mat)
    _box(self, "FrontWall", Vector3(8, 3.2, 0.2), Vector3(0, 1.5, 4), wall_mat)
    _box(self, "LeftWall", Vector3(0.2, 3.2, 8), Vector3(-4, 1.5, 0), wall_mat)
    _box(self, "RightWall", Vector3(0.2, 3.2, 8), Vector3(4, 1.5, 0), wall_mat)

func _build_lighting() -> void:
    var world := WorldEnvironment.new()
    var env := Environment.new()
    env.background_mode = Environment.BG_SKY
    env.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
    env.ambient_light_color = Color("#596274")
    env.ambient_light_energy = 0.22
    env.tonemap_mode = Environment.TONE_MAPPER_FILMIC
    env.glow_enabled = true
    world.environment = env
    add_child(world)
    var warm := OmniLight3D.new()
    warm.position = Vector3(-1.3, 2.75, 0.2)
    warm.light_color = Color("#ffbd78")
    warm.light_energy = 1.8
    warm.omni_range = 7.0
    warm.shadow_enabled = true
    add_child(warm)
    var cold := SpotLight3D.new()
    cold.position = Vector3(2.7, 2.8, -2.7)
    cold.rotation_degrees = Vector3(-35, 0, 0)
    cold.light_color = Color("#7ba9d8")
    cold.light_energy = 2.2
    cold.spot_range = 8.0
    cold.spot_angle = 48.0
    add_child(cold)

func _build_objects() -> void:
    var wood := _material(Color("#4b3027"))
    var brass := _material(Color("#9b7544"), 0.35, 0.65)
    var dark := _material(Color("#11151d"))
    var paper := _material(Color("#d1c4a5"))
    _box(self, "Desk", Vector3(2.0, 0.16, 0.85), Vector3(0, 0.92, -1.25), wood)
    for x in [-0.82, 0.82]:
        for z in [-1.55, -0.95]:
            _box(self, "DeskLeg", Vector3(0.12, 0.9, 0.12), Vector3(x, 0.45, z), wood)
    _make_clue("Recorder", Vector3(-0.58, 1.12, -1.22), Vector3(0.32, 0.12, 0.2), dark, "recorder")
    _make_clue("Photograph", Vector3(0.0, 1.12, -1.2), Vector3(0.3, 0.025, 0.22), paper, "photo")
    _make_clue("Map", Vector3(0.57, 1.12, -1.2), Vector3(0.34, 0.025, 0.24), paper, "map")
    # Mirror on the right wall; the personalized portrait will be supplied later.
    var mirror := _box(self, "MirrorFrame", Vector3(0.12, 2.0, 1.25), Vector3(3.82, 1.55, -0.8), brass)
    var glass := MeshInstance3D.new()
    var glass_mesh := BoxMesh.new()
    glass_mesh.size = Vector3(0.035, 1.78, 1.05)
    glass.mesh = glass_mesh
    glass.material_override = _material(Color("#456070"), 0.12, 0.5)
    glass.position = Vector3(-0.075, 0, 0)
    mirror.add_child(glass)
    _build_exit_door(_material(Color("#29211e")), brass)
    var sign_body := _box(self, "RoomNumber", Vector3(0.7, 0.28, 0.035), Vector3(0, 2.75, -3.87), dark, false)
    var sign_label := Label3D.new()
    sign_label.text = "013"
    sign_label.font_size = 64
    sign_label.position = Vector3(0, 0, 0.025)
    sign_label.modulate = Color("#d5b98a")
    sign_body.add_child(sign_label)

func _build_exit_door(door_mat: Material, handle_mat: Material) -> void:
    # A real hinge pivot: the door swings from its left edge instead of rotating around its centre.
    exit_hinge = Node3D.new()
    exit_hinge.name = "ExitDoorHinge"
    exit_hinge.position = Vector3(-0.625, 0.0, -3.86)
    add_child(exit_hinge)

    var door_body := StaticBody3D.new()
    door_body.name = "ExitDoor"
    door_body.position = Vector3(0.625, 1.25, 0.0)
    exit_hinge.add_child(door_body)

    var door_mesh := MeshInstance3D.new()
    var door_box := BoxMesh.new()
    door_box.size = Vector3(1.25, 2.5, 0.12)
    door_mesh.mesh = door_box
    door_mesh.material_override = door_mat
    door_body.add_child(door_mesh)

    var door_collision := CollisionShape3D.new()
    var door_shape := BoxShape3D.new()
    door_shape.size = Vector3(1.25, 2.5, 0.12)
    door_collision.shape = door_shape
    door_body.add_child(door_collision)

    var handle := StaticBody3D.new()
    handle.name = "DoorHandle"
    handle.position = Vector3(1.05, 1.15, 0.085)
    handle.set_meta("door_handle", true)
    exit_hinge.add_child(handle)

    var handle_mesh := MeshInstance3D.new()
    var handle_box := BoxMesh.new()
    handle_box.size = Vector3(0.07, 0.07, 0.08)
    handle_mesh.mesh = handle_box
    handle_mesh.material_override = handle_mat
    handle.add_child(handle_mesh)

    var handle_collision := CollisionShape3D.new()
    var handle_shape := BoxShape3D.new()
    handle_shape.size = Vector3(0.12, 0.14, 0.14)
    handle_collision.shape = handle_shape
    handle.add_child(handle_collision)

func _make_clue(clue_name: String, pos: Vector3, size: Vector3, mat: Material, clue_id: String) -> void:
    var body := _box(self, clue_name, size, pos, mat)
    body.set_meta("clue_id", clue_id)

func _spawn_player() -> void:
    player = PLAYER_SCENE.instantiate()
    player.position = Vector3(0, 0.05, 2.35)
    add_child(player)

func _build_hud() -> void:
    var layer := CanvasLayer.new()
    add_child(layer)
    var panel := PanelContainer.new()
    panel.anchor_left = 0.5
    panel.anchor_right = 0.5
    panel.anchor_top = 0.035
    panel.offset_left = -300
    panel.offset_right = 300
    panel.offset_bottom = 72
    layer.add_child(panel)
    hud_label = Label.new()
    hud_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
    hud_label.vertical_alignment = VERTICAL_ALIGNMENT_CENTER
    hud_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
    hud_label.add_theme_font_size_override("font_size", 19)
    panel.add_child(hud_label)
    var inspect := Button.new()
    inspect.text = "ОСМОТРЕТЬ"
    inspect.anchor_left = 1.0
    inspect.anchor_top = 1.0
    inspect.anchor_right = 1.0
    inspect.anchor_bottom = 1.0
    inspect.offset_left = -190
    inspect.offset_top = -88
    inspect.offset_right = -24
    inspect.offset_bottom = -28
    inspect.pressed.connect(func(): player.inspect_target())
    layer.add_child(inspect)
    _add_move_button(layer, "▲", "move_forward", Vector2(92, -174))
    _add_move_button(layer, "▼", "move_back", Vector2(92, -92))
    _add_move_button(layer, "◀", "move_left", Vector2(12, -92))
    _add_move_button(layer, "▶", "move_right", Vector2(172, -92))

func _add_move_button(layer: CanvasLayer, caption: String, action: String, offset: Vector2) -> void:
    var button := Button.new()
    button.text = caption
    button.anchor_left = 0.0
    button.anchor_top = 1.0
    button.anchor_right = 0.0
    button.anchor_bottom = 1.0
    button.offset_left = offset.x
    button.offset_top = offset.y - 64
    button.offset_right = offset.x + 64
    button.offset_bottom = offset.y
    button.button_down.connect(func(): Input.action_press(action))
    button.button_up.connect(func(): Input.action_release(action))
    layer.add_child(button)

func interact(clue_id: String) -> void:
    if found_clues.has(clue_id):
        show_hint("Ты уже осмотрел эту улику.")
        return
    found_clues[clue_id] = true
    clue_count += 1
    match clue_id:
        "recorder":
            show_hint("Диктофон: «Если ты слышишь это — зеркало уже запомнило тебя…»")
        "photo":
            show_hint("На снимке — эта же комната. Но в зеркале на фото кто-то стоит за твоей спиной.")
        "map":
            show_hint("На карте отмечена дверь. Рядом от руки написано: «Три свидетельства — один выход».")
        _:
            show_hint("Ты нашёл улику.")
    if clue_count >= 3:
        door_open = true
        show_hint("Щёлкнул замок. Дверь теперь можно открыть. Но сначала посмотри в зеркало.")

func try_open_door() -> void:
    if not door_open:
        show_hint("Дверь заперта. На замке три пустых деления — найди три улики.")
        return
    if exit_hinge and not exit_hinge.is_queued_for_deletion():
        show_hint("Дверь открывается. За ней — темнота…")
        var tween := create_tween()
        tween.tween_property(exit_hinge, "rotation:y", deg_to_rad(-88), 1.15).set_trans(Tween.TRANS_SINE).set_ease(Tween.EASE_IN_OUT)
        door_open = false

func show_hint(message: String) -> void:
    if hud_label:
        hud_label.text = message
        hint_timer = 8.0
