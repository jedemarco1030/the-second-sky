extends Node

var port := preload("res://scenes/prototypes/harbor_hd2d.tscn").instantiate()
var failed := false
var out := ""


func _ready() -> void:
	add_child(port)
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--out="):
			out = arg.trim_prefix("--out=")
	if "--tour" in OS.get_cmdline_user_args():
		await tour()
	elif not out.is_empty():
		await capture()
	else:
		await test()
	print("PORT FAILED" if failed else "PORT PASSED")
	get_tree().quit(1 if failed else 0)


func check(ok: bool, label: String) -> void:
	print("ok " if ok else "FAIL ", label, " ", port.mira.position)
	failed = failed or not ok


func walk(action: String, frames: int) -> void:
	Input.action_press(action)
	for i in frames:
		await get_tree().physics_frame
	Input.action_release(action)
	await get_tree().process_frame


func tap(code: int, pad := false) -> void:
	for pressed: bool in [true, false]:
		var e: InputEvent = InputEventJoypadButton.new() if pad else InputEventKey.new()
		if pad:
			e.button_index = code
		else:
			e.keycode = code
			e.physical_keycode = code
		e.pressed = pressed
		Input.parse_input_event(e)
		await get_tree().process_frame


func tour() -> void:
	await get_tree().create_timer(4.8).timeout
	await walk("move_right", 42)
	await get_tree().create_timer(1.5).timeout
	await walk("move_right", 74)
	await get_tree().create_timer(1.4).timeout
	await walk("move_right", 104)
	await get_tree().create_timer(0.65).timeout
	await tap(KEY_E)
	check(port.dialogue.is_open, "Nell greeting")
	await get_tree().create_timer(3.4).timeout
	await tap(KEY_E)
	await get_tree().create_timer(2.6).timeout
	await tap(KEY_ESCAPE)
	check(port.met, "Nell met")
	await walk("move_right", 38)
	await walk("move_down", 130)
	await get_tree().create_timer(0.8).timeout
	await tap(KEY_E)
	check(port.dialogue.is_open and port.focus == 2, "receiver")
	await get_tree().create_timer(3.35).timeout
	await tap(KEY_ESCAPE)
	await tap(KEY_Q)
	await get_tree().create_timer(1.7).timeout
	check(port.discovered and port.mira.equipped, "receiver and blade")
	await walk("move_up", 124)
	await walk("move_left", 270)
	await get_tree().create_timer(1.2).timeout
	check(port.mira.position.y > 2.39, "back in Upper Calloway")


func test() -> void:
	await get_tree().physics_frame
	check(
		(
			port.camera.projection == Camera3D.PROJECTION_ORTHOGONAL
			and port.camera.rotation_degrees.is_equal_approx(Vector3(-35, 15, 0))
			and port.camera.size == 10
		),
		"approved lens"
	)
	var look = port.get_node("Mira/Look")
	for axis: Vector2 in [Vector2.LEFT, Vector2.RIGHT, Vector2.UP, Vector2.DOWN]:
		var attached := true
		for i in 8:
			look.pose(axis, true, 0, 1.82 / 8.0)
			var hand: Vector3 = look.blade.position - look.blade.basis.y * 0.396
			attached = (
				attached
				and look.blade.visible
				and hand.y > 0.7
				and hand.y < 0.83
				and absf(hand.x) < 0.4
			)
		check(attached, "grip range " + str(axis))
	await walk("move_right", 116)
	check(absf(port.mira.position.y - 1.2) < 0.25, "mid descent")
	await walk("move_right", 108)
	check(port.mira.position.y < 0.1 and port.arrived and port.focus == 0, "waterfront")
	await tap(JOY_BUTTON_A, true)
	var at: Vector3 = port.mira.position
	await walk("move_left", 12)
	check(port.dialogue.is_open and port.mira.position.distance_to(at) < 0.01, "dialogue lock")
	await tap(KEY_ESCAPE)
	check(port.met and not port.dialogue.is_open, "Nell objective")
	await tap(KEY_Q)
	await tap(JOY_BUTTON_Y, true)
	check(
		port.mira.equipped and port.camera.projection == Camera3D.PROJECTION_PERSPECTIVE,
		"equipment and camera"
	)
	await tap(KEY_F3)
	check(port.get_node("HUD/Keys").visible, "developer panel")
	await tap(KEY_F3)
	check(not port.get_node("HUD/Keys").visible, "clean view")
	await walk("move_right", 192)
	check(port.mira.position.y > 1 and port.mira.position.x > 19, "timber stair ascent")
	await walk("move_left", 192)
	check(port.mira.position.y < 0.1 and port.focus == 0, "timber stair descent")
	await walk("move_right", 35)
	await walk("move_down", 145)
	check(port.focus == 2 and port.mira.position.z < 9.0, "gauge collision")
	await tap(KEY_E)
	await tap(KEY_ESCAPE)
	check(port.discovered, "optional discovery")
	await walk("move_up", 124)
	await walk("move_left", 301)
	check(absf(port.mira.position.y - 2.4) < 0.1, "return ascent")
	await walk("move_up", 42)
	check(port.mira.position.z > -1.39 and port.mira.position.z < -0.9, "house collision")
	GameState.capture_scene_changes = true
	await walk("move_down", 22)
	await walk("move_left", 26)
	await tap(KEY_E)
	await tap(KEY_ESCAPE)
	check(GameState.last_scene_request == GameState.SEAWALL_SCENE, "Tovan routes to battle")


