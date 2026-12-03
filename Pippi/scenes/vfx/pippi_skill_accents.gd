extends RefCounted

const Layer := preload("res://Pippi/scenes/vfx/pippi_deck_particles.gd")
const Path := Layer.Path
const Poses := preload("res://Pippi/scenes/creature_visuals/pippi_skill_poses.gd")
const Style := Poses.Style
const Cue := Poses.Cue


static func opening(front: Layer, back: Layer, style: int, floor: Vector2) -> void:
	var hand := floor + Vector2(75, -137)
	match style:
		Style.CAMP_OVERTIME:
			var hearth := floor + Vector2(98, -29)
			back.play(&"CampOvertime", Path.HEARTH, hearth, hearth, Vector2(141, 113), 1.42, 0.0, 0.12)
		Style.DOUBLE_TIME:
			for i in range(2):
				var start := floor + Vector2(-126 + 31 * i, -48 - i * 35)
				back.play(&"DoubleTimeMod", Path.CUT, start, start + Vector2(199, -12),
					Vector2(198, 68), 0.46 - 0.11 * i, 0.0, 0.13 * i)
		Style.DISCO:
			back.play(&"DiscoPrince", Path.TURN, floor + Vector2(81, -107), floor + Vector2(81, -223),
				Vector2(106, 101), 0.82)
		Style.TSUKINAMI:
			back.play(&"Tsukinami", Path.RISE, floor - Vector2(0, 35), floor + Vector2(-39, -158),
				Vector2(252, 242), 0.88, -0.14)
		Style.UNFORGIVING:
			for side in [-1.0, 1.0]:
				var shelter := floor + Vector2(side * 83, -131)
				back.play(&"TheUnforgiving", Path.RISE, floor + Vector2(side * 53, -60), shelter, Vector2(126, 205),
					0.77, side * 0.17).mirror = side > 0.0
		Style.COMMUNITY:
			front.play(&"CommunityRhythmGame", Path.RISE, hand + Vector2(35, 46), hand + Vector2(35, 0),
				Vector2(134, 104), 0.65)
		Style.SAVE_ME:
			back.play(&"SaveMe", Path.RISE, floor, floor + Vector2(-20, -86), Vector2(261, 144), 0.67)
		Style.SCORE_V2:
			front.play(&"ScoreV2Mod", Path.ORBIT, hand, hand, Vector2(111, 111), 0.65)


static func on_beat(front: Layer, back: Layer, style: int, cue: int, order: int,
		floor: Vector2, hand: Vector2, target: Vector2) -> void:
	var guard := floor + Vector2(78, -125)
	var side := 1.0 if order % 2 else -1.0
	match cue:
		Cue.GUARD:
			guard_beat(front, back, style, order, floor, hand)
		Cue.TEMPO:
			match style:
				Style.WARMUP:
					front.play(&"Warmup", Path.RISE, hand, hand + Vector2(38, -60), Vector2(78, 96), 0.43)
				Style.SPEED_CHANGE:
					front.play(&"SpeedChange", Path.SKIM, hand, hand + Vector2(58, -35), Vector2(119, 88), 0.35)
				Style.REPLAY:
					front.play(&"Replay", Path.ORBIT, hand + Vector2(25, 0), hand, Vector2(102, 88), 0.52).mirror = true
				Style.SONG_SELECT:
					front.play(&"SongSelect", Path.TURN, hand, hand + Vector2(38, -21), Vector2(95, 80), 0.55)
				Style.HAND_SPEED:
					front.play(&"HandSpeed", Path.CUT, guard - Vector2(42, 0), guard, Vector2(107, 59), 0.28)
		Cue.SELECT:
			match style:
				Style.EZ_POWER:
					front.play(&"EzPower", Path.GATHER, hand + Vector2(38, 6), hand, Vector2(92, 93), 0.38)
				Style.SKIP_INTRO:
					front.play(&"SkipIntro", Path.CUT, hand, hand + Vector2(113, 0), Vector2(149, 71), 0.34)
		Cue.EXHAUST:
			var away := guard + Vector2(33 + order * 9, 20)
			match style:
				Style.MISS:
					front.play(&"Miss", Path.FALL, away, away + Vector2(34, 99), Vector2(104, 111), 0.50).scatter(&"VioletFragment", 7)
				Style.DELETE_BEATMAP:
					front.play(&"DeleteBeatmap", Path.RISE, away, away - Vector2(9, 65), Vector2(71, 100), 0.50).scatter(&"WarmFragment", 5)
				Style.BOX_SELECT:
					front.play(&"BoxSelect", Path.GATHER, away, guard, Vector2(112, 83), 0.35)
		Cue.QUEUE:
			if style == Style.FURIOSO:
				front.play(&"FuriosoMelodia", Path.SKIM, hand, hand + Vector2(125, side * 22),
					Vector2(162, 103), 0.47, side * 0.24)
		Cue.EFFECT:
			match style:
				Style.BOOKMARK:
					front.play(&"Bookmark", Path.FALL, target - Vector2(0, 64), target + Vector2(9, 15), Vector2(60, 82), 0.49)
				Style.CYCLE_HIT:
					front.play(&"CycleHit", Path.ORBIT, target, target, Vector2(134, 115), 0.48)
				Style.LOW_AR:
					front.play(&"LowAr", Path.ORBIT, target, target, Vector2(130, 113), 0.54).opacity = 0.72
		Cue.HEAL:
			if style == Style.HIT_300:
				front.play(&"HitThreeHundred", Path.IMPACT, guard, guard - Vector2(0, 19),
					Vector2(118, 107), 0.43).scatter(&"WarmFragment", 4)
			elif style == Style.DISCO:
				for i in range(3):
					var light := floor + Vector2((i - 1) * 69, -67)
					back.play(&"PowerGlint", Path.RISE, light, light - Vector2(0, 124),
						Vector2(69, 81), 0.49, i * 0.35, i * 0.06)
		Cue.RESCUE:
			if style == Style.NO_FAIL:
				front.play(&"ColdHeal", Path.RISE, floor - Vector2(0, 33), guard, Vector2(121, 136), 0.51)


