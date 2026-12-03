extends RefCounted

const ROOT := "res://Pippi/images/act4/"
# Each entry is a complete drawing, its shoe origin, a uniform scale and the leading hand.
# Measure the actual drawings. The two rows do not always meet at the sheet midpoint.
const CEL := {
	"downbeat1": ["downbeat", Rect2(211, 46, 230, 461), Vector2(112, 456), .806, Vector2(-66, -423)],
	"downbeat2": ["downbeat", Rect2(635, 36, 258, 471), Vector2(142, 466), .806, Vector2(-133, -459)],
	"downbeat3": ["downbeat", Rect2(1061, 4, 291, 503), Vector2(173, 498), .806, Vector2(-164, -490)],
	"downbeat4": ["downbeat", Rect2(132, 532, 312, 477), Vector2(193, 472), .806, Vector2(-183, -464)],
	"downbeat5": ["downbeat", Rect2(558, 555, 340, 454), Vector2(222, 449), .806, Vector2(-211, -348)],
	"downbeat6": ["downbeat", Rect2(1059, 576, 312, 433), Vector2(183, 428), .806, Vector2(-173, -175)],
	"turn1": ["turn", Rect2(79, 29, 377, 480), Vector2(182, 475), .779, Vector2(-140, -251)],
	"turn2": ["turn", Rect2(593, 32, 353, 478), Vector2(182, 473), .779, Vector2(107, -409)],
	"turn3": ["turn", Rect2(1041, 29, 412, 481), Vector2(245, 476), .779, Vector2(140, -420)],
	"turn4": ["turn", Rect2(44, 536, 417, 477), Vector2(245, 472), .779, Vector2(-202, -349)],
	"turn5": ["turn", Rect2(498, 539, 452, 474), Vector2(272, 469), .779, Vector2(-226, -362)],
	"turn6": ["turn", Rect2(1083, 563, 381, 449), Vector2(191, 444), .779, Vector2(-151, -163)],
	"weight1": ["weight", Rect2(51, 84, 436, 395), Vector2(236, 390), .734, Vector2(-197, -158)],
	"weight2": ["weight", Rect2(565, 108, 437, 371), Vector2(239, 366), .734, Vector2(-202, -124)],
	"weight3": ["weight", Rect2(1052, 138, 468, 341), Vector2(269, 336), .734, Vector2(-218, -91)],
	"weight4": ["weight", Rect2(72, 644, 435, 350), Vector2(231, 345), .734, Vector2(-193, -120)],
	"weight5": ["weight", Rect2(595, 608, 416, 386), Vector2(213, 381), .734, Vector2(-175, -148)],
	"weight6": ["weight", Rect2(1124, 578, 399, 416), Vector2(195, 411), .734, Vector2(-141, -159)],
	"aim1": ["aim", Rect2(176, 19, 234, 479), Vector2(111, 474), .788, Vector2(41, -332)],
	"aim2": ["aim", Rect2(622, 19, 283, 479), Vector2(157, 474), .788, Vector2(-151, -394)],
	"aim3": ["aim", Rect2(1065, 19, 335, 479), Vector2(210, 474), .788, Vector2(-201, -436)],
	"aim4": ["aim", Rect2(140, 529, 297, 482), Vector2(168, 477), .788, Vector2(-161, -382)],
	"aim5": ["aim", Rect2(568, 534, 338, 477), Vector2(210, 472), .788, Vector2(-202, -347)],
	"aim6": ["aim", Rect2(1067, 547, 334, 464), Vector2(201, 459), .788, Vector2(-193, -223)],
	"cross1": ["cross", Rect2(115, 22, 306, 485), Vector2(146, 480), .772, Vector2(-15, -350)],
	"cross2": ["cross", Rect2(575, 7, 352, 500), Vector2(190, 495), .772, Vector2(-180, -478)],
	"cross3": ["cross", Rect2(1096, 28, 333, 479), Vector2(170, 474), .772, Vector2(-160, -214)],
	"cross4": ["cross", Rect2(102, 535, 330, 483), Vector2(158, 478), .772, Vector2(-39, -298)],
	"cross5": ["cross", Rect2(526, 534, 410, 484), Vector2(240, 479), .772, Vector2(-225, -391)],
	"cross6": ["cross", Rect2(1049, 539, 397, 480), Vector2(221, 475), .772, Vector2(-200, -437)],
	"return1": ["return", Rect2(52, 174, 435, 293), Vector2(244, 288), .776, Vector2(-205, -83)],
	"return2": ["return", Rect2(613, 119, 373, 348), Vector2(189, 343), .776, Vector2(-132, -126)],
	"return3": ["return", Rect2(1120, 80, 357, 387), Vector2(182, 382), .776, Vector2(-103, -149)],
	"return4": ["return", Rect2(133, 555, 306, 457), Vector2(153, 452), .776, Vector2(-67, -189)],
	"return5": ["return", Rect2(656, 541, 238, 472), Vector2(115, 467), .776, Vector2(-61, -193)],
	"return6": ["return", Rect2(1181, 520, 201, 493), Vector2(96, 488), .776, Vector2(-61, -197)],
	"arc1": ["arc", Rect2(115, 37, 330, 469), Vector2(158, 464), 0.78, Vector2(-38, -288)],
	"arc2": ["arc", Rect2(608, 37, 332, 469), Vector2(158, 464), 0.78, Vector2(-114, -395)],
	"arc3": ["arc", Rect2(1069, 10, 393, 496), Vector2(214, 491), 0.78, Vector2(-176, -452)],
	"arc4": ["arc", Rect2(52, 544, 443, 460), Vector2(255, 455), 0.78, Vector2(-214, -366)],
	"arc5": ["arc", Rect2(554, 562, 431, 442), Vector2(245, 437), 0.78, Vector2(-203, -223)],
	"arc6": ["arc", Rect2(1117, 565, 360, 439), Vector2(173, 434), 0.78, Vector2(-120, -160)],
	"conduct1": ["conduct", Rect2(129, 23, 276, 467), Vector2(154, 462), 0.805, Vector2(-119, -215)],
	"conduct2": ["conduct", Rect2(554, 23, 360, 467), Vector2(238, 462), 0.805, Vector2(-185, -360)],
	"conduct3": ["conduct", Rect2(1074, 14, 349, 476), Vector2(227, 471), 0.805, Vector2(-182, -438)],
	"conduct4": ["conduct", Rect2(155, 513, 250, 490), Vector2(128, 485), 0.805, Vector2(-78, -453)],
	"conduct5": ["conduct", Rect2(600, 539, 312, 464), Vector2(190, 459), 0.805, Vector2(-159, -361)],
	"conduct6": ["conduct", Rect2(1114, 538, 307, 465), Vector2(183, 460), 0.805, Vector2(-147, -219)],
	"jab1": ["jab", Rect2(138, 23, 267, 466), Vector2(128, 461), 0.784, Vector2(-12, -292)],
	"jab2": ["jab", Rect2(636, 23, 270, 466), Vector2(129, 461), 0.784, Vector2(-21, -285)],
	"jab3": ["jab", Rect2(1125, 19, 290, 470), Vector2(145, 465), 0.784, Vector2(-106, -322)],
	"jab4": ["jab", Rect2(64, 533, 351, 470), Vector2(203, 465), 0.784, Vector2(-172, -346)],
	"jab5": ["jab", Rect2(559, 538, 365, 464), Vector2(216, 459), 0.784, Vector2(-185, -304)],
	"jab6": ["jab", Rect2(1138, 535, 288, 468), Vector2(138, 463), 0.784, Vector2(-96, -301)],
	"keys1": ["keys", Rect2(152, 19, 255, 480), Vector2(140, 475), 0.788, Vector2(-103, -263)],
	"keys2": ["keys", Rect2(634, 24, 272, 474), Vector2(157, 469), 0.788, Vector2(-121, -288)],
	"keys3": ["keys", Rect2(1117, 30, 291, 469), Vector2(173, 464), 0.788, Vector2(-126, -258)],
	"keys4": ["keys", Rect2(137, 537, 284, 474), Vector2(165, 469), 0.788, Vector2(-119, -320)],
	"keys5": ["keys", Rect2(627, 543, 287, 468), Vector2(164, 463), 0.788, Vector2(-119, -317)],
	"keys6": ["keys", Rect2(1122, 554, 306, 457), Vector2(179, 452), 0.788, Vector2(-131, -253)],
	"shift1": ["shift", Rect2(176, 12, 230, 492), Vector2(94, 487), 0.767, Vector2(97, -323)],
	"shift2": ["shift", Rect2(688, 12, 229, 492), Vector2(94, 487), 0.767, Vector2(95, -323)],
	"shift3": ["shift", Rect2(1179, 12, 215, 492), Vector2(112, 487), 0.767, Vector2(-42, -250)],
	"shift4": ["shift", Rect2(174, 526, 197, 488), Vector2(95, 483), 0.767, Vector2(15, -307)],
	"shift5": ["shift", Rect2(684, 540, 198, 474), Vector2(94, 469), 0.767, Vector2(6, -290)],
	"shift6": ["shift", Rect2(1185, 541, 205, 473), Vector2(104, 468), 0.767, Vector2(-84, -200)],
	"slam1": ["slam", Rect2(128, 78, 290, 461), Vector2(137, 456), 0.793, Vector2(-2, -311)],
	"slam2": ["slam", Rect2(621, 75, 297, 464), Vector2(142, 459), 0.793, Vector2(-86, -405)],
	"slam3": ["slam", Rect2(1139, 2, 303, 538), Vector2(145, 533), 0.793, Vector2(-96, -482)],
	"slam4": ["slam", Rect2(94, 576, 348, 444), Vector2(188, 439), 0.793, Vector2(-146, -313)],
	"slam5": ["slam", Rect2(539, 632, 453, 388), Vector2(264, 383), 0.793, Vector2(-223, -179)],
	"slam6": ["slam", Rect2(1129, 583, 335, 437), Vector2(159, 432), 0.793, Vector2(-81, -236)],
	"throw1": ["throw", Rect2(176, 21, 224, 471), Vector2(106, 466), 0.8, Vector2(20, -298)],
	"throw2": ["throw", Rect2(674, 23, 222, 469), Vector2(105, 464), 0.8, Vector2(28, -285)],
	"throw3": ["throw", Rect2(1171, 24, 222, 468), Vector2(104, 463), 0.8, Vector2(-58, -370)],
	"throw4": ["throw", Rect2(163, 534, 253, 470), Vector2(133, 465), 0.8, Vector2(-78, -394)],
	"throw5": ["throw", Rect2(560, 534, 352, 470), Vector2(232, 465), 0.8, Vector2(-205, -380)],
	"throw6": ["throw", Rect2(1064, 535, 343, 469), Vector2(223, 464), 0.8, Vector2(-199, -328)],
	"ward1": ["ward", Rect2(176, 19, 219, 482), Vector2(103, 477), 0.786, Vector2(-64, -194)],
	"ward2": ["ward", Rect2(649, 28, 245, 473), Vector2(117, 468), 0.786, Vector2(-25, -230)],
	"ward3": ["ward", Rect2(1152, 37, 248, 464), Vector2(119, 459), 0.786, Vector2(-21, -306)],
	"ward4": ["ward", Rect2(147, 539, 267, 473), Vector2(128, 468), 0.786, Vector2(11, -301)],
	"ward5": ["ward", Rect2(621, 542, 290, 470), Vector2(140, 465), 0.786, Vector2(-30, -359)],
	"ward6": ["ward", Rect2(1087, 540, 337, 472), Vector2(181, 467), 0.786, Vector2(-144, -347)],
}
const FLOOR := {"fall_01":662,"fall_02":661,"fall_03":660,"fall_04":660,"fall_05":663,"fall_06":663,"fall_07":662,"fall_08":668,"fall_09":666,"fall_10":668,"rise_01":671,"rise_02":670,"rise_03":671,"rise_04":671,"rise_05":662,"rise_06":660,"rise_07":660,"rise_08":660,"rise_09":662,"rise_10":677}
# The head landmark lets the next cel take over part of the previous lean.
# The pivot stays between the shoes. The drawing is never stretched or blended.
const HEAD := {
	"downbeat1": Vector2(0, -410),
	"downbeat2": Vector2(-13, -403),
	"downbeat3": Vector2(-15, -415),
	"downbeat4": Vector2(-20, -402),
	"downbeat5": Vector2(-23, -398),
	"downbeat6": Vector2(-36, -378),
	"turn1": Vector2(6, -426),
	"turn2": Vector2(-35, -425),
	"turn3": Vector2(-29, -434),
	"turn4": Vector2(-29, -425),
	"turn5": Vector2(-31, -419),
	"turn6": Vector2(-52, -391),
	"weight1": Vector2(-89, -338),
	"weight2": Vector2(-94, -310),
	"weight3": Vector2(-106, -281),
	"weight4": Vector2(-104, -292),
	"weight5": Vector2(-99, -329),
	"weight6": Vector2(-105, -359),
	"fall_01": Vector2(-63, -528),
	"fall_02": Vector2(-73, -520),
	"fall_03": Vector2(-80, -490),
	"fall_04": Vector2(-74, -467),
	"fall_05": Vector2(-82, -450),
	"fall_06": Vector2(-27, -409),
	"fall_07": Vector2(-45, -380),
	"fall_08": Vector2(-61, -390),
	"fall_09": Vector2(-52, -365),
	"fall_10": Vector2(-52, -380),
	"rise_01": Vector2(-31, -370),
	"rise_02": Vector2(-66, -357),
	"rise_03": Vector2(-19, -363),
	"rise_04": Vector2(-67, -394),
	"rise_05": Vector2(-71, -397),
	"rise_06": Vector2(-41, -407),
	"rise_07": Vector2(-66, -437),
	"rise_08": Vector2(-58, -467),
	"rise_09": Vector2(-54, -505),
	"rise_10": Vector2(1, -540),
	"aim1": Vector2(7, -428),
	"aim2": Vector2(-11, -428),
	"aim3": Vector2(-13, -428),
	"aim4": Vector2(-28, -430),
	"aim5": Vector2(-29, -426),
	"aim6": Vector2(-30, -411),
	"arc1": Vector2(4, -418),
	"arc2": Vector2(-5, -419),
	"arc3": Vector2(-18, -417),
	"arc4": Vector2(-45, -410),
	"arc5": Vector2(-68, -390),
	"arc6": Vector2(-62, -386),
	"conduct1": Vector2(-3, -419),
	"conduct2": Vector2(-13, -419),
	"conduct3": Vector2(-17, -422),
	"conduct4": Vector2(0, -419),
	"conduct5": Vector2(-12, -417),
	"conduct6": Vector2(-18, -415),
	"cross1": Vector2(11, -434),
	"cross2": Vector2(5, -431),
	"cross3": Vector2(-8, -427),
	"cross4": Vector2(10, -432),
	"cross5": Vector2(4, -433),
	"cross6": Vector2(-14, -429),
	"jab1": Vector2(-1, -413),
	"jab2": Vector2(-4, -405),
	"jab3": Vector2(-5, -418),
	"jab4": Vector2(-6, -418),
	"jab5": Vector2(-26, -410),
	"jab6": Vector2(-11, -415),
	"keys1": Vector2(-4, -427),
	"keys2": Vector2(-33, -419),
	"keys3": Vector2(-32, -414),
	"keys4": Vector2(-27, -419),
	"keys5": Vector2(-36, -414),
	"keys6": Vector2(-50, -401),
	"return1": Vector2(-101, -235),
	"return2": Vector2(-81, -295),
	"return3": Vector2(-70, -335),
	"return4": Vector2(-42, -406),
	"return5": Vector2(-20, -424),
	"return6": Vector2(-19, -444),
	"shift1": Vector2(-5, -442),
	"shift2": Vector2(-6, -442),
	"shift3": Vector2(-6, -442),
	"shift4": Vector2(-32, -436),
	"shift5": Vector2(-39, -422),
	"shift6": Vector2(-52, -420),
	"slam1": Vector2(13, -401),
	"slam2": Vector2(12, -415),
	"slam3": Vector2(1, -426),
	"slam4": Vector2(-9, -393),
	"slam5": Vector2(-94, -335),
	"slam6": Vector2(-32, -386),
	"throw1": Vector2(14, -420),
	"throw2": Vector2(7, -419),
	"throw3": Vector2(0, -422),
	"throw4": Vector2(-4, -424),
	"throw5": Vector2(-5, -424),
	"throw6": Vector2(-3, -424),
	"ward1": Vector2(-6, -434),
	"ward2": Vector2(-7, -423),
	"ward3": Vector2(-9, -414),
	"ward4": Vector2(-6, -422),
	"ward5": Vector2(-3, -419),
	"ward6": Vector2(-3, -420),
}
static var _frames: Dictionary[String, Texture2D] = {}


static func show_pose(body: Sprite2D, name: String) -> void:
	body.centered = false
	body.flip_h = false
	if name == "pivot" or name.begins_with("run_"):
		if not _frames.has(name):
			_frames[name] = load(ROOT + "ppy_" + name + ".png")
		body.texture = _frames[name]
		body.offset = Vector2(-380, -660)
		body.scale = Vector2.ONE * .625
		return
	if FLOOR.has(name):
		if not _frames.has(name):
			_frames[name] = load(ROOT + "ppy_" + name + ".png")
		body.texture = _frames[name]
		body.offset = Vector2(-405, -int(FLOOR[name]))
		body.scale = Vector2.ONE * 0.625
		return
	var cel: Array = CEL[name]
	if not _frames.has(name):
		var frame := AtlasTexture.new()
		frame.atlas = load(ROOT + "performance/" + str(cel[0]) + ".png")
		frame.region = cel[1]
		frame.filter_clip = true
		frame.resource_name = name
		_frames[name] = frame
	body.texture = _frames[name]
	body.offset = -Vector2(cel[2])
	body.scale = Vector2.ONE * float(cel[3])


static func hand(name: String) -> Vector2:
	return CEL[name][4] if CEL.has(name) else Vector2(-80, -190)
