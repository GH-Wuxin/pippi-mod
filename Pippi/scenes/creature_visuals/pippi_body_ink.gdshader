shader_type canvas_item;

uniform bool gesture_matte = false;
uniform float presence = 0.0;
uniform float pressure = 0.0;
uniform float contact = 0.0;
uniform float hidden = 0.0;
uniform float hidden_contact = 0.0;
uniform float clock = 0.0;
uniform float body_scale = 1.0;
uniform vec2 grip = vec2(18.0, -120.0);
uniform vec2 chest = vec2(0.0, -171.0);
uniform vec3 burning_heart = vec3(0.0);
uniform vec4 score_paint = vec4(0.0);
uniform vec3 score_reaction = vec3(0.0);
uniform vec2 galaxy = vec2(0.0);

varying vec4 paint_tint;
varying vec2 paint_at;

void vertex() {
	paint_tint = COLOR;
	paint_at = VERTEX * body_scale;
}

float coverage(float a, float feather) {
	return gesture_matte ? smoothstep(0.81 - feather, 0.81 + feather, a) : a;
}

float paper_grain(vec2 grain) {
	return fract(sin(dot(grain, vec2(47.73, 83.41))) * 7845.821);
}

float along_thread(vec2 point, vec2 from, vec2 to) {
	vec2 line = to - from;
	float t = clamp(dot(point - from, line) / dot(line, line), 0.0, 1.0);
	return length(point - (from + t * line));
}

