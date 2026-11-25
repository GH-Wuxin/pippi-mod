extends RefCounted

# Frames are authored at 60 FPS. Upper-body offsets are fully applied above the hips and fade toward the shoes.
const Stylus = preload("res://Pippi/scenes/creature_visuals/pippi_stylus_motions.gd")
const FPS := 60.0
const CLIPS := {
	&"idle": {"end": Stylus.IDLE_FRAMES, "cels": [[0, &"ready"]]},
	&"hurt": {"end": Stylus.HURT_FRAMES, "cels": [[0, &"ready"]]},
	&"block": {"end": Stylus.BLOCK_FRAMES, "cels": [[0, &"ready"]]},
	&"attack": {"end": Stylus.ATTACK_FRAMES, "cels": [[0, &"ready"]]},
	&"cast": {"end": Stylus.CAST_FRAMES, "cels": [[0, &"ready"]]},
	&"power": {"end": Stylus.POWER_FRAMES, "speed": 1.3, "cels": [[0, &"ready"]]},
	&"die": {
		"end": 106,
		"cels": [[0, &"ready"], [3, &"hit"], [15, &"head_contact"], [34, &"crouch"], [48, &"crouch_low"], [63, &"defeat"]],
		"shift": [[0, Vector2.ZERO], [7, Vector2(-6, 0)], [19, Vector2(-4, 0)], [42, Vector2.ZERO]],
		"tilt": [[0, 0.0], [7, -2.0], [18, 0.3], [35, 0.0], [106, 0.0]],
	},
}
