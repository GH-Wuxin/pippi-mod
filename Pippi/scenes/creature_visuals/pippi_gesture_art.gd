extends RefCounted

const PoseFrame := preload("res://Pippi/scenes/creature_visuals/pippi_pose_mesh.gd")
const ROOT := "res://Pippi/images/creature_visuals/pippi/stylus/"
const INPUTS := [preload(ROOT + "gesture_inputs.png"), preload(ROOT + "gesture_inputs_wounded.png")]
const REACTIONS := [preload(ROOT + "gesture_reactions.png"), preload(ROOT + "gesture_reactions_wounded.png")]
const ACTIONS := [preload(ROOT + "gesture_actions.png"), preload(ROOT + "gesture_actions_wounded.png")]

const SETTLE := preload(ROOT + "gesture_settle.png")

# Atlas pair, tile, uniform scale, then the floor origin, face and leading hand.
const ATLAS_POSES := {
	&"lower_hands": [[SETTLE, SETTLE], Vector2i(0, 0), 0.523, Vector2(243, 502), Vector2(269, 92), Vector2(395, 164)],
	&"bend_knees": [[SETTLE, SETTLE], Vector2i(1, 0), 0.520, Vector2(239, 502), Vector2(266, 119), Vector2(386, 240)],
	&"reach_down": [[SETTLE, SETTLE], Vector2i(2, 0), 0.520, Vector2(229, 502), Vector2(272, 164), Vector2(367, 387)],
	&"key_left": [INPUTS, Vector2i(0, 0), 0.52, Vector2(244, 502), Vector2(270, 92), Vector2(318, 268)],
	&"key_right": [INPUTS, Vector2i(1, 0), 0.52, Vector2(241, 503), Vector2(255, 92), Vector2(350, 268)],
	&"catch": [INPUTS, Vector2i(2, 0), 0.52, Vector2(247, 503), Vector2(253, 92), Vector2(377, 141)],
	&"release": [INPUTS, Vector2i(0, 1), 0.52, Vector2(250, 503), Vector2(269, 92), Vector2(425, 121)],
	&"pedal": [INPUTS, Vector2i(1, 1), 0.52, Vector2(255, 503), Vector2(259, 94), Vector2(339, 257)],
	&"kneel": [INPUTS, Vector2i(2, 1), 0.52, Vector2(197, 502), Vector2(278, 174), Vector2(403, 393)],
	&"startled": [REACTIONS, Vector2i(0, 0), 0.535, Vector2(265, 504), Vector2(275, 92), Vector2(341, 148)],
	&"brace_open": [REACTIONS, Vector2i(1, 0), 0.512, Vector2(247, 504), Vector2(255, 92), Vector2(328, 205)],
	&"fist": [REACTIONS, Vector2i(2, 0), 0.535, Vector2(247, 504), Vector2(250, 92), Vector2(318, 237)],
	&"reach": [REACTIONS, Vector2i(0, 1), 0.535, Vector2(260, 504), Vector2(278, 93), Vector2(402, 182)],
	&"point": [REACTIONS, Vector2i(1, 1), 0.512, Vector2(243, 504), Vector2(255, 92), Vector2(403, 160)],
	&"gather": [REACTIONS, Vector2i(2, 1), 0.512, Vector2(251, 504), Vector2(253, 92), Vector2(287, 243)],
	&"open_hands": [ACTIONS, Vector2i(0, 0), 0.517, Vector2(254, 501), Vector2(253, 94), Vector2(351, 194)],
	&"offer": [ACTIONS, Vector2i(1, 0), 0.517, Vector2(251, 503), Vector2(251, 95), Vector2(354, 195)],
	&"palm_guard": [ACTIONS, Vector2i(2, 0), 0.514, Vector2(247, 502), Vector2(250, 95), Vector2(341, 172)],
	&"huddle": [ACTIONS, Vector2i(0, 1), 0.515, Vector2(245, 497), Vector2(267, 144), Vector2(311, 243)],
	&"combo_ready": [ACTIONS, Vector2i(1, 1), 0.53, Vector2(228, 498), Vector2(250, 93), Vector2(332, 186)],
	&"combo_contact": [ACTIONS, Vector2i(2, 1), 0.53, Vector2(234, 500), Vector2(253, 93), Vector2(388, 156)],
}
const WOUNDED := {
	&"key_left": [Vector2(243, 503), Vector2(268, 92), Vector2(318, 269)],
	&"key_right": [Vector2(240, 504), Vector2(254, 92), Vector2(350, 269)],
	&"catch": [Vector2(214, 504), Vector2(221, 92), Vector2(344, 141)],
	&"release": [Vector2(250, 503), Vector2(270, 92), Vector2(426, 121)],
	&"pedal": [Vector2(255, 503), Vector2(259, 94), Vector2(339, 257)],
	&"kneel": [Vector2(166, 503), Vector2(247, 174), Vector2(371, 393)],
	&"startled": [Vector2(264, 506), Vector2(273, 91), Vector2(341, 147)],
	&"brace_open": [Vector2(245, 506), Vector2(251, 91), Vector2(329, 204)],
	&"fist": [Vector2(246, 506), Vector2(248, 91), Vector2(318, 237)],
	&"reach": [Vector2(259, 505), Vector2(275, 91), Vector2(402, 181)],
	&"point": [Vector2(242, 506), Vector2(252, 90), Vector2(400, 157)],
	&"gather": [Vector2(249, 505), Vector2(249, 90), Vector2(287, 242)],
	&"open_hands": [Vector2(254, 502), Vector2(252, 93), Vector2(352, 194)],
	&"offer": [Vector2(250, 503), Vector2(250, 94), Vector2(355, 194)],
	&"palm_guard": [Vector2(247, 503), Vector2(250, 93), Vector2(342, 171)],
	&"huddle": [Vector2(244, 498), Vector2(269, 112), Vector2(314, 214)],
	&"combo_ready": [Vector2(226, 499), Vector2(250, 92), Vector2(332, 185)],
	&"combo_contact": [Vector2(233, 501), Vector2(252, 92), Vector2(390, 156)],
}
const SOLES := {
	&"lower_hands": [Vector4(188, 502, 298, 500), Vector4(188, 502, 298, 500)],
	&"bend_knees": [Vector4(188, 502, 283, 500), Vector4(188, 502, 283, 500)],
	&"reach_down": [Vector4(186, 502, 259, 499), Vector4(186, 502, 259, 499)],
	&"key_left": [Vector4(192, 502, 308, 501), Vector4(191, 503, 309, 502)],
	&"key_right": [Vector4(189, 503, 308, 501), Vector4(188, 504, 309, 502)],
	&"catch": [Vector4(169, 503, 333, 502), Vector4(136, 504, 300, 503)],
	&"release": [Vector4(150, 503, 362, 502), Vector4(150, 503, 362, 502)],
	&"pedal": [Vector4(170, 503, 355, 481), Vector4(169, 503, 355, 481)],
	&"kneel": [Vector4(112, 485, 270, 502), Vector4(81, 487, 239, 503)],
	&"startled": [Vector4(228, 503, 325, 502), Vector4(226, 506, 325, 504)],
	&"brace_open": [Vector4(210, 503, 307, 502), Vector4(209, 506, 307, 504)],
	&"fist": [Vector4(210, 503, 307, 502), Vector4(210, 506, 307, 504)],
	&"reach": [Vector4(221, 503, 324, 502), Vector4(220, 505, 325, 504)],
	&"point": [Vector4(207, 503, 302, 502), Vector4(205, 505, 304, 504)],
	&"gather": [Vector4(217, 503, 313, 502), Vector4(215, 505, 313, 503)],
	&"open_hands": [Vector4(213, 501, 311, 499), Vector4(212, 502, 311, 501)],
	&"offer": [Vector4(212, 503, 312, 501), Vector4(211, 503, 311, 502)],
	&"palm_guard": [Vector4(203, 502, 310, 499), Vector4(202, 503, 310, 500)],
	&"huddle": [Vector4(215, 497, 290, 495), Vector4(214, 498, 289, 496)],
	&"combo_ready": [Vector4(168, 498, 306, 498), Vector4(168, 499, 307, 499)],
	&"combo_contact": [Vector4(154, 500, 321, 499), Vector4(154, 501, 321, 500)],
}