void fragment() {
	vec4 paint = texture(TEXTURE, UV);
	float feather = clamp(fwidth(paint.a) * 0.30, 0.074, 0.16);
	float solid = coverage(paint.a, feather);
	vec2 px = max(fwidth(UV), TEXTURE_PIXEL_SIZE) * (2.4 + 1.4 * contact);
	float inner = min(
		min(texture(TEXTURE, UV + vec2(px.x, 0.0)).a, texture(TEXTURE, UV - vec2(px.x, 0.0)).a),
		min(texture(TEXTURE, UV + vec2(0.0, px.y)).a, texture(TEXTURE, UV - vec2(0.0, px.y)).a));
	float rim = max(0.0, solid - coverage(inner, feather));
	float side = 0.62 + 0.38 * smoothstep(-64.0, 54.0, paint_at.x);
	float roll = 0.74 + 0.26 * sin(clock * 6.0 + paint_at.y * 0.045 + paint_at.x * 0.021);
	float hand = exp(-dot(paint_at - grip, paint_at - grip) / 6200.0);
	float value = dot(paint.rgb, vec3(0.30, 0.59, 0.11));
	float shadow = 1.0 - smoothstep(0.22, 0.64, value);
	float release = smoothstep(-260.0 + 224.0 * (1.0 - presence), -196.0 + 184.0 * (1.0 - presence), paint_at.y);
	float wash = presence * release * (0.17 + 0.30 * pressure + 0.20 * contact);
	vec3 ink = paint.rgb * vec3(1.19, 0.66, 0.76) + vec3(0.25, 0.028, 0.065) * shadow;
	vec3 color = mix(paint.rgb, ink, wash * (0.46 + 0.54 * hand));
	vec3 light = mix(vec3(0.70, 0.21, 0.32), vec3(1.0, 0.68, 0.55), min(1.0, pressure * 0.62 + contact * 0.55));
	float edge = rim * side * roll * presence * release * (0.38 + pressure * 0.40 + contact * 0.28);
	color = mix(color, light, clamp(edge + hand * contact * wash * 0.32, 0.0, 0.93));
	if (burning_heart.x > 0.003) {
		vec2 warmth = (paint_at - chest) / vec2(26.0, 37.0);
		float heat = exp(-dot(warmth, warmth));
		float response = burning_heart.x * (0.13 + 0.28 * burning_heart.y + 0.42 * burning_heart.z);
		float flow = 0.84 + 0.16 * sin(paint_at.y * 0.12 + paint_at.x * 0.071 + clock * 5.8);
		vec3 ember = mix(vec3(0.95, 0.27, 0.18), vec3(1.0, 0.78, 0.40), heat);
		color = mix(color, ember, clamp(heat * response * flow + rim * heat * response * 0.60, 0.0, 0.84));
	}
	if (score_paint.x > 0.003) {
		float depth = smoothstep(-235.0, -29.0, paint_at.y);
		float caustic = sin(paint_at.y * 0.123 + sin(paint_at.x * 0.075 + clock * 2.2) * 2.1 - clock * 3.1);
		float reflection = pow(max(0.0, caustic), 7.0) * (0.11 + 0.14 * score_reaction.x);
		vec3 blue = vec3(0.35, 0.63, 0.90);
		color = mix(color, color * vec3(0.68, 0.84, 1.18) + blue * 0.12 * shadow,
			score_paint.x * depth * 0.63);
		color = mix(color, vec3(0.64, 0.86, 1.0), score_paint.x * (reflection * depth + rim * 0.17));
	}
	if (score_paint.y > 0.003 || score_reaction.y > 0.003) {
		float lift = 1.0 - smoothstep(1.0, 40.0, abs(paint_at.y - mix(-205.0, -36.0, score_reaction.y)));
		float sleeve = exp(-dot(paint_at - grip, paint_at - grip) / 2400.0);
		float wet_edge = rim * (0.45 + 0.55 * hand) * score_paint.y * 0.78;
		float restore = score_reaction.y * (0.20 + 0.54 * lift);
		color = mix(color, vec3(0.69, 0.95, 0.72), clamp(wet_edge + sleeve * score_paint.y * 0.21 + restore, 0.0, 0.85));
	}
	if (score_paint.z > 0.003) {
		float crown = 1.0 - smoothstep(-228.0, -136.0, paint_at.y);
		float highlight = smoothstep(0.43, 0.87, value) * sin(paint_at.x * 0.11 - paint_at.y * 0.042 + clock * 2.4);
		float gleam = pow(max(0.0, highlight), 4.0);
		color = mix(color, vec3(1.0, 0.87, 0.56),
			score_paint.z * (rim * (0.23 + 0.68 * crown) + gleam * 0.23));
	}
	if (score_paint.w > 0.003) {
		vec2 sew = paint_at - chest;
		float offset = abs(sew.x - sew.y * (0.57 + score_reaction.z * 0.05) + 5.0);
		float binding = (1.0 - smoothstep(4.5, 6.0, offset)) * (1.0 - smoothstep(24.0, 46.0, abs(sew.y)));
		float hem = 0.71 + 0.29 * sin(sew.y * 0.39 + clock * (1.0 + score_reaction.z * 1.3));
		vec3 crest = mix(vec3(0.71, 0.40, 0.24), vec3(1.0, 0.85, 0.54), hem + score_reaction.z * 0.12);
		color = mix(color, crest, score_paint.w * binding * (0.61 + score_reaction.z * 0.32));
	}
	if (galaxy.x > 0.003) {
		vec2 figure = paint_at - chest;
		float orbit = 0.54 + 0.46 * sin(figure.x * 0.042 + figure.y * 0.097 - clock * 1.64);
		float veil = smoothstep(-37.0, 46.0, figure.y) * galaxy.x;
		color = mix(color, color * vec3(0.57, 0.62, 1.23) + vec3(0.10, 0.071, 0.23) * (orbit * 0.65 + 0.35),
			veil * (0.52 + 0.20 * galaxy.y));
		vec2 a = vec2(-18.0, 25.0);
		vec2 b = vec2(16.0, 40.0);
		vec2 c = vec2(2.0, 75.0);
		float chart = 1.0 - smoothstep(0.8, 2.0, min(along_thread(figure, a, b), along_thread(figure, b, c)));
		float lights = exp(-dot(figure - a, figure - a) / 10.0) + exp(-dot(figure - b, figure - b) / 10.0)
			+ exp(-dot(figure - c, figure - c) / 11.0);
		float highlight = clamp(chart * (0.44 + 0.33 * galaxy.y) + lights * 0.82 + rim * veil * 0.45, 0.0, 0.96);
		color = mix(color, vec3(0.76, 0.67, 1.0), highlight * galaxy.x);
	}
	if (hidden > 0.003) {
		vec2 paper = paint_at / vec2(7.0, 5.2);
		paper.x += paper.y * 0.21;
		vec2 grain = floor(paper);
		float fleck = paper_grain(grain);
		float front = paint_at.x + (paint_at.y + 123.0) * 0.14;
		float cut = smoothstep(-26.0, 65.0, front + 23.0 * hidden_contact - (1.0 - hidden) * 104.0);
		float missing = smoothstep(fleck - 0.08, fleck + 0.08, cut * 0.95);
		float away = hidden * (0.13 + 0.34 * cut + 0.49 * missing);
		vec3 cool_wash = mix(vec3(0.22, 0.23, 0.35), vec3(0.94, 0.86, 0.96), smoothstep(0.09, 0.94, value));
		color = mix(color, cool_wash, hidden * (0.26 + 0.59 * cut));
		float seam = hidden * (0.24 + hidden_contact * 0.56) * rim * (0.55 + 0.45 * cut);
		color = mix(color, vec3(0.83, 0.75, 0.96), seam);
		solid *= 1.0 - away;
	}
	COLOR = vec4(color * paint_tint.rgb, solid * paint_tint.a);
}
