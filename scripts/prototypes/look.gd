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
	actor.texture = preload("res://art/mira.png")
	actor.hframes = 3
	actor.vframes = 3
	actor.offset.y = 12
	actor.pixel_size = 0.085
	blade.texture = preload("res://art/port/blade.png")
	blade.pixel_size = 0.067
	for part: Sprite3D in [actor, blade]:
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
		step = 1 + int(elapsed * 8) % 2
	actor.frame = row * 3 + step
	actor.scale.y = 1.0 + sin(elapsed * 3) * 0.018 if step == 0 else 1.0
	var side := -1.0 if actor.flip_h else 1.0
	blade.visible = armed
	blade.position = Vector3(
		0.53 * side, 1.02 + actor.scale.y - 1 + step * 0.035, -0.08 if row == 1 else 0.08
	)
	blade.rotation.z = -side * 0.45
	var on_steps := absf(global_position.x) < 3
	shade.rotation.z = -atan(0.4) if on_steps else 0.0
	shade.position.y = 0.1 if on_steps else 0.035
