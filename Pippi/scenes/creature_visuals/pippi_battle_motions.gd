extends RefCounted

# Frames are authored at 60 FPS. Upper-body offsets are fully applied above the hips and fade toward the shoes.
const FPS := 60.0
const CLIPS := {
	&"idle": {
		"end": 180,
		"cels": [[0, &"ready"], [67, &"ready_blink"], [76, &"ready"]],
		"upper": [[0, Vector2.ZERO], [43, Vector2(-2.5, 2.8)], [91, Vector2(-0.5, -1.5)], [139, Vector2(2.5, 1.0)], [180, Vector2.ZERO]],
		"tilt": [[0, 0.0], [44, -0.9], [90, 0.15], [137, 0.8], [180, 0.0]],
	},
	&"hurt": {
		"end": 49,
		"cels": [[0, &"ready"], [2, &"hit"], [35, &"ready"]],
		"shift": [[0, Vector2.ZERO], [5, Vector2(-10, -2)], [10, Vector2(-14, 0)], [24, Vector2(-12, 0)], [38, Vector2(-3, 0)], [49, Vector2.ZERO]],
		"upper": [[0, Vector2.ZERO], [6, Vector2(-11, 7)], [19, Vector2(-9, 8)], [34, Vector2(3, 3)], [49, Vector2.ZERO]],
		"tilt": [[0, 0.0], [6, -3.3], [22, -2.6], [37, 1.1], [49, 0.0]],
	},
	&"block": {
		"end": 60,
		"cels": [[0, &"ready"], [3, &"brace_mid"], [12, &"guard"], [41, &"brace_mid"], [55, &"ready"]],
		"shift": [[0, Vector2.ZERO], [10, Vector2(-4, 0)], [16, Vector2(3, 0)], [39, Vector2(3, 0)], [60, Vector2.ZERO]],
		"upper": [[0, Vector2.ZERO], [9, Vector2(-4, 8)], [15, Vector2(7, 11)], [33, Vector2(6, 9)], [48, Vector2(-1, 3)], [60, Vector2.ZERO]],
		"tilt": [[0, 0.0], [10, -1.5], [16, 1.6], [40, 1.1], [60, 0.0]],
	},
	&"attack": {
		"end": 56,
		"cels": [[0, &"ready"], [2, &"strike_wind"], [11, &"strike_mid"], [16, &"strike_touch"], [33, &"strike_mid"], [42, &"strike_wind"], [51, &"ready"]],
		"shift": [[0, Vector2.ZERO], [9, Vector2(-8, 0)], [13, Vector2(3, -3)], [18, Vector2(21, -3)], [23, Vector2(22, 0)], [32, Vector2(18, 0)], [42, Vector2(4, 0)], [56, Vector2.ZERO]],
		"upper": [[0, Vector2.ZERO], [9, Vector2(-5, 5)], [18, Vector2(9, -2)], [30, Vector2(8, 0)], [43, Vector2(-2, 3)], [56, Vector2.ZERO]],
		"tilt": [[0, 0.0], [9, -2.2], [18, 2.6], [30, 2.0], [43, -0.7], [56, 0.0]],
	},
	&"cast": {
		"end": 74,
		"cels": [[0, &"ready"], [4, &"cast_ready"], [20, &"cast_open"], [51, &"cast_ready"], [67, &"ready"]],
		"upper": [[0, Vector2.ZERO], [12, Vector2(5, 6)], [24, Vector2(-7, -4)], [46, Vector2(-6, -3)], [59, Vector2(2, 2)], [74, Vector2.ZERO]],
		"tilt": [[0, 0.0], [12, 1.5], [24, -2.2], [46, -1.6], [60, 0.6], [74, 0.0]],
	},
	&"power": {
		"end": 94,
		"cels": [
			[0, &"ready"], [5, &"power_load"], [18, &"power_mid"], [25, &"power_high"],
			[30, &"power_bridge"], [34, &"power"], [55, &"power_bridge"], [61, &"power_high"],
			[67, &"power_mid"], [73, &"power_soften"], [81, &"power_down"], [89, &"ready"],
		],
		"shift": [[0, Vector2.ZERO], [20, Vector2.ZERO], [28, Vector2(0, -5)], [34, Vector2(0, -16)], [40, Vector2(0, -22)], [45, Vector2(0, -21)], [52, Vector2(0, -11)], [59, Vector2.ZERO]],
		"upper": [[0, Vector2.ZERO], [14, Vector2(-2, 10)], [21, Vector2(0, 6)], [33, Vector2(1, -3)], [51, Vector2(1, -2)], [60, Vector2(0, 8)], [73, Vector2(0, 2)], [94, Vector2.ZERO]],
		"tilt": [[0, 0.0], [14, -1.5], [36, 1.1], [53, 0.4], [67, -0.8], [94, 0.0]],
	},
	&"die": {
		"end": 106,
		"cels": [[0, &"ready"], [3, &"hit"], [15, &"head_contact"], [34, &"crouch"], [48, &"crouch_low"], [63, &"defeat"]],
		"shift": [[0, Vector2.ZERO], [7, Vector2(-6, 0)], [19, Vector2(-4, 0)], [42, Vector2.ZERO]],
		"tilt": [[0, 0.0], [7, -2.0], [18, 0.3], [35, 0.0], [106, 0.0]],
	},
}
