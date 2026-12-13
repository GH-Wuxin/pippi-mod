extends RefCounted

# A beat holds a whole cel for a measured time. The optional last two values
# shift the weight in pixels and degrees about the soles, never across a limb.
const FALL := [0.065, 0.062, 0.052, 0.048, 0.051, 0.053, 0.066, 0.078, 0.075, 0.11]
const RISE := [0.072, 0.087, 0.075, 0.066, 0.061, 0.062, 0.057, 0.064, 0.075, 0.105]
const ATTACKS := ["strike", "drive", "stream", "replay", "drop", "accelerate", "cash_out", "orbit", "collapse"]


static func rest(phase: int, tired: bool) -> String:
	if tired:
		return "shift5"
	return ["shift1", "throw1", "conduct1", "ward3"][phase]


static func prepare(move: String, phase: int) -> Array:
	match move:
		"strike":
			return [["ward2", .066], ["jab1", .077, 2], ["jab2", .129, 8, 3], ["jab3", .050, -2, -1]]
		"drive":
			return [["ward2", .060], ["ward3", .063], ["jab2", .112, 9, 4], ["jab3", .045, -3, -1], ["jab4", .038, -10, -3]]
		"stream":
			if phase == 1:
				return [["throw2", .066], ["aim1", .091], ["aim2", .078], ["aim4", .042]]
			if phase == 3:
				return [["ward4", .060], ["cross1", .121], ["cross4", .055], ["cross2", .078, 1, 1]]
			return [["ward2", .056], ["throw1", .050], ["keys1", .092], ["keys2", .078], ["keys4", .051]]
		"drop":
			return [["aim1", .066], ["downbeat1", .079], ["downbeat2", .076], ["downbeat3", .191, 5, 2],
				["downbeat4", .055, 2, .5], ["downbeat5", .042, -4, -1]]
		"collapse":
			return [["ward4", .063], ["ward5", .12, 2], ["slam1", .076], ["arc1", .068],
				["arc2", .072], ["slam2", .065], ["slam3", .213, 6, 2.2], ["arc3", .055, 2, 1],
				["arc4", .042, -3, -1], ["slam4", .034, -7, -2], ["arc5", .029, -10, -2]]
		"accelerate":
			return [["conduct1", .047], ["conduct2", .058, -2], ["conduct3", .065, -1],
				["conduct4", .070, 2, 1], ["conduct5", .036]]
		"cash_out":
			return [["conduct1", .05], ["conduct2", .07], ["conduct5", .08], ["throw3", .07, 2], ["throw4", .054, 1]]
		"orbit":
			return [["turn1", .078], ["turn2", .081, 3, 1], ["turn3", .102, 7, 1],
				["turn4", .060, 1, -1]]
		"replay":
			return [["throw1", .087], ["throw2", .095], ["throw3", .118], ["throw4", .131, 3, 2]]
		"empty":
			return [["throw2", .09], ["shift3", .15], ["shift1", .14]]
		"buff":
			return [["throw1", .068], ["throw2", .075], ["throw3", .091], ["throw4", .076], ["throw5", .052, -3, -1]]
		"block", "shell":
			return [["ward2", .060], ["ward3", .070], ["ward4", .080], ["ward5", .175 if move == "shell" else .092, 2, 1.2]]
		"timing":
			return [["throw2", .060], ["throw3", .095], ["throw4", .11], ["throw5", .065, -3, -1]]
		"drain_energy":
			return [["conduct1", .065], ["conduct2", .081], ["conduct5", .060], ["throw3", .055]]
		"cards", "unban":
			return [["throw1", .085], ["throw2", .090], ["throw3", .14 if move == "unban" else .072],
				["throw4", .068, 2, 1], ["throw5", .040, -3, -2]]
		"clear", "transfer":
			return [["ward2", .055], ["arc1", .078], ["slam2", .071], ["arc2", .092], ["arc3", .076, -2, -1]]
		"spin":
			return [["conduct1", .069], ["conduct2", .068], ["conduct3", .069], ["conduct4", .074],
				["conduct5", .058], ["conduct6", .056], ["conduct1", .057], ["conduct2", .064], ["conduct3", .077]]
		"spin_bonus":
			return [["shift3", .13, 4, 2], ["shift4", .089, 6, 3], ["shift5", .12], ["shift6", .16, 0, -1]]
		"boost":
			return [["ward4", .058], ["ward5", .085], ["slam1", .075], ["slam2", .070, 1, 1], ["arc2", .074]]
		"fall":
			var down := [["shift4", .065, 4, 2], ["shift5", .066, 2]]
			for i in range(10):
				down.append(["fall_%02d" % (i + 1), FALL[i], mini(i * 2, 8)])
			return down
		"escape":
			var exit_steps := [["fall_10", .34, 8]]
			for i in range(10):
				exit_steps.append(["rise_%02d" % (i + 1), RISE[i], mini((9 - i) * 2, 8)])
			exit_steps.append(["pivot", .18])
			for i in range(12):
				exit_steps.append(["run_%d" % (i % 4 + 1), .093 if i % 4 == 0 else .077])
			return exit_steps
		"rise":
			var up := []
			for i in range(10):
				up.append(["rise_%02d" % (i + 1), RISE[i], mini((9 - i) * 2, 8)])
			return up
	return []