static func guard_beat(front: Layer, back: Layer, style: int, order: int, floor: Vector2, hand: Vector2) -> void:
	var guard := floor + Vector2(78, -125)
	match style:
		Style.DEFEND:
			front.play(&"DefendPippi", Path.RISE, hand + Vector2(19, 36), hand + Vector2(21, -14),
				Vector2(65, 134), 0.42).mirror = true
		Style.STACK:
			var tier := floor + Vector2(54, -12 - minf(6.0, order - 1.0) * 14.0)
			front.play(&"Stack", Path.IMPACT, tier - Vector2(0, 17), tier, Vector2(103, 31), 0.34)
		Style.MY_LOVE:
			var angle := (order - 1) * 0.78
			var rose := guard + Vector2(cos(angle) * 23, -19 + sin(angle) * 24)
			front.play(&"MyLove", Path.ORBIT, rose, rose, Vector2(124, 118), 0.29, angle).opacity = 0.69
			front.play(&"Blossom", Path.FALL, rose, rose + Vector2(25 * cos(angle), 82), Vector2(22, 29), 0.39, angle)
		Style.SIDETRACKED:
			var side := -1.0 if order == 1 else 1.0
			var point := floor + Vector2(side * 102, -123)
			front.play(&"SidetrackedDay", Path.SKIM, point - Vector2(side * 40, 0), point,
				Vector2(145, 130), 0.46, side * 0.4).mirror = side < 0.0
		Style.FLOW:
			front.play(&"Flow", Path.SKIM, floor - Vector2(12, 41), guard - Vector2(0, 23),
				Vector2(168, 157), 0.54, -0.4)
		Style.PEN_DEFENSE:
			front.play(&"PenDefense", Path.CUT, guard + Vector2(-19, 26), guard + Vector2(24, -23),
				Vector2(134, 158), 0.46).scatter(&"ColdFragment", 4)
		Style.BONUS_PP:
			front.play(&"GoldDust", Path.IMPACT, guard, guard + Vector2(12, 0), Vector2(99, 95), 0.42).opacity = 0.64
		Style.SALVAGE:
			front.play(&"SalvageCombo", Path.GATHER, guard, floor + Vector2(44, -37), Vector2(118, 96), 0.51)
			back.play(&"IceFan", Path.IMPACT, floor, floor - Vector2(0, 46), Vector2(152, 101), 0.47)
		Style.DOUBLETAP:
			front.play(&"Doubletap", Path.CUT, guard - Vector2(44, 0), guard + Vector2(42, -10), Vector2(128, 80), 0.32)
		Style.SAVE_ME:
			back.play(&"ColdHeal", Path.RISE, floor, guard, Vector2(118, 143), 0.42)
		Style.BREAK_SECTION:
			# Let the steam rise beside the cup while the block settles.
			var tea := hand + Vector2(12, -20)
			back.play(&"Steam", Path.RISE, tea, tea + Vector2(40, -63), Vector2(59, 86), 0.65, 0.25).opacity = 0.67
			front.play(&"PowerGlint", Path.IMPACT, tea, tea, Vector2(56, 39), 0.27).opacity = 0.77
		Style.DELETE_BEATMAP:
			front.play(&"DeleteBeatmap", Path.TURN, hand + Vector2(18, 9), guard, Vector2(85, 78), 0.38, -0.29)
		Style.BOX_SELECT:
			front.play(&"BoxSelect", Path.GATHER, guard, guard, Vector2(137, 118), 0.37)