func shot(label: String, pos: Vector3) -> void:
	port.mira.position = pos
	port.camera.position = port.target()
	for i in 3:
		await RenderingServer.frame_post_draw
	var frame := get_viewport().get_texture().get_image()
	check(frame.save_png(out.path_join(label + ".png")) == OK, label)


func capture() -> void:
	if DisplayServer.get_name() == "headless" or DirAccess.make_dir_recursive_absolute(out) != OK:
		failed = true
		return
	await get_tree().create_timer(3.5).timeout
	var view := get_viewport().get_viewport_rid()
	RenderingServer.viewport_set_measure_render_time(view, true)
	for sample in 3:
		var start := Time.get_ticks_usec()
		for i in 30:
			await RenderingServer.frame_post_draw
		var ms := (Time.get_ticks_usec() - start) / 30000.0
		print(
			"ms/FPS/draws/primitives/objects/static MiB/render CPU/GPU ms: ",
			[
				ms,
				1000.0 / ms,
				RenderingServer.get_rendering_info(
					RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME
				),
				RenderingServer.get_rendering_info(
					RenderingServer.RENDERING_INFO_TOTAL_PRIMITIVES_IN_FRAME
				),
				RenderingServer.get_rendering_info(
					RenderingServer.RENDERING_INFO_TOTAL_OBJECTS_IN_FRAME
				),
				OS.get_static_memory_usage() / 1048576.0,
				RenderingServer.viewport_get_measured_render_time_cpu(view),
				RenderingServer.viewport_get_measured_render_time_gpu(view)
			]
		)
	RenderingServer.viewport_set_measure_render_time(view, false)
	if "--bench" in OS.get_cmdline_user_args():
		return
	var base: Vector3 = port.camera.rotation_degrees
	var mark := Vector3(-3.5, 2.4, 0)
	for angle: Vector2 in [Vector2(30, 0), Vector2(35, 15), Vector2(40, 25)]:
		port.camera.rotation_degrees = Vector3(-angle.x, angle.y, 0)
		for mode in [Camera3D.PROJECTION_ORTHOGONAL, Camera3D.PROJECTION_PERSPECTIVE]:
			port.camera.projection = mode
			await shot(
				"%d-%d-%s" % [angle.x, angle.y, "ortho" if mode == 1 else "perspective"], mark
			)
	port.camera.rotation_degrees = base
	port.camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	await shot("entrance", Vector3(-8, 2.4, 0))
	var size: float = port.camera.size
	port.camera.size = 4.7
	await shot("close", Vector3(-8, 2.4, 0))
	port.mira.set_physics_process(false)
	for i in 8:
		port.get_node("Mira/Look").pose(Vector2.RIGHT, true, 0, 1.82 / 8.0)
		await RenderingServer.frame_post_draw
		check(
			(
				get_viewport().get_texture().get_image().save_png(out.path_join("cycle%d.png" % i))
				== OK
			),
			"stride"
		)
	port.mira.set_physics_process(true)
	port.camera.size = size
	await shot("workshop", Vector3(13.4, 0, 0))
	port.camera.size = 16
	await shot("aerials", Vector3(13.4, 0, -1))
	await shot("chimneys", Vector3(-10.5, 2.4, -1))
	port.camera.size = size
	await shot("market", Vector3(-5.6, 2.4, 0))
	Input.action_press("move_right")
	await shot("walking", Vector3(-7.6, 2.4, 0))
	Input.action_release("move_right")
	await shot("architecture", Vector3(-11, 2.4, 0))
	await shot("top", Vector3(-3.5, 2.4, 0))
	await shot("middle", Vector3(0, 1.2, 0))
	await shot("waterfront", Vector3(9.5, 0, 3.2))
	await shot("dock", Vector3(9.5, 0, 8))
	await shot("gangway", Vector3(17.5, 0.53, -0.7))
	var pier := Vector3(8.42, 0, 0.2)
	await shot("nell", pier)
	await tap(KEY_Q)
	await shot("blade", pier)
	await tap(KEY_C)
	await shot("perspective", pier)
	await tap(KEY_E)
	await get_tree().create_timer(1.8).timeout
	check(port.dialogue.is_open, "dialogue visible")
	await shot("dialogue", pier)
