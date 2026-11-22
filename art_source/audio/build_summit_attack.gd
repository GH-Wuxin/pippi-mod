extends SceneTree

# Times of the pen contact in the three full-length attack masters.
const CONTACT_SECONDS := [0.1305, 0.1455, 0.1225]
const AUDIO := "res://Pippi/audio/"


func _initialize() -> void:
	# The Architect waits 0.1 seconds normally and about 0.05 in fast and instant modes.
	var result := save_summit_sound("pippi_summit_attack.res", 0.105)
	if result == OK:
		result = save_summit_sound("pippi_summit_attack_fast.res", 0.050)
	quit(result)


func save_summit_sound(filename: String, lead: float) -> Error:
	var sound := AudioStreamRandomizer.new()
	sound.playback_mode = AudioStreamRandomizer.PLAYBACK_RANDOM_NO_REPEATS
	for index in CONTACT_SECONDS.size():
		var path := AUDIO + "pippi_attack_%d.wav" % (index + 1)
		var master := load(path) as AudioStreamWAV
		if not master or master.format != AudioStreamWAV.FORMAT_16_BITS or not master.stereo:
			push_error("A stereo PCM16 attack master is required at " + path)
			return ERR_INVALID_DATA

		# Keep the sound at its original speed. Only shorten the lead-in to the cinematic's wind-up.
		var skip_frames := maxi(0, roundi((float(CONTACT_SECONDS[index]) - lead) * master.mix_rate))
		var pcm := master.data.slice(skip_frames * 4)
		var fade_frames := roundi(0.006 * master.mix_rate)
		if pcm.size() < fade_frames * 4:
			return ERR_INVALID_DATA
		for frame in fade_frames:
			var gain := smoothstep(0.0, float(fade_frames - 1), float(frame))
			for channel in 2:
				var offset := frame * 4 + channel * 2
				pcm.encode_s16(offset, roundi(pcm.decode_s16(offset) * gain))

		var take := AudioStreamWAV.new()
		take.format = master.format
		take.mix_rate = master.mix_rate
		take.stereo = true
		take.data = pcm
		sound.add_stream(-1, take)
	return ResourceSaver.save(sound, AUDIO + filename, ResourceSaver.FLAG_COMPRESS)

