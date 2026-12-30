extends Node3D

const Story = preload("res://scripts/harbor.gd")
const ECHO: Array[Dictionary] = [
	{
		"speaker": "Mira",
		"text": "A tide gauge? The brass is cold, but the glass just warmed up under my hand."
	},
	{
		"speaker": "Mira",
		"text": "Three knocks. That's the courier call for a house with no bell. Who's down there?"
	}
]
const NELL := Vector3(7.15, 0, -0.84)
const TOVAN := Vector3(-13.6, 2.4, 0.45)
const GAUGE := Vector3(9.5, 0, 9.36)
const POINTS := [NELL, TOVAN, GAUGE]
var focus := -1
var met := false
var arrived := false
var discovered := false
var elapsed := 0.0
var cast: Array[Sprite3D] = []
@onready var mira := $Mira as CharacterBody3D
@onready var camera: Camera3D = $Camera
@onready var dialogue: DialogueBox = $DialogueBox
@onready var hud: Hud = $HUD
@onready var prompt: Label = $HUD/Prompt


func _ready() -> void:
	for i in 2:
		var person: Sprite3D = $Quay.cutout(
			[preload("res://art/nell.png"), preload("res://art/tovan.png")][i], POINTS[i], 2.72
		)
		person.hframes = 2
		person.modulate = Color.WHITE
		cast.append(person)
		$Quay.barrier(POINTS[i] + Vector3.UP, Vector3(0.72, 2, 0.6))
	var motes := CPUParticles3D.new()
	motes.amount = 65
	motes.lifetime = 6
	motes.preprocess = 6
	motes.emission_shape = CPUParticles3D.EMISSION_SHAPE_BOX
	motes.emission_box_extents = Vector3(15, 2, 4)
	motes.position = Vector3(0, 2, 2)
	motes.gravity = Vector3(0.15, 0.08, 0)
	var dust := QuadMesh.new()
	dust.size = Vector2.ONE * 0.045
	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.albedo_color = Color("ffe593")
	dust.material = mat
	motes.mesh = dust
	add_child(motes)
	dialogue.finished.connect(_finish)
	hud.set_objective(Story.OBJECTIVE_START)
	camera.position = target()


func target() -> Vector3:
	var p := mira.position
	return Vector3(clampf(p.x, -8.8, 10.8), p.y + 1.68, clampf(p.z, -1, 6.4)) + camera.basis.z * 25


func _process(delta: float) -> void:
	elapsed += delta
	for npc in cast:
		npc.frame = int(elapsed * 1.5) % 2
	camera.position = camera.position.lerp(target(), 1 - exp(-7 * delta))
	$Sky/Bay.position.x = -32 - camera.position.x * 2
	if not arrived and mira.position.x >= 3:
		arrived = true
		hud.set_objective(Story.OBJECTIVE_FIND_NELL)
	focus = -1
	for i in POINTS.size():
		if mira.position.distance_to(POINTS[i]) < 1.85:
			focus = i
	prompt.visible = focus >= 0 and not dialogue.is_open
	if prompt.visible:
		prompt.text = (
			InputHints.interact_label() + ["  Talk · Nell", "  Talk · Tovan", "  Inspect"][focus]
		)
		prompt.reset_size()
		prompt.position = (
			camera.unproject_position(POINTS[focus] + Vector3.UP * (3.4 if focus == 2 else 2.55))
			- prompt.size / 2
		)
	$HUD/Keys.text = (
		("X  Blade     Y  Lens" if InputHints.uses_gamepad else "Q  Blade     C  Lens")
		+ (
			"  ·  Ortho"
			if camera.projection == Camera3D.PROJECTION_ORTHOGONAL
			else "  ·  Perspective"
		)
	)


func _unhandled_input(event: InputEvent) -> void:
	if dialogue.is_open or not event.is_pressed() or event.is_echo():
		return
	var key: int = event.keycode if event is InputEventKey else KEY_NONE
	var button: int = event.button_index if event is InputEventJoypadButton else JOY_BUTTON_INVALID
	if key == KEY_Q or button == JOY_BUTTON_X:
		$Mira.equipped = not $Mira.equipped
	elif key == KEY_C or button == JOY_BUTTON_Y:
		camera.projection = (
			Camera3D.PROJECTION_PERSPECTIVE
			if camera.projection == Camera3D.PROJECTION_ORTHOGONAL
			else Camera3D.PROJECTION_ORTHOGONAL
		)
	elif event.is_action_pressed("interact") and focus >= 0:
		$Mira.locked = true
		var d: Vector3 = POINTS[focus] - mira.position
		$Mira/Look.pose(Vector2(d.x, d.z), $Mira.equipped, 0)
		match focus:
			0:
				dialogue.open(Story.REPEAT_TALK if met else Story.FIRST_TALK)
			1:
				dialogue.open(Story.TOVAN_ENCOUNTER if met else Story.TOVAN_EARLY)
			2:
				dialogue.open(ECHO)
	else:
		return
	get_viewport().set_input_as_handled()


func _finish() -> void:
	$Mira.locked = false
	match focus:
		0:
			met = true
			hud.set_objective(Story.OBJECTIVE_SEAWALL)
		1:
			if met:
				GameState.talked_to_nell = true
				GameState.enter_seawall()
		2:
			discovered = true
			$Quay.lens.scale = Vector3.ONE * 1.45
