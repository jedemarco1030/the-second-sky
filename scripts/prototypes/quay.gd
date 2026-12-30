extends Node3D

const STONE = preload("res://art/port/stone.png")
const WOOD = preload("res://art/port/wood.png")
const BRASS = Color("fdb35b")
const INK = Color("38364e")
var lens: MeshInstance3D
var boats: Array[Sprite3D] = []
var clock := 0.0


func barrier(at: Vector3, size: Vector3) -> StaticBody3D:
	var body := StaticBody3D.new()
	var collider := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	collider.shape = shape
	body.add_child(collider)
	body.position = at
	add_child(body)
	return body


func block(
	at: Vector3, size: Vector3, tint: Color, texture: Texture2D = null, solid := false, lit := false
) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	var mat := StandardMaterial3D.new()
	mat.albedo_color = tint
	if texture:
		mat.albedo_texture = texture
		mat.uv1_triplanar = true
		mat.uv1_scale = Vector3.ONE * (0.25 if texture == STONE else 0.32)
		mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST_WITH_MIPMAPS
	if lit:
		mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	box.material = mat
	node.mesh = box
	node.position = at
	add_child(node)
	if solid:
		barrier(at, size)
	return node


func cutout(tex: Texture2D, foot: Vector3, width: float) -> Sprite3D:
	var sprite := Sprite3D.new()
	sprite.texture = tex
	sprite.pixel_size = width / tex.get_width()
	sprite.position = foot
	sprite.offset.y = tex.get_height() * 0.5
	sprite.alpha_cut = SpriteBase3D.ALPHA_CUT_DISCARD
	sprite.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST
	sprite.modulate = Color("dad6f2")
	add_child(sprite)
	return sprite


func light(at: Vector3) -> void:
	var lamp := OmniLight3D.new()
	lamp.position = at
	lamp.light_color = BRASS
	lamp.light_energy = 2.1
	lamp.omni_range = 4.2
	add_child(lamp)


func lantern(p: Vector3) -> void:
	barrier(p + Vector3.UP, Vector3(0.42, 2, 0.42))
	block(p + Vector3.UP * 0.9, Vector3(0.16, 1.8, 0.16), INK)
	block(p + Vector3.UP * 2, Vector3(0.33, 0.48, 0.33), Color("ffdd83"), null, false, true)
	for h: float in [0.15, 1.74, 2.26]:
		block(p + Vector3.UP * h, Vector3(0.45, 0.13, 0.45), INK)
	block(p + Vector3.UP * 2.39, Vector3(0.24, 0.14, 0.24), BRASS)
	light(p + Vector3.UP * 1.65)
	var halo := cutout(preload("res://art/battle/fx_glow.png"), p + Vector3(0, 0.7, 0.28), 2.6)
	halo.alpha_cut = SpriteBase3D.ALPHA_CUT_DISABLED
	halo.modulate = Color(1, 0.65, 0.24, 0.5)


func building(tex: Texture2D, p: Vector3) -> void:
	block(p + Vector3(0, 1.4, -0.8), Vector3(4.2, 2.8, 1.6), Color("665a77"), STONE, true)
	cutout(tex, p + Vector3(0, -0.06, 0.04), 5.1)
	light(p + Vector3(0, 0.8, 0.45))


func terrace(left: float, right: float, height: float) -> void:
	var x := (left + right) / 2
	var w := right - left
	var depth := height + 0.84
	block(Vector3(x, height - depth / 2, 0), Vector3(w, depth, 6), Color("c4c5de"), STONE, true)
	block(Vector3(x, -0.74, 3.01), Vector3(w, 0.23, 0.1), Color("2a5261"))
	for i in range(6):
		var px := left + 0.42 + (w - 0.84) * i / 5
		block(
			Vector3(px, height - depth / 2, 3.07),
			Vector3(0.38, depth, 0.29),
			Color("938ca1"),
			STONE
		)
		block(Vector3(px, height - 0.17, 3.08), Vector3(0.46, 0.21, 0.36), INK)
		if left < -3:
			cutout(
				preload("res://art/port/grass.png"), Vector3(px, -0.89, 3.33), 1.2 + 0.38 * (i % 3)
			)
	for z: float in [-2.9, 2.9]:
		block(Vector3(x, height - 0.09, z), Vector3(w, 0.22, 0.32), Color("afa4ae"), STONE)
	barrier(Vector3(x, height + 1, -3.15), Vector3(w, 3, 0.3))
	barrier(Vector3(left if left < -3 else right, height + 1, 0), Vector3(0.3, 3, 6))


