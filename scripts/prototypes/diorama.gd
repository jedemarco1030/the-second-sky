extends RefCounted

const Kit = preload("res://scripts/prototypes/harbor_kit.gd")
const FINISH = {
	"stone": [0.84, 0.0],
	"wood": [0.69, 0.0],
	"ceramic": [0.39, 0.04],
	"metal": [0.32, 0.63],
	"glass": [0.24, 0.05],
	"cloth": [0.94, 0.0],
	"foliage": [0.63, 0.0],
	"crystal": [0.16, 0.25],
	"plaster": [0.9, 0.0]
}
var groups: Dictionary = {}
var paints: Dictionary = {}
var rng := RandomNumberGenerator.new()
var plain := false
var sphere := SphereMesh.new()


func paint(kind: String) -> StandardMaterial3D:
	if paints.has(kind):
		return paints[kind]
	var m := StandardMaterial3D.new()
	m.vertex_color_use_as_albedo = true
	m.roughness = 1 if plain else FINISH[kind][0]
	m.metallic = 0 if plain else FINISH[kind][1]
	if kind in ["glass", "crystal"]:
		m.emission_enabled = true
		m.emission = Color("ff9236") if kind == "glass" else Color("38daca")
		m.emission_energy_multiplier = 0.63
	if not plain and kind == "wood":
		m.albedo_texture = Kit.WOOD
		m.uv1_triplanar = true
		m.uv1_scale = Vector3.ONE * 0.42
	paints[kind] = m
	return m


func surface(p: Vector3, kind: String) -> SurfaceTool:
	var key := [floori(p.x / 6), floori(p.z / 6), kind]
	if not groups.has(key):
		var s := SurfaceTool.new()
		s.begin(Mesh.PRIMITIVE_TRIANGLES)
		s.set_material(paint(kind))
		groups[key] = s
	return groups[key]


# Split each face at the tangent lines of an inset box; round only the outside band.
func tile(p: Vector3, size: Vector3, color: Color, kind: String, basis := Basis.IDENTITY) -> void:
	var s := surface(p, kind)
	var half := size * 0.5
	var r := minf(0.055, half[half.min_axis_index()] * 0.39)
	var core := half - Vector3.ONE * r
	for axis in 3:
		var u := (axis + 1) % 3
		var v := (axis + 2) % 3
		for signum: float in [-1, 1]:
			var points := PackedVector3Array()
			var norms := PackedVector3Array()
			for y: float in [-half[v], -core[v], core[v], half[v]]:
				for x: float in [-half[u], -core[u], core[u], half[u]]:
					var a := Vector3.ZERO
					a[axis] = half[axis] * signum
					a[u] = x * signum
					a[v] = y
					var b := a.clamp(-core, core)
					var n := b.direction_to(a)
					points.append(p + basis * (b + r * n))
					norms.append(basis * n)
			for j in 3:
				for i in 3:
					for k: int in [0, 4, 1, 1, 4, 5]:
						var idx := i + 4 * j + k
						s.set_normal(norms[idx])
						s.set_color(
							color.darkened(
								(0.22 if kind == "stone" else 0.06) + 0.14 * maxf(0, -norms[idx].y)
							)
						)
						s.add_vertex(points[idx])


func oval(p: Vector3, size: Vector3, c: Color, kind: String, angle := 0.0) -> void:
	var s := surface(p, kind)
	var b := Basis(Vector3.BACK, angle).scaled_local(size)
	var a := sphere.get_mesh_arrays()
	var normals := b.inverse().transposed()
	for i: int in a[Mesh.ARRAY_INDEX]:
		var normal: Vector3 = normals * a[Mesh.ARRAY_NORMAL][i]
		s.set_normal(normal.normalized())
		s.set_color(c.darkened(0.23 * maxf(0, -normal.normalized().y)))
		s.add_vertex(p + b * a[Mesh.ARRAY_VERTEX][i])


func garden(p: Vector3, width: float, flowers: bool) -> void:
	if flowers:
		tile(p, Vector3(1.27, 0.23, 0.41), Color("ba6754"), "ceramic")
	for i in 22:
		var x := rng.randf_range(-0.42, 0.42)
		var at := p + Vector3(x, 0.21 - 0.45 * x * x, rng.randf_range(-0.13, 0.13)) * width
		var green := Color("154f50").lerp(Color("98c84d"), rng.randf())
		oval(at, Vector3(0.19, 0.34, 0.17) * width, green, "foliage", rng.randf_range(-1, 1))
		if i % 3 == 0:
			var bud := at + Vector3(0, 0.11, 0.09) * width
			oval(
				bud,
				Vector3.ONE * 0.13 * width,
				Color("fa4a55") if flowers else Kit.BRASS,
				"foliage"
			)
			oval(
				bud + Vector3(0, 0.045, 0.045) * width,
				Vector3.ONE * 0.052 * width,
				Color("ffdf89"),
				"foliage"
			)


func goods(p: Vector3) -> void:
	for i in 10:
		var y := (i + 0.5) * 0.1
		var w := 0.71 + sin(y * PI) * 0.115
		var ring := i in [1, 8]
		oval(
			p + Vector3.UP * y,
			Vector3(w, 0.26 if not ring else 0.18, w) * (1.07 if ring else 1.0),
			Kit.INK if ring else Color("df9861"),
			"metal" if ring else "wood"
		)
	tile(p + Vector3(-0.58, 0.26, 0.11), Vector3(0.56, 0.52, 0.56), Color("bd8058"), "wood")
	for y: float in [0.06, 0.47]:
		tile(p + Vector3(-0.58, y, 0.11), Vector3(0.61, 0.11, 0.61), Color("f5bc77"), "wood")
	tile(
		p + Vector3(-0.58, 0.27, 0.41),
		Vector3(0.61, 0.09, 0.04),
		Color("f5bc77"),
		"wood",
		Basis(Vector3.BACK, 0.65)
	)


