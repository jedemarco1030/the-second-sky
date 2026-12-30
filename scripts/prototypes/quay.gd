extends "res://scripts/prototypes/harbor_kit.gd"

var lens: MeshInstance3D
var boats: Array[Sprite3D] = []
var clock := 0.0
var canopies: Dictionary[Node3D,Vector3] = {}


func terrace(points: PackedVector2Array, height: float) -> void:
	var land := CSGPolygon3D.new()
	land.polygon = points
	land.rotation.x = -PI / 2
	land.position.y = height
	land.depth = height + 1.1
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = preload("res://art/port/tidestone.png")
	mat.uv1_triplanar = true
	mat.uv1_scale = Vector3.ONE * (0.06 if height > 0 else 0.066)
	mat.texture_filter = BaseMaterial3D.TEXTURE_FILTER_NEAREST_WITH_MIPMAPS
	land.material = mat
	add_child(land)
	var floor_body := StaticBody3D.new()
	var polygon := CollisionPolygon3D.new()
	polygon.polygon = points
	polygon.depth = land.depth
	floor_body.rotation.x = -PI / 2
	floor_body.position.y = height - land.depth / 2
	floor_body.add_child(polygon)
	add_child(floor_body)
	for i in points.size():
		var a := Vector3(points[i].x, height, -points[i].y)
		var end := points[(i + 1) % points.size()]
		var b := Vector3(end.x, height, -end.y)
		if a.x == 16 and b.x == 16:
			barrier(Vector3(16, 1, -3.95), Vector3(0.18, 3, 4.1))
			barrier(Vector3(16, 1, 1.25), Vector3(0.18, 3, 1.5))
			continue
		if (a.x == b.x and absf(a.x) == 3 and a.z * b.z < 0) or (a.x == 11 and b.x == 8):
			continue
		var p := (a + b) / 2
		var width := a.distance_to(b)
		var yaw := atan2(a.z - b.z, b.x - a.x)
		barrier(p + Vector3.UP, Vector3(width + 0.04, 3, 0.16)).rotation.y = yaw
		block(p - Vector3.UP * 0.1, Vector3(width, 0.28, 0.33), Color("cfb8a5"), PAVING).rotation.y = yaw
		if p.z < 2.5:
			continue
		if height > 0:
			rail(a, b, ceili(width / 1.8))
		for j in ceili(width / 1.8):
			var foot := a.lerp(b, j * 1.8 / width)
			block(
				foot - Vector3.UP * (height + 1) / 2,
				Vector3(0.38, height + 1, 0.45),
				Color("978698"),
				PAVING
			)
			var rock := Vector3(foot.x, -0.95, foot.z + 0.6)
			if rock.x < 7.6 or rock.x > 11.5:
				cutout(preload("res://art/port/rocks.png"), rock, 2.2 + 0.65 * sin(rock.x * 2)).flip_h = (
					j % 2 == 0
				)
				if height > 0:
					plant(foot + Vector3(0, -0.62, 0.38), 1.6)


func market(p: Vector3) -> void:
	for side: int in [-1, 1]:
		block(p + Vector3(side * 1.54, 1.2, 0), Vector3(0.13, 2.4, 0.13), BEAM)
		block(p + Vector3(side * 1.54, 1.52, 0.12), Vector3(0.39, 1.03, 0.07), Color("bd4243"))
		block(p + Vector3(side * 1.54, 1.45, 0.17), Vector3(0.22, 0.22, 0.05), BRASS).rotation.z = (
			PI / 4
		)
	var canopy := Node3D.new()
	add_child(canopy)
	canopies[canopy] = p
	var first := get_child_count()
	for i in 9:
		var fabric := Color("d04941") if p.x < 0 else Color("27848b")
		var stripe := fabric if i % 2 == 0 else Color("ffe3af")
		var lip := p + Vector3((i - 4) * 0.39, 2.24, 0.36)
		block(lip + Vector3(0, 0.36, -0.92), Vector3(0.392, 0.09, 2.04), stripe).rotation.x = 0.37
		block(lip - Vector3.UP * 0.15, Vector3(0.387, 0.32, 0.08), stripe)
	while get_child_count() > first:
		get_child(first).reparent(canopy)
	block(p + Vector3(0, 0.35, -0.32), Vector3(3.35, 0.7, 1.02), Color.WHITE, WOOD, true)
	for x: float in [-0.73, 0.71]:
		var stock := (
			preload("res://art/port/nets.png")
			if p.x > 0 and x < 0
			else preload("res://art/port/fruit.png")
		)
		var tray := cutout(stock, p + Vector3(x, 0.64, 0.16), 1.42 if x > 0 else 1.58)
		tray.flip_h = x > 0
		if x < 0:
			tray.modulate = Color("bfd6c6")
	light(p + Vector3(0, 1.4, 0.56))