func _ready() -> void:
	terrace(-15, -3, 2.4)
	terrace(3, 16, 0)
	for span: Vector2 in [Vector2(-15, 8), Vector2(11, 16)]:
		barrier(Vector3((span.x + span.y) / 2, 1, 3.12), Vector3(span.y - span.x, 6, 0.24))
	for i in 16:
		var x := -3.0 + (i + 0.5) * 0.375
		var y := 1.2 - x * 0.4
		var depth := y + 0.84
		block(Vector3(x, y - depth / 2, 0), Vector3(0.375, depth, 4), INK, STONE)
		block(Vector3(x - 0.016, y, 0), Vector3(0.343, 0.044, 4), Color("aba1b5"), STONE)
		block(Vector3(x + 0.134, y + 0.025, 0), Vector3(0.043, 0.012, 4), Color("bcaaa0"))
		for z: float in [-2.05, 2.05]:
			block(
				Vector3(x, y - depth / 2 + 0.11, z),
				Vector3(0.375, depth + 0.22, 0.32),
				Color("827888"),
				STONE
			)
	# Offset the collision by the rotated half-thickness along the ramp normal.
	var tilt := -atan(0.4)
	var ramp := barrier(
		Vector3(0, 1.2, 0) - Vector3.UP.rotated(Vector3.BACK, tilt) * 0.15, Vector3(6.47, 0.3, 4.2)
	)
	ramp.rotation.z = tilt
	for z: float in [-2.14, 2.14]:
		barrier(Vector3(0, 1, z), Vector3(6, 6, 0.4))
		barrier(Vector3(0, 1, z * 1.27), Vector3(6, 6, 0.92))
		block(Vector3(0, 1.75, z), Vector3(6.55, 0.11, 0.13), BRASS).rotation.z = tilt
		for x: float in [-3, -1, 1, 3]:
			block(Vector3(x, 1.49 - x * 0.4, z), Vector3(0.16, 0.7, 0.16), INK)
	building(preload("res://art/port/house.png"), Vector3(-12, 2.4, -1.38))
	building(preload("res://art/port/works.png"), Vector3(13.3, 0, -1.38))
	for p: Vector3 in [
		Vector3(-8.9, 2.4, -2),
		Vector3(-3.55, 2.4, -2),
		Vector3(3.6, 0, -2),
		Vector3(10.1, 0, -2.35)
	]:
		lantern(p)
	for p: Vector3 in [
		Vector3(-9.7, 2.4, -1.15),
		Vector3(-4.6, 2.4, -2.15),
		Vector3(4.5, 0, -2.23),
		Vector3(14.8, 0, 2.34),
		Vector3(-13, 2.4, 2.42),
		Vector3(11.55, 0, -1.16)
	]:
		cutout(preload("res://art/port/grass.png"), p, 1.45)
		barrier(p + Vector3.UP * 0.35, Vector3(1, 0.7, 0.55))
	for p: Vector3 in [
		Vector3(-8, 2.4, -1.8), Vector3(6, 0, 2.25), Vector3(13.5, 0, 2.2), Vector3(12.5, 0, 2.2)
	]:
		cutout(preload("res://art/battle/prop_barrel.png"), p, 0.87)
		barrier(p + Vector3.UP * 0.5, Vector3(0.78, 1, 0.78))
	block(Vector3(9.5, -0.22, 6.5), Vector3(3, 0.44, 7), Color.WHITE, WOOD, true)
	for x: float in [7.86, 11.14]:
		barrier(Vector3(x, 0, 6.5), Vector3(0.28, 3, 7))
		for z: float in [3.4, 5.5, 7.6, 9.7]:
			block(Vector3(x, -0.46, z), Vector3(0.32, 1.8, 0.32), Color("ab9298"), WOOD)
			block(Vector3(x, 0.24, z), Vector3(0.35, 0.12, 0.35), BRASS)
	barrier(Vector3(9.5, 0, 10.12), Vector3(3, 3, 0.24))
	for p: Vector3 in [Vector3(5, -0.64, 7), Vector3(14, -0.64, 8.7)]:
		var boat := cutout(preload("res://art/port/boat.png"), p, 4.6)
		boat.flip_h = p.x > 10
		boats.append(boat)
	# Aerial, tuning window and brass feet of Nell's receiver.
	block(Vector3(8.45, 0.5, -1.32), Vector3(1.3, 1, 0.76), INK, null, true)
	block(Vector3(8.45, 0.65, -0.92), Vector3(0.88, 0.2, 0.05), BRASS, null, false, true)
	block(Vector3(8.86, 1.64, -1.32), Vector3(0.045, 1.32, 0.045), INK)
	block(Vector3(8.86, 2.31, -1.32), Vector3.ONE * 0.11, BRASS, null, false, true)
	block(Vector3(9.5, 0.4, 9.36), Vector3(1, 0.8, 0.8), INK, null, true)
	lens = block(Vector3(9.5, 1.04, 9.36), Vector3.ONE * 0.48, Color("56d4dc"), null, false, true)
	lens.rotation.z = PI / 4


func _process(delta: float) -> void:
	clock += delta
	for boat in boats:
		boat.position.y = -0.64 + sin(clock * 1.4 + boat.position.x) * 0.08
		boat.rotation.z = sin(clock + boat.position.x) * 0.024
	lens.rotation.y += delta * 0.55
