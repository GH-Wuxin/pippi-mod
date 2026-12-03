shader_type canvas_item;
render_mode unshaded;

uniform float phase : hint_range(0.0, 1.0) = 0.0;
uniform float seed = 0.0;

float sharpen(float span, float width, float feather) {
	return 1.0 - smoothstep(width, width + feather, abs(span));
}

// x follows the resolved blow. The two edges separate as the replay goes through the target.
vec3 wake(vec2 p, float time, float side) {
	float progress = clamp((time - (side < 0.0 ? 0.052 : 0.0)) / 0.79, 0.0, 1.0);
	float tip = mix(-52.0, 175.0, 1.0 - pow(1.0 - progress, 2.75));
	float behind = tip - p.x;
	float tail = mix(108.0, 185.0, progress);
	float travel = smoothstep(-4.0, 24.0, behind) * (1.0 - smoothstep(tail - 33.0, tail, behind));
	float stretch = clamp(p.x / 151.0, -1.5, 1.4);
	float spread = 0.48 + 0.52 * smoothstep(0.04, 0.38, time);
	float bend = side * (23.0 + 38.0 * stretch + 19.0 * stretch * stretch) * spread;
	bend += 5.0 * sin(stretch * 3.4 - time * 5.8 + seed);
	float crosswind = p.y - bend;
	float taper = smoothstep(0.0, 37.0, behind) * (1.0 - smoothstep(tail * 0.62, tail, behind));
	float flicker = 0.79 + 0.21 * sin(p.x * 0.096 + p.y * 0.087 - time * 23.0 + seed);
	float warmth = sharpen(crosswind + side * 4.0, 4.3 + taper * 5.5, 15.0);
	float lip = sharpen(crosswind, 1.6 + 3.7 * taper, 4.7);
	float filament = sharpen(crosswind - side * 3.2, 0.75 + taper * 1.15, 2.4);
	return vec3(warmth * 0.80, lip * flicker, filament) * travel;
}

float cinders(vec2 p, float time) {
	float light = 0.0;
	for (int i = 0; i < 8; i++) {
		float index = float(i);
		float age = max(0.0, time - 0.09 - index * 0.012);
		float speed = 95.0 + fract(sin(index * 17.51 + seed) * 230.51) * 145.0;
		float angle = -1.25 + index * 0.29 + 0.15 * sin(seed + index * 2.1);
		vec2 velocity = vec2(cos(angle), sin(angle)) * speed;
		vec2 start = vec2(-23.0 + index * 4.0, -17.0 + index * 5.4);
		vec2 head = start + velocity * age + vec2(0.0, 72.0 * age * age);
		vec2 vector = velocity * (0.04 + 0.025 * sin(index * 1.4)) * (1.16 - age);
		float along = clamp(dot(p - head, vector) / max(dot(vector, vector), 1.0), -1.0, 0.0);
		float width = mix(0.60, 1.7, along + 1.0);
		float splinter = sharpen(length(p - head - vector * along), width, 1.7);
		light = max(light, splinter * smoothstep(0.01, 0.06, age) * (1.0 - smoothstep(0.30, 0.69, age)));
	}
	return light;
}

void fragment() {
	vec2 p = UV * vec2(404.0, 226.0) - vec2(220.0, 113.0);
	float visibility = smoothstep(0.0, 0.055, phase) * (1.0 - smoothstep(0.38, 1.0, phase));
	vec3 higher = wake(p, phase, -1.0);
	vec3 lower = wake(p, phase, 1.0);
	vec3 edges = max(higher, lower * vec3(0.81, 0.84, 0.81));
	float splinters = cinders(p, phase);
	float border = smoothstep(0.0, 0.085, UV.x) * (1.0 - smoothstep(0.90, 1.0, UV.x))
		* smoothstep(0.0, 0.09, UV.y) * (1.0 - smoothstep(0.91, 1.0, UV.y));
	float alpha = max(max(edges.x * 0.62, edges.y * 0.96), splinters) * visibility * border;
	vec3 red = mix(vec3(0.44, 0.018, 0.075), vec3(1.0, 0.235, 0.22), clamp(edges.y * 1.48, 0.0, 1.0));
	vec3 glow = mix(red, vec3(1.0, 0.87, 0.59), clamp(max(edges.z * 0.96, splinters), 0.0, 1.0));
	COLOR = vec4(glow, alpha);
}