func build(q: Kit, args: PackedStringArray) -> void:
	rng.seed = 1975
	plain = "--matte" in args
	sphere.radial_segments = 8
	sphere.rings = 4
	for child in q.get_children():
		if child is Sprite3D:
			if child.texture == Kit.BLOOMS or child.texture == Kit.SHRUB:
				child.hide()
				garden(
					child.position,
					1.05 if child.texture == Kit.BLOOMS else 1.65,
					child.texture == Kit.BLOOMS
				)
			elif child.texture.resource_path.ends_with("prop_barrel.png"):
				child.hide()
				goods(child.position)
		if not child is MeshInstance3D or not child.mesh is BoxMesh or child == q.get("lens"):
			continue
		var box: BoxMesh = child.mesh
		var m := box.material as StandardMaterial3D
		var c := m.albedo_color
		if m.albedo_texture == Kit.SLATE and box.size.x > 3 and box.size.z > 3:
			var roof_tint := c if child.position.x > 0 else Color.WHITE
			for i in 10:
				for j in 12:
					var pos: Vector3 = (
						child.transform * Vector3((i - 4.5) * 0.382, 0.135, (j - 5.5) * 0.415)
					)
					tile(
						pos,
						Vector3(0.415, 0.11, 0.411),
						Color("215369").lerp(Color("579395"), rng.randf()) * roof_tint,
						"ceramic",
						child.basis * Basis(Vector3.BACK, -signf(child.rotation.z) * 0.12)
					)
		if m.albedo_texture and m.albedo_texture != Kit.PAVING:
			continue
		var kind := "stone" if m.albedo_texture else "plaster"
		if c == Kit.BRASS or c == Kit.INK:
			kind = "metal"
		elif c == Kit.OAK or c == Kit.BEAM:
			kind = "wood"
			c = c.lightened(0.32)
		elif m.shading_mode == BaseMaterial3D.SHADING_MODE_UNSHADED:
			kind = "crystal" if c.b > c.r else "glass"
		tile(child.position, box.size, c, kind, child.basis)
		child.free()
	for row in 7:
		for col in 13:
			var p := Vector3(-13.91 + col * 0.824 + (row % 2) * 0.3, 2.356, -0.61 + row * 0.53)
			tile(
				p,
				Vector3(0.819, 0.106, 0.525),
				Color("a29198").lerp(Color("efd3b3"), rng.randf_range(0.23, 0.8)),
				"stone"
			)
	for row in 7:
		for col in 14:
			var p := Vector3(3.62 + col * 0.824 + (row % 2) * 0.3, -0.044, -0.95 + row * 0.53)
			tile(
				p,
				Vector3(0.819, 0.106, 0.525),
				Color("9c8f9b").lerp(Color("e6cdb3"), rng.randf_range(0.2, 0.74)),
				"stone"
			)
	for x: float in [-8.9, -3.55]:
		for dx: float in [-0.16, 0.16]:
			for dz: float in [-0.16, 0.16]:
				tile(Vector3(x + dx, 4.4, -2 + dz), Vector3(0.042, 0.52, 0.042), Kit.INK, "metal")
		oval(Vector3(x, 4.89, -2), Vector3(0.19, 0.24, 0.19), Kit.BRASS, "metal")
	for key: Array in groups:
		var mesh := MeshInstance3D.new()
		var st: SurfaceTool = groups[key]
		st.index()
		mesh.mesh = st.commit()
		q.add_child(mesh)
	if not "--old-light" in args:
		light(q.get_parent(), args)


func light(root: Node, args: PackedStringArray) -> void:
	var sun: DirectionalLight3D = root.get_node("Sun")
	sun.rotation_degrees = Vector3(-36, -108, 0)
	sun.light_color = Color("ffcc94")
	sun.light_energy = 0.84
	sun.shadow_enabled = not "--no-shadow" in args
	sun.shadow_bias = 0.045
	sun.shadow_normal_bias = 0.72
	sun.shadow_blur = 2.2
	sun.directional_shadow_max_distance = 36
	var env: Environment = root.get_node("Dusk").environment
	env.ambient_light_color = Color("a2b5f5")
	env.ambient_light_energy = 0.68
	env.adjustment_enabled = true
	env.adjustment_contrast = 1.04
	env.adjustment_saturation = 1.09
	if "--advanced" in args:
		env.glow_enabled = true
		env.glow_intensity = 0.34
		sun.light_angular_distance = 1.5
		if RenderingServer.get_current_rendering_method() == "forward_plus":
			env.ssao_enabled = not "--no-ao" in args
			env.ssao_radius = 0.59
			env.ssao_intensity = 1.15
	if "--probe" in args:
		var probe := ReflectionProbe.new()
		probe.position = Vector3(-7, 4, 0)
		probe.size = Vector3(19, 10, 14)
		probe.intensity = 0.35
		root.get_node("Quay").add_child(probe)
	if "--soft-bay" in args:
		root.get_node("Sky/Bay").texture_filter = CanvasItem.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS
