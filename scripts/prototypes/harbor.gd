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
## Milestone 1.95 (--C2): modeled Nell and Tovan replace the sprites above, which stay hidden.
var figures: Array[Node3D] = []
@onready var mira := $Mira as CharacterBody3D
@onready var camera: Camera3D = $Camera
@onready var dialogue: DialogueBox = $DialogueBox
@onready var hud: Hud = $HUD
@onready var prompt: Label = $HUD/Prompt


func panel(pad: int) -> StyleBoxFlat:
	var box := StyleBoxFlat.new()
	box.bg_color = Color("112232ef")
	box.set_border_width_all(1)
	box.border_color = Color("e6b676")
	box.set_corner_radius_all(4)
	box.shadow_size = 3
	box.shadow_color = Color("16132670")
	box.content_margin_left = pad * 2
	box.content_margin_right = pad * 2
	box.content_margin_top = pad
	box.content_margin_bottom = pad
	return box


func _ready() -> void:
	$HUD/Keys.hide()
	$HUD/Controls.hide()
	$HUD/Objective.add_theme_stylebox_override("panel", panel(6))
	$HUD/Objective.size.x = 204
	$HUD/Objective/VBox/Header.text = "◆   PORT CALLOWAY"
	$HUD/Objective/VBox/Header.add_theme_color_override("font_color", Color("ffd18d"))
	var box := panel(8)
	box.bg_color = Color("102033fa")
	box.border_width_top = 2
	$DialogueBox/Panel.add_theme_stylebox_override("panel", box)
	$DialogueBox/Panel.visibility_changed.connect(
		func() -> void:
			if dialogue.is_open:
				create_tween().tween_property($DialogueBox/Panel, "modulate:a", 1.0, 0.15).from(
					0.25
				)
	)
	$DialogueBox/Panel/VBox/Body.add_theme_color_override("font_color", Color("fff2db"))
	$DialogueBox/Panel/VBox/Hint.add_theme_color_override("font_color", Color("94ded8"))
	prompt.add_theme_stylebox_override("normal", panel(4))
	prompt.add_theme_constant_override("outline_size", 0)
	prompt.add_theme_font_size_override("font_size", 11)
	for i in 2:
		var tex: Texture2D = [
			preload("res://art/port/nell_idle.png"), preload("res://art/port/tovan_idle.png")
		][i]
		var person: Sprite3D = $Quay.cutout(
			tex, POINTS[i], tex.get_width() * (0.023 if i == 0 else 0.025)
		)
		person.hframes = 5
		person.billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
		person.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
		var shadow: Sprite3D = $Quay.cutout(
			preload("res://art/battle/fx_shadow.png"), POINTS[i] + Vector3.UP * 0.03, 1.45
		)
		shadow.offset = Vector2.ZERO
		shadow.rotation.x = -PI / 2
		shadow.alpha_cut = SpriteBase3D.ALPHA_CUT_DISABLED
		person.modulate = Color.WHITE
		cast.append(person)
		if "--C2" in OS.get_cmdline_user_args():
			person.visible = false
			var model := (
				load("res://art/characters/%s.glb" % ["nell", "tovan"][i]) as PackedScene
			).instantiate() as Node3D
			for part: MeshInstance3D in model.find_children("*", "MeshInstance3D", true, false):
				part.layers = 3
			model.position = POINTS[i]
			model.rotation.y = [-0.35, 0.3][i]
			$Quay.add_child(model)
			figures.append(model)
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
	return Vector3(clampf(p.x, -9.8, 19.2), p.y + 1.68, clampf(p.z, -1, 6.4)) + camera.basis.z * 25


func _process(delta: float) -> void:
	elapsed += delta
	for i in cast.size():
		var npc := cast[i]
		if dialogue.is_open and focus == i:
			npc.frame = 2 if mira.position.x < npc.position.x else 3
		elif i == 0:
			npc.frame = 3 if fmod(elapsed, 5.2) > 3.6 else int(sin(elapsed * 3) > 0.25)
		else:
			npc.frame = 4 if fmod(elapsed, 7.5) > 6.95 else int(sin(elapsed * 1.9) > 0.0)
	for i in figures.size():
		var figure := figures[i]
		var rest: float = [-0.35, 0.3][i]
		if dialogue.is_open and focus == i:
			var to := mira.position - figure.position
			rest = atan2(to.x, to.z)
		figure.rotation.y = lerp_angle(figure.rotation.y, rest, 1 - exp(-6 * delta))
		figure.scale.y = 1.0 + 0.008 * sin(elapsed * (2.2 if i == 0 else 1.6) + i)
	$HUD/Objective.visible = not dialogue.is_open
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
	if not $HUD/Keys.visible:
		return
	$HUD/Keys.text = (
		("X  Blade     Y  Lens" if InputHints.uses_gamepad else "Q  Blade     C  Lens")
		+ (
			"  ·  Ortho"
			if camera.projection == Camera3D.PROJECTION_ORTHOGONAL
			else "  ·  Perspective"
		)
		+ (
			"\n%s  ·  %d FPS  ·  %d°  ·  %s"
			% [
				RenderingServer.get_current_rendering_method(),
				Engine.get_frames_per_second(),
				-camera.rotation_degrees.x,
				"Armed" if $Mira.equipped else "Unarmed"
			]
		)
	)


func _unhandled_input(event: InputEvent) -> void:
	if dialogue.is_open or not event.is_pressed() or event.is_echo():
		return
	var key: int = event.keycode if event is InputEventKey else KEY_NONE
	var button: int = event.button_index if event is InputEventJoypadButton else JOY_BUTTON_INVALID
	if key == KEY_F3:
		$HUD/Keys.visible = not $HUD/Keys.visible
		$HUD/Controls.visible = $HUD/Keys.visible
	elif key == KEY_Q or button == JOY_BUTTON_X:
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
