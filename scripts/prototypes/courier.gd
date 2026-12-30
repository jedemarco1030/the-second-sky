extends Node3D

var rig: Skeleton3D
var grip := BoneAttachment3D.new()
var socket := Node3D.new()
var phase := 0.0
var weight := 0.0
var heading := PI / 12
var alternate := false
var bones: Dictionary = {}


func _ready() -> void:
	var model := (load(model_path()) as PackedScene).instantiate()
	add_child(model)
	for part: MeshInstance3D in model.find_children("*", "MeshInstance3D", true, false):
		part.layers = 3
	var fill := OmniLight3D.new()
	fill.light_cull_mask = 2
	fill.position = Vector3(0.48, 2.06, 1.29)
	fill.light_color = Color("ffe1c7")
	fill.light_energy = 0.58
	fill.omni_range = 2.5
	add_child(fill)
	rig = model.find_children("*", "Skeleton3D", true, false)[0]
	for i in rig.get_bone_count():
		bones[rig.get_bone_name(i)] = i
	rig.add_child(grip)
	grip.bone_name = "HandL"
	grip.add_child(socket)
	socket.basis = (
		rig.get_bone_global_rest(bones["HandL"]).basis.inverse()
		* Basis(Vector3.BACK, 0.87)
		* Basis(Vector3.RIGHT, 0.38)
	)
	rotation.y = heading
	swap("--rapier" in OS.get_cmdline_user_args())


func swap(rapier: bool) -> void:
	alternate = rapier
	for child in socket.get_children():
		child.free()
	if refined():
		var weapon := "rapier" if rapier else "sword"
		socket.add_child(
			(load("res://art/characters/%s.glb" % weapon) as PackedScene).instantiate()
		)
		return
	piece(-0.015, 0.28, 0.026, 0.026, "3d2432")
	piece(-0.17, 0.083, 0.024, 0.056, "efad46")
	piece(0.134, 0.048, 0.077, 0.077, "ffc15b").scale.x = 1.92
	piece(0.141, 0.1, 0.05, 0.05, "42eada").position.z = 0.051
	var length := 0.96 if rapier else 0.72
	var radius := 0.032 if rapier else 0.069
	piece(0.16 + length / 2, length, radius, radius * 0.55, "84f4ee" if rapier else "eaf4ff").scale.z = 0.51
	piece(0.16 + length + 0.09, 0.18, radius * 0.55, 0, "d9fcff").scale.z = 0.51


## --C2 selects the Milestone 1.95 model; --heads=3.3|3.8|4 picks its proportions.
static func refined() -> bool:
	return "--C2" in OS.get_cmdline_user_args()


static func model_path() -> String:
	if not refined():
		return "res://art/port/mira.glb"
	var heads := "38"
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--heads="):
			heads = str(int(round(arg.trim_prefix("--heads=").to_float() * 10)))
	return "res://art/characters/mira_%s.glb" % heads


func piece(y: float, h: float, r: float, top: float, tint: String) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	var geo := CylinderMesh.new()
	geo.radial_segments = 6
	geo.height = h
	geo.top_radius = top
	geo.bottom_radius = r
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color(tint)
	mat.metallic = 0.37
	mat.roughness = 0.26
	if y > 0.18:
		mat.emission_enabled = true
		mat.emission = mat.albedo_color
		mat.emission_energy_multiplier = 0.31
	geo.material = mat
	node.mesh = geo
	node.position.y = y
	socket.add_child(node)
	return node


func turn(joint: String, angles: Vector3) -> void:
	var i: int = bones[joint]
	var rest := rig.get_bone_global_rest(i).basis
	rig.set_bone_pose_rotation(
		i,
		(
			(rig.get_bone_rest(i).basis * rest.inverse() * Basis.from_euler(angles) * rest)
			. get_rotation_quaternion()
		)
	)


func animate(axis: Vector2, armed: bool, dt: float, distance: float, time: float) -> void:
	if axis.length_squared() > 0.01:
		heading = atan2(axis.x, axis.y)
	rotation.y = lerp_angle(rotation.y, heading, 1 - exp(-dt * 19) if dt > 0 else 1.0)
	grip.visible = armed
	phase = fmod(phase + distance * TAU / 1.82, TAU)
	weight = move_toward(weight, 1.0 if distance > 0.001 else 0.0, dt * 9)
	var sway := sin(time * 2.6)
	var stride := sin(phase) * weight
	turn("Chest", Vector3(0.06 * weight + 0.021 * sway, -0.12 * stride, 0.03 * stride))
	turn("Head", Vector3(-0.23 + 0.018 * sway, 0.08 * stride, -0.035 * stride))
	turn("Tail", Vector3(0.56 * weight + 0.09 * sway, 0.16 * stride, 0))
	rig.set_bone_pose_scale(bones["Eyes"], Vector3(1, 0.055 if fmod(time, 4.6) > 4.46 else 1, 1))
	position.y = 0.014 - 0.107 * stride * stride
	for side: String in ["L", "R"]:
		var s := 1 if side == "L" else -1
		var knee := maxf(0, -s * cos(phase)) * 0.76 * weight
		var swing := s * stride * 0.59
		turn("Leg" + side, Vector3(swing - knee * 0.45, 0, 0))
		turn("Knee" + side, Vector3(knee, 0, 0))
		turn("Foot" + side, Vector3(-swing - knee * 0.22, 0, 0))
		turn(
			"Arm" + side,
			Vector3(
				(
					-swing * (0.27 if armed and s == 1 else 0.76)
					- (0.34 if armed and s == 1 else 0.035 * sway)
				),
				0,
				-s * 0.07
			)
		)
		turn("Hand" + side, Vector3(swing * 0.24, 0, 0))