func _ready() -> void:
	terrace(
		PackedVector2Array(
			[
				Vector2(-15, 6),
				Vector2(-3, 6),
				Vector2(-3, 2),
				Vector2(-3, -2),
				Vector2(-4, -3.2),
				Vector2(-7, -3.56),
				Vector2(-9, -4.7),
				Vector2(-12, -4.7),
				Vector2(-15, -3)
			]
		),
		2.4
	)
	terrace(
		PackedVector2Array(
			[
				Vector2(3, 6),
				Vector2(16, 6),
				Vector2(16, -2),
				Vector2(14, -3.5),
				Vector2(11, -3),
				Vector2(8, -3),
				Vector2(5, -3.8),
				Vector2(3, -2),
				Vector2(3, 2)
			]
		),
		0
	)
	house(Vector3(-12, 2.4, -1.38), Color("ffcf94"), true)
	house(Vector3(-5.74, 2.4, -4.45), Color("f5bda4"))
	house(Vector3(13.35, 0, -1.85), Color("88b5b4"), true)
	cutout(preload("res://art/port/gear.png"), Vector3(13.35, 2.91, -1.49), 1.72)
	for x: float in [10.97, 15.72]:
		beam(Vector3(x, 0, -1.53), Vector3(x, 5.14, -1.53), 0.19, BRASS)
		for y: float in [0.42, 1.6, 3.4, 4.9]:
			block(Vector3(x, y, -1.53), Vector3(0.28, 0.14, 0.28), INK)
	beam(Vector3(-12, 5.09, -0.34), Vector3(-12, 5.09, 0.08), 0.11)
	beam(Vector3(-12.38, 5.09, 0.08), Vector3(-11.62, 5.09, 0.08), 0.1)
	signboard = cutout(preload("res://art/port/sign.png"), Vector3(-12, 5.09, 0.09), 0.85)
	signboard.offset.y *= -1
	for i in 8:
		block(
			Vector3(16.19 + i * 0.38, 0.13 * i, -0.7), Vector3(0.38, 0.25, 2.4), Color.WHITE, WOOD
		)
	var slope := atan(1.05 / 3.0)
	var normal := Vector3.UP.rotated(Vector3.BACK, slope)
	barrier(Vector3(17.5, 0.525, -0.7) - normal * 0.15, Vector3(3.18, 0.3, 2.4)).rotation.z = slope
	barrier(Vector3(22, 0, -2), Vector3(6, 2.1, 9))
	barrier(Vector3(24.95, 2, -2), Vector3(0.15, 3, 9))
	barrier(Vector3(19, 2, 1.5), Vector3(0.15, 3, 2))
	barrier(Vector3(19, 2, -4.2), Vector3(0.15, 3, 4.6))
	for edge: float in [-6.5, 2.5]:
		barrier(Vector3(22, 2, edge), Vector3(6, 3, 0.15))
		rail(Vector3(19, 1.05, edge), Vector3(25, 1.05, edge), 4)
	for z: float in [-1.9, 0.5]:
		barrier(Vector3(17.5, 1, z), Vector3(3, 4, 0.15))
		rail(Vector3(16, 0, z), Vector3(19, 1, z), 4)
		beam(Vector3(16, -0.1, z), Vector3(19, 0.9, z), 0.26)
	block(Vector3(22, 0, -2), Vector3(6, 2.1, 9), Color("998498"), PAVING)
	house(Vector3(22, 1.05, -0.6), Color("d5a68c"))
	house(Vector3(6.4, 0, -5.6), Color("ffe6b2"))
	market(Vector3(-5.5, 2.4, -1.64))
	market(Vector3(5.05, 0, -2.48))
	for i in 7:
		var x := -22.0 + i * 6.4
		if absf(x) > 8:
			var distant := cutout(
				(
					preload("res://art/port/house.png")
					if i % 2
					else preload("res://art/port/works.png")
				),
				Vector3(x, 0.6, -10 - i % 3),
				7.2
			)
			distant.modulate = Color("ab91ac")
	block(Vector3(-18, 0.7, -2.6), Vector3(6, 3.35, 9), Color("94889a"), PAVING)
	house(Vector3(-18, 2.4, -0.8), Color("e5a985"))
	# The signal arcade frames the moon above the public stairs.
	for side: int in [-1, 1]:
		block(Vector3(side * 2.8, 1.38, -3.6), Vector3(0.72, 4.8, 1.1), Color("b49a96"), PAVING)
		block(Vector3(side * 2.8, 3.62, -3.6), Vector3(0.97, 0.38, 1.28), INK)
	for i in range(-6, 7):
		var angle := i * PI / 13
		var p := Vector3(2.8 * sin(angle), 3.76 + 2.8 * cos(angle), -3.6)
		block(p, Vector3(0.71, 0.57, 1), Color("d6b498"), PAVING).rotation.z = -angle
		block(p + Vector3.BACK * 0.52, Vector3(0.58, 0.09, 0.06), BRASS).rotation.z = -angle
	block(Vector3(0, 6.54, -3.03), Vector3(0.64, 0.64, 0.16), INK).rotation.z = PI / 4
	block(Vector3(0, 6.54, -2.92), Vector3(0.36, 0.36, 0.1), Color("66ffff"), null, false, true).rotation.z = (
		PI / 4
	)
	for i in 16:
		var x := -3.0 + (i + 0.5) * 0.375
		var y := 1.2 - x * 0.4
		var depth := y + 0.84
		block(Vector3(x, y - depth / 2, 0), Vector3(0.375, depth, 4), Color("938294"), PAVING)
		block(Vector3(x - 0.016, y, 0), Vector3(0.343, 0.044, 4), Color("c4b8bd"), PAVING)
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
	for p: Vector3 in [Vector3(12.8, 0, 1.23), Vector3(4.3, 0, 1.8), Vector3(-11.5, 2.4, 3.86)]:
		cutout(preload("res://art/port/nets.png"), p, 2.04)
		barrier(p + Vector3.UP * 0.5, Vector3(1.64, 1, 0.88))
	for p: Vector3 in [
		Vector3(-14, 2.4, 2.62),
		Vector3(-6, 2.4, 3.02),
		Vector3(5.6, 0, 3.18),
		Vector3(15.2, 0, -1.26),
		Vector3(-8.4, 2.4, -4.8)
	]:
		plant(p, 1.98)
		barrier(p + Vector3.UP * 0.4, Vector3(1.35, 0.8, 0.72))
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
	cutout(preload("res://art/port/radio.png"), Vector3(8.76, 0, -1.51), 1.72)
	barrier(Vector3(8.76, 0.5, -1.51), Vector3(1.36, 1, 0.72))
	block(Vector3(9.5, 0.055, 9.36), Vector3(1.11, 0.11, 0.91), OAK)
	for x: float in [7.86, 11.14]:
		beam(Vector3(x, -0.56, 3), Vector3(x, -0.56, 10), 0.22, OAK)
		for j in 3:
			var post := Vector3(x, 0.28, 3.4 + j * 2.1)
			beam(post, post + Vector3(0, -0.16, 1.05), 0.06, BRASS)
			beam(post + Vector3(0, -0.16, 1.05), post + Vector3.BACK * 2.1, 0.06, BRASS)
	barrier(Vector3(9.5, 0.4, 9.36), Vector3(1, 0.8, 0.8))
	cutout(preload("res://art/port/dial.png"), Vector3(9.5, 0.1, 9.36), 1.2)
	lens = block(Vector3(9.5, 1.06, 9.36), Vector3.ONE * 0.31, Color("56d4dc"), null, false, true)
	lens.rotation.z = PI / 4
	var water := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(68, 20)
	plane.subdivide_width = 108
	plane.subdivide_depth = 40
	var tide := ShaderMaterial.new()
	tide.shader = preload("res://shaders/inlet.gdshader")
	tide.set_shader_parameter("waves", preload("res://art/port/waves.png"))
	plane.material = tide
	water.mesh = plane
	water.position = Vector3(0, -0.78, 10)
	water.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	add_child(water)
	var mast := Vector3(13.3, 5.7, -3.1)
	beam(mast, mast + Vector3.UP * 3.65, 0.15, INK)
	for i in 4:
		var joint := mast + Vector3.UP * (2.05 + i * 0.38)
		var arm := Vector3.RIGHT * (1.66 - i * 0.3)
		beam(joint - arm, joint + arm, 0.075, BRASS)
		block(joint, Vector3.ONE * 0.2, INK)
	for x: float in [10.97, 15.72]:
		for i in 3:
			block(
				Vector3(x, 2.35 + i * 0.18, -1.392),
				Vector3(0.12, 0.08, 0.06),
				Color("76e9dd"),
				null,
				false,
				true
			)
	for x: float in [-2.8, 2.8]:
		block(Vector3(x, 2.1, -3.03), Vector3(0.19, 2.67, 0.08), INK)
		for i in 4:
			block(Vector3(x, 2.38 + i * 0.27, -2.97), Vector3(0.13, 0.13, 0.04), BRASS if i != 2 else Color("79e0df"), null, false, i == 2).rotation.z = (
				PI / 4
			)
	for i in 2:
		var cat := cutout(
			preload("res://art/port/mouser.png"),
			Vector3(-6.9, 2.4, -0.9) if not i else Vector3(12.3, 0, 1.9),
			2.4
		)
		cat.hframes = 4
		cats[cat] = cat.position
	var args := OS.get_cmdline_user_args()
	if "--B" in args or "--C" in args:
		preload("res://scripts/prototypes/diorama.gd").new().build(self, args)
	for canopy in canopies:
		batch_blocks(canopy, lens)
	batch_blocks(self, lens)


