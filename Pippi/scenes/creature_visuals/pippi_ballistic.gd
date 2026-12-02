extends RefCounted

# The renderer uses pixels. Pippi's standing height is around 255 local units.
const GRAVITY := 1750.0


static func launch_velocity(from: Vector2, to: Vector2, seconds: float, gravity: float) -> Vector2:
	return (to - from) / seconds - Vector2.DOWN * (gravity * seconds * 0.5)


static func point(from: Vector2, velocity: Vector2, gravity: float, seconds: float) -> Vector2:
	return from + velocity * seconds + Vector2.DOWN * (0.5 * gravity * seconds * seconds)


static func air_time(height: float) -> float:
	return sqrt(8.0 * height / GRAVITY)
