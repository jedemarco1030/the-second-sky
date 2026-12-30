extends Node3D

var actor := Sprite3D.new()
var blade := Sprite3D.new()
var shade := Sprite3D.new()
var row := 0
var elapsed := 0.0


func _ready() -> void:
	shade.texture = preload("res://art/battle/fx_shadow.png")
	shade.rotation.x = -PI / 2
	shade.pixel_size = 0.036
	shade.scale.y = 2.0
	shade.position.y = 0.035
	add_child(shade)
	actor.texture = preload("res://art/port/stride_cycle.png")
	actor.hframes = 11
	actor.vframes = 3
	actor.offset.y = 48
	actor.pixel_size = 0.023
	blade.texture = preload("res://art/port/saber.png")
	blade.pixel_size = 0.022
	actor.billboard = BaseMaterial3D.BILLBOARD_FIXED_Y
	for part: Sprite3D in [actor, blade]:
		part.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_ON
		part.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
		part.alpha_cut = SpriteBase3D.ALPHA_CUT_DISCARD
		add_child(part)
	var args := OS.get_cmdline_user_args()
	if "--C" in args:
		switch_model()
	pose(Vector2.ZERO, false, 0)


const Courier = preload("res://scripts/prototypes/courier.gd")
var model: Courier


func switch_model() -> void:
	if not model:
		model = preload("res://scripts/prototypes/courier.gd").new()
		add_child(model)
	else:
		model.visible = not model.visible
	actor.visible = not model.visible
	blade.visible = false


func _input(event: InputEvent) -> void:
	if not OS.is_debug_build() or not event is InputEventKey or not event.pressed or event.echo:
		return
	var args := OS.get_cmdline_user_args()
	if event.keycode == KEY_F6 and ("--B" in args or "--C" in args):
		switch_model()
	elif event.keycode == KEY_F7 and model:
		model.swap(not model.alternate)


var stride := 0.0
const GRIPS := [-1, -1, -1, -16, -12, 0, -4, 15, 11, 0, 4]


func pose(axis: Vector2, armed: bool, delta: float, distance := 0.0) -> void:
	elapsed += delta
	var step := 2 if fmod(elapsed, 4.6) > 4.46 else int(sin(elapsed * 2.6) > 0.28)
	if axis.length_squared() > 0.01:
		row = 2 if absf(axis.x) >= absf(axis.y) else (1 if axis.y < 0 else 0)
		actor.flip_h = row == 2 and axis.x < 0
	if distance > 0:
		var previous := int(stride / 0.91)
		stride += distance
		if int(stride / 0.91) != previous:
			get_node("../../Surf").footstep(global_position)
		step = 3 + int(stride * 8 / 1.82) % 8
	actor.frame = row * 11 + step
	var side := -1.0 if actor.flip_h else 1.0
	blade.visible = armed
	if model and model.visible:
		blade.layers = 0
		model.animate(axis, armed, delta, distance, elapsed)
	else:
		blade.layers = 1
	var grip := float(GRIPS[step]) if row == 2 else (15.0 if row == 0 else -16.0)
	var hand := Vector3(
		grip * side * actor.pixel_size,
		(34 if step == 1 or step == 5 or step == 9 else 33) * actor.pixel_size,
		0.012
	)
	var camera := get_viewport().get_camera_3d()
	blade.rotation = Vector3(
		0,
		camera.rotation.y if camera else 0.0,
		(-side if row != 1 else 1.0) * (1.32 if row == 2 else 0.83)
	)
	blade.position = hand.rotated(Vector3.UP, blade.rotation.y) + blade.basis.y * 0.396
	var on_steps := absf(global_position.x) < 3
	shade.rotation.z = -atan(0.4) if on_steps else 0.0
	shade.position.y = 0.1 if on_steps else 0.035
