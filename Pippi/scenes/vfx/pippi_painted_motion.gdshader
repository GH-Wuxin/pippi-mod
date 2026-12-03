shader_type canvas_item;
render_mode unshaded;

// One material draws every live stroke. The vertex color carries age, motion,
// a stable grain offset, and opacity. All of the paint atlases use four columns.
varying vec4 stroke;

void vertex() {
	stroke = COLOR;
}

float grain(vec2 p) {
	vec3 v = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	v += dot(v, v.yzx + 33.33);
	return fract((v.x + v.y) * v.z);
}

float flecks(vec2 p) {
	vec2 cell = floor(p);
	vec2 q = fract(p);
	q = q * q * (3.0 - 2.0 * q);
	return mix(mix(grain(cell), grain(cell + vec2(1, 0)), q.x),
		mix(grain(cell + vec2(0, 1)), grain(cell + vec2(1, 1)), q.x), q.y);
}

void fragment() {
	float age = stroke.r;
	int motion = int(round(stroke.g * 8.0));
	vec2 sample_uv = UV;
	if (motion == 6) {
		vec2 cell = fract(UV * 4.0);
		float flame = smoothstep(0.01, 0.22, cell.y) * (1.0 - smoothstep(0.35, 0.69, cell.y));
		float wave = sin(29.0 * age + 11.0 * cell.y) + 0.42 * sin(46.0 * age - 14.0 * cell.x);
		sample_uv += flame * vec2(0.011 * wave, 0.009 * sin(age * 34.0 + cell.x * 16.0));
	}
	vec4 sample_ink = texture(TEXTURE, sample_uv);
	float light = 0.0;
	float alpha = sample_ink.a * stroke.a;
	if (motion > 0 && motion < 6 && alpha > 0.002) {
		vec2 point = fract(UV * 4.0);
		vec2 local = point - vec2(0.5);
		float radius = length(local) * 1.82;
		float noise = flecks(point * 19.0 + stroke.b * 41.0);
		float edge = (noise - 0.5) * 0.18;
		float distance = point.x + edge;
		if (motion == 2) {
			distance = radius + edge;
		} else if (motion == 3) {
			distance = 1.0 - point.y + edge;
		} else if (motion == 4) {
			distance = 1.0 - radius + edge;
		} else if (motion == 5) {
			distance = point.x * 0.61 + point.y * 0.39 + edge;
		}
		float front = mix(-0.15, 1.26, smoothstep(0.0, 0.38, age));
		float tail = mix(-0.23, 1.17, smoothstep(0.26, 1.0, age));
		float residue = flecks(point * 37.0 + vec2(age * 3.2, -age * 4.8));
		alpha *= (1.0 - smoothstep(front - 0.18, front + 0.13, distance))
			* smoothstep(tail - 0.18, tail + 0.10, distance + residue * 0.10);
		light = (1.0 - smoothstep(0.04, 0.23, abs(distance - front + 0.13))) * 0.53
			+ (1.0 - smoothstep(0.0, 0.07, abs(distance - tail))) * residue * 0.55;
	}
	COLOR = vec4(mix(sample_ink.rgb, vec3(1.0, 0.96, 0.89), min(0.75, light)), alpha);
}
