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
			(ridge + edge) / 2 + Vector3.FORWARD * 2.5,
			Vector3(3.86, 0.23, 5),
			Color.WHITE if tall else Color("d4eedb") if p.x > 0 else Color("ffceba"),
			SLATE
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
	if p.x < 0:
		var smoke := CPUParticles3D.new()
		smoke.position = chimney + Vector3.UP * 1.32
		smoke.amount = 9
		smoke.lifetime = 3.6
		smoke.preprocess = 3.5
		smoke.direction = Vector3.UP
		smoke.initial_velocity_min = 0.48
		smoke.initial_velocity_max = 0.65
		smoke.spread = 10
		smoke.gravity = Vector3(0.27, 0.05, 0)
		var puff := QuadMesh.new()
		puff.size = Vector2.ONE * 1.6
		var mist := StandardMaterial3D.new()
		mist.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
		mist.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
		mist.vertex_color_use_as_albedo = true
		mist.albedo_texture = preload("res://art/battle/fx_glow.png")
		puff.material = mist
		smoke.mesh = puff
		smoke.color_ramp = Gradient.new()
		smoke.color_ramp.colors = PackedColorArray([Color("ffe6dc50"), Color("bbaac900")])
		smoke.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
		add_child(smoke)
	if p.x == 22:
		var tower := p + Vector3(0, 5.35, -1.6)
		block(tower, Vector3(1.9, 2.7, 1.9), plaster)
		casement(tower + Vector3.BACK + Vector3.UP * 0.48)
		for i in 5:
			block(
				tower + Vector3.UP * (1.36 + i * 0.23),
				Vector3(2.5 - i * 0.45, 0.26, 2.5 - i * 0.45),
				INK
			)
		beam(tower + Vector3.UP * 2, tower + Vector3.UP * 3, 0.12, BRASS)
	elif p.x == 6.4:
		for side: int in [-1, 1]:
			beam(p + Vector3(side * 2, 0, 0.9), p + Vector3(side * 2, 2.55, 0.9), 0.18, OAK)
		block(p + Vector3(0, 2.65, 0.58), Vector3(4.5, 0.18, 1.48), Color("83b5a8"), SLATE).rotation.x = 0.16
	elif tall and p.x < 0:
		for x: float in [-1.5, 1.5]:
			plant(p + Vector3(x, 2.94, 1.12), 1.55, true)
			block(p + Vector3(x, 2.94, 1.05), Vector3(1.52, 0.31, 0.34), OAK)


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
	box.material = material_for(tint, texture, lit)
	node.mesh = box
	node.position = at
	add_child(node)
	if solid:
		barrier(at, size)
	return node


var materials := {}
var lamps: Array[OmniLight3D] = []


func batch_blocks(parent: Node3D, moving: MeshInstance3D) -> void:
	var groups := {}
	for item in parent.get_children():
		if not item is MeshInstance3D or item == moving or not item.mesh is BoxMesh:
			continue
		var box: BoxMesh = item.mesh
		# Keep triplanar coordinates in their original local units.
		if box.material.albedo_texture:
			continue
		var key := Vector3i(
			floori(item.position.x / 5), floori(item.position.z / 5), box.material.shading_mode
		)
		if not groups.has(key):
			groups[key] = []
		groups[key].append(item)
	for key: Vector3i in groups:
		var members: Array = groups[key]
		var batch := MultiMesh.new()
		var cube := BoxMesh.new()
		var paint := StandardMaterial3D.new()
		paint.vertex_color_use_as_albedo = true
		paint.shading_mode = members[0].mesh.material.shading_mode
		cube.material = paint
		batch.mesh = cube
		batch.transform_format = MultiMesh.TRANSFORM_3D
		batch.use_colors = true
		batch.instance_count = members.size()
		for i in members.size():
			var part: MeshInstance3D = members[i]
			batch.set_instance_transform(i, part.transform.scaled_local(part.mesh.size))
			batch.set_instance_color(i, part.mesh.material.albedo_color)
			part.free()
		var cluster := MultiMeshInstance3D.new()
		cluster.multimesh = batch
		parent.add_child(cluster)


func material_for(tint: Color, texture: Texture2D, lit: bool) -> StandardMaterial3D:
	var key := [tint, texture, lit]
	if materials.has(key):
		return materials[key]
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
	materials[key] = mat
	return mat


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
	lamps.append(get_child(-1))
	var halo := cutout(preload("res://art/battle/fx_glow.png"), p + Vector3(0, 0.7, 0.28), 2.6)
	halo.alpha_cut = SpriteBase3D.ALPHA_CUT_DISABLED
	halo.modulate = Color(1, 0.65, 0.24, 0.5)
