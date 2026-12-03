shader_type canvas_item;
render_mode unshaded;

uniform float clock = 0.0;
uniform float hit_age = 4.0;
uniform float outro = -1.0;
uniform float phase = 0.0;
uniform bool has_contact = false;

void fragment() {
	vec2 p = (UV - vec2(0.5)) * 2.0;
	p.x += p.y * 0.15;
	float radius = length(p);
	float angle = atan(p.y, p.x + 0.0001);
	float time = clock * 1.16 + phase;
	float pulse = smoothstep(0.0, 0.023, hit_age) * (1.0 - smoothstep(0.036, 0.23, hit_age));
	float open = smoothstep(0.0, 0.22, clock);
	float tail = max(outro, 0.0);
	if (outro >= 0.0) {
		open *= 1.0 - smoothstep(0.01, 0.36, tail);
	}

	// Spiral two traversing sheets of liquid. Their fine ripples move against the rotation.
	float flow = angle + time + radius * 2.8;
	float shear = sin(flow * 5.0) * 0.027 + sin(angle * 11.0 - time * 1.8 + radius * 19.0) * 0.024;
	shear += sin(angle * 19.0 + radius * 28.0 + time * 2.1) * 0.009;
	float rim = 0.60 - 0.14 * pulse + shear + sin(time * 1.2) * 0.025;
	float storm = smoothstep(-0.64, 0.65, sin(flow * 3.0 + sin(angle * 4.0 - time) * 0.81));
	float skirt = smoothstep(0.17, 0.52, radius) * (1.0 - smoothstep(0.57, 1.0, radius));
	float dark_fold = exp(-abs(radius - rim + 0.10) * 10.0);
	float membrane = exp(-abs(radius - rim) * (22.0 - pulse * 5.0));
	float edge = exp(-abs(radius - rim - 0.034 + 0.012 * sin(flow * 7.0)) * 50.0);
	float curls = exp(-abs(radius - rim - 0.14 - sin(flow * 4.0) * 0.042) * 39.0) * storm;
	float alpha = 0.0;
	vec3 ink = vec3(0.060, 0.035, 0.118);
	vec3 opal = mix(vec3(0.42, 0.43, 0.91), vec3(0.79, 0.23, 0.66),
		0.5 + 0.5 * sin(flow * 2.0 + 0.48 * cos(flow * 5.0)));
	opal = mix(opal, vec3(0.28, 0.81, 0.92), pow(0.5 + 0.5 * sin(flow * 4.0 - time * 0.8), 5.0));
	vec3 color = mix(ink, opal, clamp((membrane * 0.48 + edge * 0.31 + curls * 0.44) * (0.62 + 0.50 * storm), 0.0, 1.0));
	alpha = open * clamp(skirt * dark_fold * (0.69 + 0.13 * storm) + membrane * 0.23 + curls * 0.20, 0.0, 0.87);
	if (outro >= 0.0 && has_contact) {
		float release = 1.0 - exp(-tail * 9.5);
		float wave = exp(-abs(radius - (0.47 + 0.48 * release + shear * release)) * (20.0 + 19.0 * release));
		float pieces = smoothstep(-0.14, 0.83, sin(angle * 7.0 + tail * 7.0 + phase));
		float burst = wave * mix(1.0, pieces, release * 0.76)
			* smoothstep(0.0, 0.022, tail) * (1.0 - smoothstep(0.17, 0.59, tail));
		color = mix(color, mix(opal, vec3(0.94, 0.76, 1.0), 0.42), burst * 0.89);
		alpha = max(alpha, burst * 0.87);
	}
	COLOR = vec4(color, alpha * (1.0 - smoothstep(0.86, 1.0, length(UV - vec2(0.5)) * 2.0)));
}