static var _registered := [{}, {}]


static func has_clip(clip: StringName) -> bool:
	return ATLAS_POSES.has(clip)


static func layer(clip: StringName, wounded: bool) -> Array:
	var frames: Dictionary = _registered[int(wounded)]
	if not frames.has(clip):
		frames[clip] = _register(clip, wounded)
	var entry: Array = frames[clip]
	return [entry[0], entry[1], Vector2.RIGHT, 1.0, entry[2], []]


static func _register(clip: StringName, wounded: bool) -> Array:
	var pose: Array = ATLAS_POSES[clip]
	var region := Rect2(Vector2(pose[1]) * 512.0, Vector2(512, 512))
	if wounded and pose[0][0] == SETTLE:
		region.position.y += 512.0
	var marks: Array = WOUNDED[clip] if wounded and WOUNDED.has(clip) else pose.slice(3)
	var shoe_pixels: Vector4 = SOLES[clip][int(wounded)]
	var painting := _painting(pose[0][int(wounded)], region, marks[0], marks[1], marks[2], pose[2], shoe_pixels)
	var cel: PoseFrame = painting[0]
	cel.fixed_contacts = clip in [&"pedal", &"key_left", &"key_right", &"catch", &"release"]
	return painting


static func _painting(texture: Texture2D, region: Rect2, origin: Vector2, face: Vector2, hand: Vector2,
		size: float, shoe_pixels: Vector4) -> Array:
	var head := (face - origin) * size
	var rear := (Vector2(shoe_pixels.x, shoe_pixels.y) - origin) * size
	var front := (Vector2(shoe_pixels.z, shoe_pixels.w) - origin) * size
	var marks := PackedVector2Array([head, head * Vector2(0.4, 0.48), rear, front])
	var extent := Vector2(94, 90) / size
	var portrait := Rect2(region.position + face - extent * 0.5, extent).intersection(region)
	var cel := PoseFrame.new(texture, region, Rect2(-origin * size, region.size * size), marks, true)
	return [cel, (hand - origin) * size, portrait]
