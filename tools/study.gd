extends "res://tools/port_test.gd"


func test() -> void:
	if "--C" in OS.get_cmdline_user_args():
		var look := port.get_node("Mira/Look") as preloadLook
		var model := look.model
		port.mira.equipped = true
		port.mira.set_physics_process(false)
		for axis: Vector2 in [Vector2.LEFT, Vector2.DOWN, Vector2.UP, Vector2.RIGHT]:
			look.pose(axis, true, 0)
			await get_tree().process_frame
			check(model.basis.z.dot(Vector3(axis.x, 0, axis.y)) > 0.99, "facing")
			check(port.camera.is_position_in_frustum(model.global_position + Vector3.UP), "tracked")
			var hand := model.rig.get_bone_global_pose(model.rig.find_bone("HandL"))
			check(
				model.grip.visible and model.grip.position.distance_to(hand.origin) < 0.001,
				"socket follows hand"
			)
		var first := model.socket.get_child(0).get_instance_id()
		model.swap(true)
		check(
			model.socket.get_child(0).get_instance_id() != first and model.alternate, "rapier swap"
		)
		look.switch_model()
		check(look.actor.visible and not model.visible, "sprite restored")
		look.switch_model()
		port.mira.equipped = false
		port.mira.set_physics_process(true)
	await super.test()


const preloadLook = preload("res://scripts/prototypes/look.gd")


func tour() -> void:
	await pause(2)
	await tap(KEY_Q)
	await pause(1)
	await walk("move_right", 44)
	await pause(1.2)
	await walk("move_right", 72)
	await pause(1.6)
	await walk("move_right", 104)
	await pause(0.8)
	await tap(KEY_E)
	check(port.dialogue.is_open, "Nell")
	await pause(3)
	await tap(KEY_ESCAPE)
	check(port.met, "dialogue closed")
	await walk("move_left", 232)
	await pause(0.6)
	await walk("move_down", 12)
	await pause(2)
	check(port.mira.position.y > 2.39 and port.mira.equipped, "armed return")


func pause(seconds: float) -> void:
	await get_tree().create_timer(seconds).timeout


func capture() -> void:
	DirAccess.make_dir_recursive_absolute(out)
	var start := Vector3(-8, 2.4, 0)
	await pause(5.0)
	await shot("market", start)
	if "--bench" in OS.get_cmdline_user_args():
		for i in 8:
			await RenderingServer.frame_post_draw
		var times: Array[float] = []
		var t := Time.get_ticks_usec()
		for i in 180 if "--long" in OS.get_cmdline_user_args() else 24:
			await RenderingServer.frame_post_draw
			var now := Time.get_ticks_usec()
			times.append((now - t) / 1000.0)
			t = now
		times.sort()
		print(
			"SAMPLE median/p95 ms, draws, primitives, objects, static MiB, GPU estimate MiB: ",
			[
				times[times.size() / 2],
				times[floori(times.size() * 0.95)],
				Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME),
				Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME),
				Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME),
				Performance.get_monitor(Performance.MEMORY_STATIC) / 1048576,
				Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) / 1048576
			]
		)
	if "--single" in OS.get_cmdline_user_args():
		return
	await shot("tovan", Vector3(-12.27, 2.4, 0.45))
	port.camera.size = 3.6
	port.get_node("HUD").hide()
	await shot("close", start)
	await tap(KEY_Q)
	await shot("weapon", start)
	if "--C" in OS.get_cmdline_user_args():
		var look := port.get_node("Mira/Look") as preloadLook
		look.model.swap(true)
		await shot("rapier", start)
		look.model.swap(false)
	port.camera.size = 10
	await shot("architecture", Vector3(-11, 2.4, 1.4))
	await shot("stairs", Vector3(0, 1.2, 0))
	await shot("materials", Vector3(-6, 2.4, 1.3))
	await shot("shadows", Vector3(-9, 2.4, 1))
	await shot("waterfront", Vector3(9.5, 0, 3.2))
	port.get_node("HUD").show()
	var mark := Vector3(6.3, 0, 0)
	await shot("pier", mark)
	await tap(KEY_E)
	check(port.dialogue.is_open, "conversation")
	await pause(1.2)
	await shot("dialogue", mark)
