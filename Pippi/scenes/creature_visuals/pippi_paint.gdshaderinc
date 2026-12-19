uniform vec3 fringe_bias = vec3(0.0);
uniform vec4 cel_tone = vec4(0.0);

vec4 read_paint(vec4 base, vec4 average) {
	vec3 rgb = base.rgb;
	float value = dot(rgb, vec3(0.2126, 0.7152, 0.0722));
	float pink = smoothstep(0.14, 0.28, rgb.r - rgb.g) * smoothstep(0.02, 0.09, rgb.b - rgb.g);
	float navy = smoothstep(0.025, 0.105, rgb.b - rgb.r) * (1.0 - smoothstep(0.38, 0.60, value));
	float fabric = 1.0 - smoothstep(0.08, 0.21, rgb.r - rgb.b);
	float lift = mix(cel_tone.x, cel_tone.y, smoothstep(0.28, 0.76, value));
	vec3 correction = mix(vec3(lift * fabric) + vec3(0.0, 0.0, cel_tone.z * navy), fringe_bias, pink);
	rgb += correction * smoothstep(0.035, 0.16, value) / 255.0;
	// Limit contrast to the interior of opaque strokes, away from atlas edges.
	float edge = dot(base.rgb - average.rgb, vec3(0.2126, 0.7152, 0.0722));
	rgb += clamp(edge * cel_tone.w, -0.043, 0.043) * smoothstep(0.83, 0.99, min(base.a, average.a));
	return vec4(clamp(rgb, vec3(0.0), vec3(1.0)), base.a);
}
