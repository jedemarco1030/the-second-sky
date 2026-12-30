extends CharacterBody3D

var locked := false
var equipped := false


func _physics_process(delta: float) -> void:
	var axis := (
		Vector2.ZERO
		if locked
		else Input.get_vector("move_left", "move_right", "move_up", "move_down")
	)
	velocity = Vector3(
		axis.x * 4.2, -0.2 if is_on_floor() else velocity.y - 24.0 * delta, axis.y * 4.2
	)
	move_and_slide()
	$Look.pose(axis, equipped, delta)
