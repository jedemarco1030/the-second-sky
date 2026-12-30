extends AudioStreamPlayer

@export var score: AudioStream
@export var score_db := -16.0
@export var steps_db := -18.0
var steps := AudioStreamPlayer.new()
var surfaces: Array[AudioStreamWAV] = []


func strike(hz: float, decay: float) -> AudioStreamWAV:
	var clip := AudioStreamWAV.new()
	clip.format = AudioStreamWAV.FORMAT_16_BITS
	clip.mix_rate = 16000
	var samples := PackedByteArray()
	samples.resize(6400)
	var noise := RandomNumberGenerator.new()
	noise.seed = 80
	for i in 3200:
		var t := i / 16000.0
		var hit := sin(t * TAU * hz) * exp(-decay * t) + noise.randf_range(-1, 1) * exp(-80 * t)
		samples.encode_s16(i * 2, int(hit * 13500 * minf(1, t * 800)))
	clip.data = samples
	return clip


func footstep(p: Vector3) -> void:
	var timber := (p.z > 3 and p.x > 8 and p.x < 11) or (p.x > 16 and p.x < 19)
	steps.stream = surfaces[int(timber)]
	steps.pitch_scale = 1.0 + 0.06 * sin(p.x * 3 + p.z * 4)
	if AudioServer.get_driver_name() != "Dummy" or OS.has_feature("movie"):
		steps.play()


func _ready() -> void:
	add_child(steps)
	steps.volume_db = steps_db
	surfaces.assign([strike(205, 53), strike(124, 28)])
	if score:
		var music := AudioStreamPlayer.new()
		add_child(music)
		music.stream = score
		music.volume_db = score_db
		music.play()
	var rng := RandomNumberGenerator.new()
	rng.seed = 41
	var loop := AudioStreamWAV.new()
	loop.format = AudioStreamWAV.FORMAT_16_BITS
	loop.mix_rate = 16000
	loop.loop_mode = AudioStreamWAV.LOOP_FORWARD
	loop.loop_end = loop.mix_rate * 12
	var pcm := PackedByteArray()
	pcm.resize(loop.loop_end * 2)
	var wind := 0.0
	for i in loop.loop_end:
		var phase := TAU * i / loop.loop_end
		wind = lerpf(wind, rng.randf_range(-1, 1), 0.12)
		var swell := 0.54 - 0.33 * cos(phase * 2) - 0.21 * cos(phase * 3)
		pcm.encode_s16(i * 2, int(wind * swell * 28500))
	loop.data = pcm
	stream = loop
	if AudioServer.get_driver_name() != "Dummy" or OS.has_feature("movie"):
		play()