static func hit(move: String, phase: int, index: int, last: bool) -> Array:
	match move:
		"strike":
			return [["jab4", .056, -5, -2], ["jab5", .066, -6, -1.6], ["jab6", .064, -2], ["jab1", .072]]
		"drive":
			return [["jab5", .11, -10, -3], ["jab6", .065, -3], ["jab2", .064], ["jab1", .055]]
		"stream":
			if phase == 1:
				if last:
					return [["aim6", .090, -3, -1], ["aim5", .046], ["aim4", .048], ["aim2", .050], ["aim1", .048]]
				if index % 2 == 0:
					return [["aim3", .068, -2, -.5], ["aim4", .067], ["aim5", .052]]
				return [["aim6", .070, -3, -1], ["aim5", .060], ["aim4", .055]]
			if phase == 3:
				if last:
					return [["cross6", .103, -4, -1.7], ["cross5", .057], ["cross4", .062], ["cross1", .081]]
				if index % 2 == 0:
					return [["cross3", .074, -3, -1.2], ["cross4", .064], ["cross1", .048]]
				return [["cross5", .071, -3, -1], ["cross4", .050], ["cross2", .062, 1, 1]]
			if last:
				return [["keys6", .098, -4, -1], ["keys3", .043], ["keys2", .062]]
			return [["keys3" if index % 2 == 0 else "keys5", .075, -1, -0.5 if index % 2 == 0 else 0.3],
				["keys4", .056], ["keys2", .057]]
		"replay":
			return [["throw5", .067, -4, -1], ["throw6", .061, -2], ["conduct1" if last else "throw3", .065]]
		"accelerate":
			return [["conduct6", .090, -4, -2], ["conduct1", .094]]
		"cash_out":
			return [["throw5", .098, -4, -2], ["throw6", .093]]
		"drop":
			return [["downbeat6", .102, -5, -2], ["aim6", .054], ["aim5", .053], ["aim4", .052], ["aim2", .051], ["aim1", .051]]
		"orbit":
			return [["turn5", .089, -5, -2], ["turn6", .081, -4, -1], ["turn1", .075], ["conduct6", .067]]
		"collapse":
			return [["slam5", .050, -6, -1.5], ["weight1", .046, -5], ["weight2", .044, -5],
				["weight3", .067, -5], ["weight4", .046, -4], ["weight5", .056, -4],
				["weight6", .058, -3], ["return3", .051, -3], ["arc6", .053, -2],
				["return4", .063], ["return5", .066]]
	return []


static func settle(move: String, phase: int) -> Array:
	match move:
		"strike", "drive":
			return [["jab1", .043], ["ward3", .057], ["ward2", .065], ["ward1", .064]]
		"stream":
			if phase == 1:
				return [["aim1", .050], ["throw2", .054]]
			if phase == 3:
				return [["ward5", .060], ["ward4", .068]]
			return [["keys1", .056], ["throw1", .062], ["ward2", .056]]
		"drop":
			return [["throw2", .054]]
		"orbit":
			return [["conduct1", .064]]
		"collapse":
			return [["ward2", .058], ["ward3", .06]]
		"replay", "cash_out":
			return [["conduct1", .061], ["throw1", .068]]
		"cards", "unban", "timing", "buff":
			return [["throw5", .049], ["throw6", .071], ["conduct1", .066], ["throw1", .061]]
		"drain_energy":
			return [["throw3", .071], ["throw2", .054], ["throw1", .07]]
		"shell", "block":
			return [["ward6", .110], ["ward4", .060], ["ward3", .070], ["ward2", .060]]
		"clear", "transfer":
			return [["arc4", .046], ["slam4", .052], ["arc1", .077], ["ward3", .060], ["ward2", .058]]
		"spin":
			return [["conduct4", .063], ["conduct5", .067], ["conduct6", .074], ["conduct1", .085]]
		"spin_bonus":
			return [["shift5", .078], ["shift3", .078], ["shift1", .089]]
		"boost":
			return [["slam2", .069], ["slam1", .070], ["ward3", .082]]
		"rise":
			return [["return6", .067], ["ward1", .063], ["ward2", .067]]
	return []
