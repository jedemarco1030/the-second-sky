extends AudioStreamPlayer


func _ready() -> void:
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
	if AudioServer.get_driver_name() != "Dummy":
		play()
