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
	actor.texture = preload("res://art/port/courier.png")
	actor.hframes = 5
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
	pose(Vector2.ZERO, false, 0)


func pose(axis: Vector2, armed: bool, delta: float) -> void:
	elapsed += delta
	var step := 0
	if axis.length_squared() > 0.01:
		row = 2 if absf(axis.x) > absf(axis.y) else (1 if axis.y < 0 else 0)
		actor.flip_h = row == 2 and axis.x < 0
		step = 1 + int(elapsed * 10) % 4
	actor.frame = row * 5 + step
	actor.scale.y = 1.0 + sin(elapsed * 3) * 0.018 if step == 0 else 1.0
	var side := -1.0 if actor.flip_h else 1.0
	blade.visible = armed
	var grip := 0.34 if row != 2 else [0.04, 0.32, 0.06, 0.37, 0.04][step] as float
	var hand := Vector3(
		grip * side, 0.69 + actor.scale.y - 1 + 0.025 * (step % 2), -0.13 if row == 1 else 0.13
	)
	var camera := get_viewport().get_camera_3d()
	blade.rotation = Vector3(0, camera.rotation.y if camera else 0.0, -side * 0.83)
	blade.position = hand.rotated(Vector3.UP, blade.rotation.y) + blade.basis.y * 0.47
	var on_steps := absf(global_position.x) < 3
	shade.rotation.z = -atan(0.4) if on_steps else 0.0
	shade.position.y = 0.1 if on_steps else 0.035