var cats: Dictionary[Sprite3D,Vector3] = {}
var signboard: Sprite3D


func _process(delta: float) -> void:
	clock += delta
	var wind := sin(clock * 1.6) + 0.42 * sin(clock * 3.2)
	signboard.rotation.z = wind * 0.048
	for cat in cats:
		var t := fposmod(clock + cats[cat].x, 12)
		var leg := fposmod(t, 6)
		cat.flip_h = t >= 6
		cat.position.x = cats[cat].x + (1 if cat.flip_h else -1) * (1.22 - minf(leg, 3) * 0.81)
		cat.frame = int(leg * 8) % 4 if leg < 3 else 0
	for lamp in lamps:
		lamp.light_energy = 1.38 + wind * 0.048 + 0.06 * sin(clock * 8 + lamp.position.x)
	for canopy in canopies:
		var offset: Vector3 = $"../Mira".position - canopies[canopy]
		canopy.visible = offset.z > -0.68 or absf(offset.x + 0.5) > 2.35
		canopy.position.y = wind * 0.022
	for leaf in foliage:
		leaf.rotation.z = (wind + sin(clock * 1.6 + leaf.position.x)) * 0.016
	for boat in boats:
		boat.position.y = -0.64 + sin(clock * 1.4 + boat.position.x) * 0.08
		boat.rotation.z = sin(clock + boat.position.x) * 0.024
	lens.rotation.y += delta * 0.55
