extends Node3D

const STONE = preload("res://art/port/stone.png")
const WOOD = preload("res://art/port/wood.png")
const BRASS = Color("fdb35b")
const INK = Color("38364e")
const PAVING = preload("res://art/port/paving.png")
const SLATE = preload("res://art/port/slate.png")
const OAK = Color("975f4b")
const BEAM = Color("593948")
const WINDOW = Color("ffbf63")
const SHRUB = preload("res://art/port/bush.png")
const BLOOMS = preload("res://art/port/flowers.png")
var foliage: Array[Sprite3D] = []


func plant(p: Vector3, width: float, flowers := false) -> void:
	var spr := cutout(BLOOMS if flowers else SHRUB, p, width)
	spr.flip_h = int(p.x * 10) % 2 == 0
	foliage.append(spr)


func beam(a: Vector3, b: Vector3, width := 0.14, color := BEAM) -> void:
	var timber := block((a + b) / 2, Vector3(width, a.distance_to(b), width), color)
	timber.quaternion = Quaternion(Vector3.UP, a.direction_to(b))


func rail(a: Vector3, b: Vector3, count: int) -> void:
	for i in count + 1:
		var p := a.lerp(b, float(i) / count)
		block(p + Vector3.UP * 0.39, Vector3(0.16, 0.78, 0.16), BEAM)
		block(p + Vector3.UP * 0.8, Vector3(0.2, 0.09, 0.2), BRASS)
	for y: float in [0.27, 0.64]:
		beam(a + Vector3.UP * y, b + Vector3.UP * y, 0.1, OAK)


func casement(p: Vector3) -> void:
	block(p, Vector3(1.02, 1.36, 0.18), BEAM)
	block(p + Vector3.BACK * 0.1, Vector3(0.8, 1.12, 0.035), WINDOW, null, false, true)
	block(p + Vector3.BACK * 0.15, Vector3(0.07, 1.16, 0.09), OAK)
	for side: int in [-1, 1]:
		block(p + Vector3(0, side * 0.19, 0.15), Vector3(0.86, 0.06, 0.09), BEAM)
		block(p + Vector3(side * 0.65, 0, 0.08), Vector3(0.29, 1.2, 0.1), Color("a4ded9"), SLATE)
	block(p + Vector3(0, -0.68, 0.08), Vector3(1.56, 0.14, 0.36), OAK)


func house(p: Vector3, plaster: Color, tall := false) -> void:
	var h := 4.6 if tall else 3.24
	block(p + Vector3(0, h / 2, -2), Vector3(5, h, 4), plaster, null, true)
	block(p + Vector3(0, 0.32, -2), Vector3(5.2, 0.64, 4.14), Color("a898a1"), PAVING)
	for x: float in [-2.45, -0.77, 0.77, 2.45]:
		block(p + Vector3(x, h / 2, 0.06), Vector3(0.17, h, 0.18), BEAM)
	for y: float in [0.64, 2.61, h]:
		block(p + Vector3(0, y, -2), Vector3(5.24, 0.18, 4.32), BEAM)
	block(p + Vector3(0, 1.23, 0.12), Vector3(1.42, 2.46, 0.17), INK)
	for i in 6:
		block(p + Vector3(-0.5 + 0.2 * i, 1.1, 0.22), Vector3(0.185, 2.17, 0.08), OAK)
	for y: float in [0.24, 1.9]:
		block(p + Vector3(0, y, 0.27), Vector3(1.25, 0.09, 0.06), BEAM)
	block(p + Vector3(0.4, 1, 0.31), Vector3.ONE * 0.12, BRASS)
	block(p + Vector3(0, 0.09, 0.38), Vector3(1.7, 0.18, 0.65), Color.WHITE, PAVING)
	var gable := CSGPolygon3D.new()
	gable.polygon = PackedVector2Array([Vector2(-2.5, 0), Vector2(2.5, 0), Vector2(0, 2.1)])
	gable.depth = 4
	gable.position = p + Vector3.UP * h
	var wall := StandardMaterial3D.new()
	wall.albedo_color = plaster
	gable.material = wall
	add_child(gable)
	for side: int in [-1, 1]:
		var window := p + Vector3(side * 1.62, 1.6, 0.12)
		casement(window)
		plant(window + Vector3(0, -0.82, 0.3), 1.15, true)
		var ridge := p + Vector3(0, h + 2.16, 0.49)
		var edge := p + Vector3(side * 2.94, h - 0.29, 0.49)
		var roof := block(
			(ridge + edge) / 2 + Vector3.FORWARD * 2.5, Vector3(3.86, 0.23, 5), Color.WHITE, SLATE
		)
		roof.rotation.z = -side * atan(2.45 / 2.94)
		beam(ridge, edge, 0.27)
		beam(edge, edge + Vector3.FORWARD * 5, 0.22, OAK)
		beam(p + Vector3(side * 2.32, h, 0.18), p + Vector3(side * 1.3, h + 1, 0.18))
		if tall:
			casement(p + Vector3(side * 1.6, 3.62, 0.1))
	beam(p + Vector3(0, h + 2.25, -4.55), p + Vector3(0, h + 2.25, 0.65), 0.24, OAK)
	casement(p + Vector3(0, h + 0.82, 0.12))
	var chimney := p + Vector3(1.68, h + 1.3, -2.56)
	block(chimney, Vector3(0.7, 2.4, 0.78), Color("cca18c"), PAVING)
	block(chimney + Vector3.UP * 1.2, Vector3(0.91, 0.24, 0.98), BEAM)
	if tall:
		block(p + Vector3(0, 2.65, 0.5), Vector3(4.94, 0.17, 1.1), Color.WHITE, WOOD)
		rail(p + Vector3(-2.4, 2.7, 1), p + Vector3(2.4, 2.7, 1), 9)
	light(p + Vector3(0, 1.8, 0.8))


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
		mat.uv1_triplanar = texture != SLATE
		mat.uv1_scale = Vector3.ONE * (0.16 if texture == PAVING else 0.32)
		if texture == SLATE:
			mat.uv1_scale = Vector3(3, 2, 1)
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
	lamp.light_energy = 1.38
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
