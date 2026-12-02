extends RefCounted

const DURATION := 0.11
const HURT_DURATION := 0.18
const HURT_RECOVERY_FRAME := 44.0

var _outgoing: Array[Array] = []
var _duration := DURATION
var _elapsed := 0.0
var _lean := 0.0


func start(pose: Array[Array], lean: float) -> void:
	_outgoing = pose.duplicate(true)
	_elapsed = 0.0
	_duration = DURATION
	_lean = lean
	for sample in _outgoing:
		if sample[0] == &"hurt" and float(sample[2]) >= 0.5:
			_duration = HURT_DURATION
			break


func clear() -> void:
	_outgoing.clear()


func advance(delta: float) -> void:
	if _outgoing.is_empty():
		return
	_elapsed += delta
	if _elapsed >= _duration:
		clear()


func lean_to(lean: float) -> float:
	if _outgoing.is_empty():
		return lean
	return lerpf(_lean, lean, smoothstep(0.0, 1.0, _elapsed / _duration))


func blend(clip: StringName, frame: float, carry: bool, bridge: Array) -> Array[Array]:
	if _outgoing.is_empty():
		return []
	var t := _elapsed / _duration
	var weight := smoothstep(0.14, 0.96, t)
	var samples: Array[Array] = []
	append_outgoing(samples, _outgoing, 1.0 - weight, t)
	var neighbor := 0.0 if bridge.is_empty() else float(bridge[2])
	if weight > 0.002:
		samples.append([clip, frame, weight * (1.0 - neighbor), carry, false])
	if weight * neighbor > 0.002:
		samples.append([bridge[0], bridge[1], weight * neighbor, carry, false])
	return samples


static func append_outgoing(samples: Array[Array], pose: Array[Array], weight: float, progress: float) -> void:
	for sample in pose:
		var influence := float(sample[2]) * weight
		if influence < 0.002:
			continue
		var frame := float(sample[1])
		var captured := bool(sample[4])
		if sample[0] == &"hurt" and frame > 0.0 and frame < HURT_RECOVERY_FRAME and progress > 0.0:
			# She can come out of the recoil while the next card starts its windup.
			var recovery := 0.0 if frame < 5.0 else HURT_RECOVERY_FRAME
			frame = lerpf(frame, recovery, smoothstep(0.0, 0.54, progress))
			captured = false
		samples.append([sample[0], frame, influence, sample[3], captured])
