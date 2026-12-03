shader_type canvas_item;
render_mode unshaded;

// The draw color carries the local time, reveal direction, grain seed and opacity.
varying vec4 beat;
void vertex() {
	beat = COLOR;
}

float grain(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float noise_at(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f*f*(3.0-2.0*f);
	return mix(mix(grain(i), grain(i+vec2(1.,0.)), f.x),
		mix(grain(i+vec2(0.,1.)), grain(i+vec2(1.)), f.x), f.y);
}

void fragment() {
	vec4 ink = texture(TEXTURE, UV);
	int kind = int(round(beat.g * 8.0));
	float t = beat.r;
	vec2 uv = fract(UV * 4.0);
	if (kind > 0 && ink.a > 0.002) {
		vec2 d = uv - 0.5;
		float edge = 1.0 - uv.x;
		if (kind == 2) edge = 1.83 * length(d);
		if (kind == 3) edge = uv.y;
		if (kind == 4) edge = 1.0 - 1.73 * length(d);
		if (kind == 5) edge = uv.x;
		if (kind == 6) edge = 0.46 * (1.0-uv.x) + 0.54 * uv.y;
		float rough = noise_at(uv * 23.0 + beat.b * 37.0);
		float flakes = noise_at(uv * 47.0 + vec2(6.0*t, -4.0*t));
		edge += (rough-0.5)*0.21;
		float lead = mix(0.06, 1.35, smoothstep(0., 0.32, t));
		float tail = mix(-0.34, 1.21, smoothstep(0.19, 1., t));
		ink.a *= (1.0 - smoothstep(lead-0.22, lead+0.10, edge))
			* smoothstep(tail-0.20, tail+0.12, edge + (flakes-0.45)*0.28);
		float hot = (1.0-smoothstep(0.02,0.22,abs(lead-edge-0.12))) * 0.69;
		hot += (1.0-smoothstep(0.,0.13,abs(edge-tail))) * flakes * 0.48;
		ink.rgb = mix(ink.rgb, vec3(1.0,0.98,0.91), min(hot,0.85));
	}
	COLOR = vec4(ink.rgb, ink.a * beat.a);
}
